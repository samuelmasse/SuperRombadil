namespace SuperRombadil;

public class SnesSdd1 : ISnesCoprocessor
{
    private readonly SnesCartridge cartridge;
    private readonly SnesSdd1Decompressor decompressor;
    private readonly byte[] mmc = new byte[4];
    private readonly int[] dmaAddr = new int[8];
    private readonly int[] dmaSize = new int[8];
    private Sdd1State state;

    public bool IrqPending => false;
    public bool NmiPending => false;

    public SnesSdd1(SnesCartridge cartridge)
    {
        this.cartridge = cartridge;
        decompressor = new SnesSdd1Decompressor(ReadMappedRom24);
        Reset();
    }

    public void Reset()
    {
        mmc[0] = 0;
        mmc[1] = 1;
        mmc[2] = 2;
        mmc[3] = 3;
        dmaAddr.AsSpan().Clear();
        dmaSize.AsSpan().Clear();
        state = default;
        state.ActiveChannel = -1;
    }

    public void ClearNmi()
    {
    }

    public void Step(int masterCycles)
    {
    }

    public void SaveState(BinaryWriter w)
    {
        w.Write(mmc);
        SnesStateCodec.WriteArray(w, dmaAddr);
        SnesStateCodec.WriteArray(w, dmaSize);
        w.Write(state.DmaEnable);
        w.Write(state.DmaStart);
        w.Write(state.Reg4802);
        w.Write(state.Reg4803);
        w.Write(state.ActiveChannel);
        w.Write(state.Remaining);
        decompressor.SaveState(w);
    }

    public void LoadState(BinaryReader r)
    {
        SnesStateCodec.ReadBytes(r, mmc);
        SnesStateCodec.ReadArray(r, dmaAddr);
        SnesStateCodec.ReadArray(r, dmaSize);
        state.DmaEnable = r.ReadByte();
        state.DmaStart = r.ReadByte();
        state.Reg4802 = r.ReadByte();
        state.Reg4803 = r.ReadByte();
        state.ActiveChannel = r.ReadInt32();
        state.Remaining = r.ReadInt32();
        decompressor.LoadState(r);
    }

    public void ObserveDmaRegister(ushort addr, byte value)
    {
        int ch = (addr >> 4) & 7;

        switch (addr & 0x0F)
        {
            case 2: dmaAddr[ch] = (dmaAddr[ch] & 0xFFFF00) | value; break;
            case 3: dmaAddr[ch] = (dmaAddr[ch] & 0xFF00FF) | (value << 8); break;
            case 4: dmaAddr[ch] = (dmaAddr[ch] & 0x00FFFF) | (value << 16); break;
            case 5: dmaSize[ch] = (dmaSize[ch] & 0xFF00) | value; break;
            case 6: dmaSize[ch] = (dmaSize[ch] & 0x00FF) | (value << 8); break;
        }
    }

    public bool TryRead(byte bank, ushort addr, byte openBus, out byte value)
    {
        if (IsRegisterAddress(bank, addr))
        {
            value = ReadRegister(addr);
            return true;
        }

        if (bank >= 0xC0)
        {
            value = ReadMmcRom(bank, addr);
            return true;
        }

        value = 0;
        return false;
    }

    public bool TryReadDma(byte bank, ushort addr, byte openBus, out byte value)
    {
        if (TryReadDecompressed(bank, addr, out value))
            return true;

        return TryRead(bank, addr, openBus, out value);
    }

    public bool TryWrite(byte bank, ushort addr, byte value)
    {
        if (IsRegisterAddress(bank, addr))
        {
            WriteRegister(addr, value);
            return true;
        }

        return bank >= 0xC0;
    }

    private bool TryReadDecompressed(byte bank, ushort addr, out byte value)
    {
        if (state.ActiveChannel < 0)
        {
            byte armed = (byte)(state.DmaEnable & state.DmaStart);

            if (armed == 0)
            {
                value = 0;
                return false;
            }

            int addr24 = (bank << 16) | addr;
            int found = FindArmedChannel(armed, addr24);

            if (found < 0)
            {
                value = 0;
                return false;
            }

            state.ActiveChannel = found;
            state.Remaining = dmaSize[found] == 0 ? 65536 : dmaSize[found];
            decompressor.Init(addr24);
        }

        value = decompressor.ReadByte();
        state.Remaining--;

        if (state.Remaining <= 0)
        {
            state.DmaStart = (byte)(state.DmaStart & ~(1 << state.ActiveChannel));
            state.ActiveChannel = -1;
        }

        return true;
    }

    private int FindArmedChannel(byte armed, int addr24)
    {
        for (int ch = 0; ch < 8; ch++)
        {
            if ((armed & (1 << ch)) != 0 && dmaAddr[ch] == addr24)
                return ch;
        }

        return -1;
    }

    private byte ReadRegister(ushort addr) => (addr & 7) switch
    {
        0 => state.DmaEnable,
        1 => state.DmaStart,
        2 => state.Reg4802,
        3 => state.Reg4803,
        4 => mmc[0],
        5 => mmc[1],
        6 => mmc[2],
        _ => mmc[3],
    };

    private void WriteRegister(ushort addr, byte value)
    {
        switch (addr & 7)
        {
            case 0: state.DmaEnable = value; break;
            case 1:
                state.DmaStart = value;
                state.ActiveChannel = -1;
                break;
            case 2: state.Reg4802 = value; break;
            case 3: state.Reg4803 = value; break;
            case 4: mmc[0] = (byte)(value & 0x0F); break;
            case 5: mmc[1] = (byte)(value & 0x0F); break;
            case 6: mmc[2] = (byte)(value & 0x0F); break;
            case 7: mmc[3] = (byte)(value & 0x0F); break;
        }
    }

    private byte ReadMmcRom(byte bank, ushort addr)
    {
        int slot = (bank >> 4) & 3;
        int offset = (mmc[slot] << 20) | ((bank & 0x0F) << 16) | addr;
        return cartridge.ReadRomMirrored(offset);
    }

    private byte ReadMappedRom24(int addr24)
    {
        byte bank = (byte)(addr24 >> 16);
        ushort addr = (ushort)addr24;

        if (bank >= 0xC0)
            return ReadMmcRom(bank, addr);

        int offset = ((bank & 0x7F) << 15) | (addr & 0x7FFF);
        return cartridge.ReadRomMirrored(offset);
    }

    private static bool IsRegisterAddress(byte bank, ushort addr) =>
        (bank & 0x7F) < 0x40 && addr is >= 0x4800 and <= 0x4807;

    private struct Sdd1State
    {
        public byte DmaEnable;
        public byte DmaStart;
        public byte Reg4802;
        public byte Reg4803;
        public int ActiveChannel;
        public int Remaining;
    }
}
