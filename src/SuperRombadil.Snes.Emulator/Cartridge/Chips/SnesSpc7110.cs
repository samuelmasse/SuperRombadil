namespace SuperRombadil;

public partial class SnesSpc7110 : ISnesCoprocessor
{
    private const int PromSize = 0x100000;

    private readonly SnesCartridge cartridge;
    private readonly SnesSpc7110Decompressor decompressor;
    private readonly SnesRtc4513? rtc;
    private readonly byte[] regs = new byte[0x35];
    private readonly byte[] dcuTile = new byte[32];
    private DcuState dcu;
    private int dromBasePow2;
    private int dromRemainder;

    public bool IrqPending => false;
    public bool NmiPending => false;

    public SnesSpc7110(SnesCartridge cartridge)
    {
        this.cartridge = cartridge;
        decompressor = new SnesSpc7110Decompressor(ReadDataRom);
        rtc = cartridge.Header.RomType == 0xF9 ? new SnesRtc4513() : null;

        bool hasExpansion = cartridge.Rom.Length == 0x700000;
        int dromLen = hasExpansion ? 0x500000 : Math.Max(0, cartridge.Rom.Length - PromSize);

        if (dromLen > 0)
        {
            dromBasePow2 = BitOperations.IsPow2(dromLen)
                ? dromLen
                : (int)BitOperations.RoundUpToPowerOf2((uint)dromLen) >> 1;
            dromRemainder = dromLen - dromBasePow2;
        }

        Reset();
    }

    public void Reset()
    {
        regs.AsSpan().Clear();
        dcuTile.AsSpan().Clear();
        regs[0x31] = 0x00;
        regs[0x32] = 0x01;
        regs[0x33] = 0x02;
        dcu = default;
        rtc?.Reset();
    }

    public void ClearNmi()
    {
    }

    public void ObserveDmaRegister(ushort addr, byte value)
    {
    }

    public void Step(int masterCycles) => rtc?.Step(masterCycles);

    public bool TryRead(byte bank, ushort addr, byte openBus, out byte value)
    {
        if (bank == 0x50)
        {
            value = ReadSpcReg(0x00, openBus);
            return true;
        }

        if (bank == 0x58)
        {
            value = 0x00;
            return true;
        }

        byte lowBank = (byte)(bank & 0x7F);

        if (lowBank < 0x40)
            return TryReadLowBank(bank, addr, openBus, out value);

        if (bank is >= 0x40 and <= 0x4F && cartridge.Rom.Length == 0x700000)
        {
            value = cartridge.Rom[0x600000 + (((bank & 0x0F) << 16) | addr)];
            return true;
        }

        if (bank >= 0xC0)
        {
            value = ReadMcuRom(((bank & 0x3F) << 16) | addr);
            return true;
        }

        value = 0;
        return false;
    }

    public bool TryReadDma(byte bank, ushort addr, byte openBus, out byte value) =>
        TryRead(bank, addr, openBus, out value);

    public bool TryWrite(byte bank, ushort addr, byte value)
    {
        if (bank == 0x50 || bank == 0x58)
            return true;

        byte lowBank = (byte)(bank & 0x7F);

        if (lowBank < 0x40)
        {
            if (addr is >= 0x4800 and <= 0x483F)
            {
                WriteSpcReg(addr & 0x3F, value);
                return true;
            }

            if (rtc != null && addr is >= 0x4840 and <= 0x4842)
            {
                rtc.Write(addr, value);
                return true;
            }

            if (addr is >= 0x6000 and <= 0x7FFF)
            {
                WriteSram(addr, value);
                return true;
            }

            return addr >= 0x8000;
        }

        return bank >= 0xC0 || (bank is >= 0x40 and <= 0x4F && cartridge.Rom.Length == 0x700000);
    }

    private bool TryReadLowBank(byte bank, ushort addr, byte openBus, out byte value)
    {
        if (addr is >= 0x4800 and <= 0x483F)
        {
            value = ReadSpcReg(addr & 0x3F, openBus);
            return true;
        }

        if (rtc != null && addr is >= 0x4840 and <= 0x4842)
        {
            value = rtc.Read(addr, openBus);
            return true;
        }

        if (addr is >= 0x6000 and <= 0x7FFF)
        {
            value = ReadSram(addr);
            return true;
        }

        if (addr >= 0x8000)
        {
            value = ReadMcuRom(((bank & 0x3F) << 16) | addr);
            return true;
        }

        value = 0;
        return false;
    }

    private byte ReadSpcReg(int r, byte openBus)
    {
        if (r == 0x00)
        {
            ushort counter = (ushort)((regs[0x09] | (regs[0x0A] << 8)) - 1);
            regs[0x09] = (byte)counter;
            regs[0x0A] = (byte)(counter >> 8);
            return ReadDcuByte();
        }

        if (r == 0x08)
            return 0x00;

        if (r == 0x10)
        {
            byte data = regs[0x10];
            SnesSpc7110Alu.IncrementDataPort4810(regs, ReadDataRom);
            return data;
        }

        if (r == 0x1A)
        {
            if ((regs[0x18] >> 5) == 3)
                SnesSpc7110Alu.ApplyDataPortAdjust(regs, ReadDataRom);

            return 0x00;
        }

        return r < regs.Length ? regs[r] : openBus;
    }

    private void WriteSpcReg(int r, byte value)
    {
        if (r is >= 0x01 and <= 0x0B)
        {
            regs[r] = r == 0x0B ? (byte)(value & 0x03) : value;

            if (r == 0x04)
                LoadDcuAddress();
            else if (r == 0x06)
                BeginDcuTransfer();

            return;
        }

        if (r is >= 0x11 and <= 0x18)
        {
            SnesSpc7110Alu.WriteDataPortReg(regs, r, value, ReadDataRom);
            return;
        }

        if (r is >= 0x20 and <= 0x2E)
        {
            regs[r] = r == 0x2E ? (byte)(value & 1) : value;

            if (r == 0x25)
                SnesSpc7110Alu.RunMultiply(regs);
            else if (r == 0x27)
                SnesSpc7110Alu.RunDivide(regs);

            return;
        }

        if (r == 0x30)
            regs[0x30] = (byte)(value & 0x87);
        else if (r is >= 0x31 and <= 0x34)
            regs[r] = (byte)(value & 0x07);
    }

    private void LoadDcuAddress()
    {
        uint table = (uint)(regs[0x01] | (regs[0x02] << 8) | (regs[0x03] << 16));
        uint entry = table + ((uint)regs[0x04] << 2);
        dcu.Mode = ReadDataRom(entry);
        dcu.Address = ((uint)ReadDataRom(entry + 1) << 16)
            | ((uint)ReadDataRom(entry + 2) << 8)
            | ReadDataRom(entry + 3);
    }

    private void BeginDcuTransfer()
    {
        regs[0x0C] = (byte)(regs[0x0C] & 0x7F);

        if (dcu.Mode >= 3)
            return;

        decompressor.Initialize(dcu.Mode, dcu.Address);
        decompressor.Decode();

        int seek = (regs[0x0B] & 2) != 0 ? (regs[0x05] | (regs[0x06] << 8)) : 0;

        for (int i = 0; i < seek; i++)
            decompressor.Decode();

        regs[0x0C] |= 0x80;
        dcu.TileOffset = 0;
    }

    private byte ReadDcuByte()
    {
        if ((regs[0x0C] & 0x80) == 0)
            return 0x00;

        if (dcu.TileOffset == 0)
            SnesSpc7110Alu.FillDcuTile(regs, dcuTile, decompressor);

        byte data = dcuTile[dcu.TileOffset++];
        dcu.TileOffset &= (8 * decompressor.Bpp) - 1;
        return data;
    }

    private byte ReadMcuRom(int addr22)
    {
        int slot = (addr22 >> 20) & 3;
        uint off = (uint)(addr22 & 0xFFFFF);

        if (slot == 0 || (slot == 1 && (regs[0x34] & 4) != 0))
            return cartridge.Rom[(int)(off & (PromSize - 1))];

        uint bank = regs[0x30 + slot];
        return ReadDataRom((bank << 20) | off);
    }

    private byte ReadDataRom(uint addr)
    {
        if (dromBasePow2 == 0)
            return 0;

        uint sizeMb = 1u << (regs[0x34] & 3);
        uint mask = (sizeMb << 20) - 1;

        if ((regs[0x34] & 3) != 3 && (addr & 0x400000) != 0)
            return 0;

        int offset = (int)(addr & mask);
        int mirrored = dromRemainder == 0 ? offset & (dromBasePow2 - 1) : MirrorNonPow2(offset);
        return cartridge.Rom[PromSize + mirrored];
    }

    private int MirrorNonPow2(int offset)
    {
        int wrapped = offset & ((dromBasePow2 << 1) - 1);
        return wrapped < dromBasePow2 ? wrapped : dromBasePow2 + ((wrapped - dromBasePow2) % dromRemainder);
    }

    private byte ReadSram(ushort addr)
    {
        if ((regs[0x30] & 0x80) == 0 || cartridge.Sram.Length == 0)
            return 0x00;

        return cartridge.Sram[addr & (cartridge.Sram.Length - 1)];
    }

    private void WriteSram(ushort addr, byte value)
    {
        if ((regs[0x30] & 0x80) == 0 || cartridge.Sram.Length == 0)
            return;

        int idx = addr & (cartridge.Sram.Length - 1);

        if (cartridge.Sram[idx] == value)
            return;

        cartridge.Sram[idx] = value;
        cartridge.MarkBatterySaveDirty();
    }

    private struct DcuState
    {
        public byte Mode;
        public uint Address;
        public int TileOffset;
    }
}
