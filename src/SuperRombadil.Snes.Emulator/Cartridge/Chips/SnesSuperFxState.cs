namespace SuperRombadil;

public partial class SnesSuperFxState(SnesCartridge cartridge)
{
    public const ushort SfrZero = 0x0002;
    public const ushort SfrCarry = 0x0004;
    public const ushort SfrSign = 0x0008;
    public const ushort SfrOverflow = 0x0010;
    public const ushort SfrGo = 0x0020;
    public const ushort SfrAlt1 = 0x0100;
    public const ushort SfrAlt2 = 0x0200;
    public const ushort SfrB = 0x1000;
    public const ushort SfrIrq = 0x8000;

    private readonly byte[] rom = cartridge.Rom;
    private readonly int romMask = cartridge.RomIsPow2 ? cartridge.RomMask : -1;
    public readonly ushort[] R = new ushort[16];
    public readonly byte[] CacheRam = new byte[512];
    public readonly byte[] PixelData = new byte[8];
    public GsuBusRegs Bus;
    public GsuDrawRegs Draw;
    public GsuCache Cache;
    public int CycleBudget;

    public bool Go => (Bus.Sfr & SfrGo) != 0;
    public bool Ron => (Draw.Scmr & 0x10) != 0;
    public bool Ran => (Draw.Scmr & 0x08) != 0;
    public bool IrqPending => (Bus.Sfr & SfrIrq) != 0 && (Bus.Cfgr & 0x80) == 0;
    public int Alt => ((Bus.Sfr & SfrAlt1) != 0 ? 1 : 0) | ((Bus.Sfr & SfrAlt2) != 0 ? 2 : 0);

    public void Reset()
    {
        R.AsSpan().Clear();
        CacheRam.AsSpan().Clear();
        PixelData.AsSpan().Clear();
        Bus = default;
        Draw = default;
        Cache = default;
        Bus.Vcr = cartridge.Rom.Length > 0x100000 ? (byte)0x04 : (byte)0x01;
        CycleBudget = 0;
    }

    public void ResetPrefixes()
    {
        Bus.Sfr = (ushort)(Bus.Sfr & ~(SfrAlt1 | SfrAlt2 | SfrB));
        Draw.Sreg = 0;
        Draw.Dreg = 0;
    }

    public void SetFlag(ushort mask, bool value) =>
        Bus.Sfr = value ? (ushort)(Bus.Sfr | mask) : (ushort)(Bus.Sfr & ~mask);

    public bool GetFlag(ushort mask) => (Bus.Sfr & mask) != 0;

    public void WriteReg(int index, ushort value)
    {
        R[index] = value;

        if (index == 14)
        {
            Cache.RomBuffer = ReadGsuRom(Bus.Rombr, value);
            CycleBudget -= 3;
        }
        else if (index == 15)
        {
            Cache.R15Modified = true;
        }
    }

    public byte ReadCode(ushort addr)
    {
        int offset = (addr - Bus.Cbr) & 0xFFFF;

        if (offset < 512)
        {
            int cacheAddr = addr & 0x1FF;
            int line = cacheAddr >> 4;
            uint bit = 1u << line;

            if ((Cache.ValidMask & bit) == 0)
                FillCacheLine((ushort)(addr & 0xFFF0), line);

            CycleBudget -= 1;
            return CacheRam[cacheAddr];
        }

        CycleBudget -= (Bus.Clsr & 1) != 0 ? 5 : 3;
        return ReadGsuCodeMemory(Bus.Pbr, addr);
    }

    public byte ReadGsuRom(byte bank, ushort addr)
    {
        int b = bank & 0x7F;
        int offset;

        if (b < 0x40)
            offset = (b << 15) | (addr & 0x7FFF);
        else if (b < 0x60)
            offset = ((b & 0x1F) << 16) | addr;
        else
            return 0;

        return romMask >= 0 ? rom[offset & romMask] : cartridge.ReadRomMirrored(offset);
    }

    public byte ReadGsuRam(byte bank, ushort addr)
    {
        byte[] sram = cartridge.Sram;

        if (sram.Length == 0)
            return 0;

        int offset = ((bank & 1) << 16) | addr;
        return sram[offset & (sram.Length - 1)];
    }

    public void WriteGsuRam(byte bank, ushort addr, byte value)
    {
        byte[] sram = cartridge.Sram;

        if (sram.Length == 0)
            return;

        int index = (((bank & 1) << 16) | addr) & (sram.Length - 1);

        if (sram[index] == value)
            return;

        sram[index] = value;
        cartridge.MarkBatterySaveDirty();
    }

    public ushort ReadRamWord(ushort addr)
    {
        Cache.RamAddr = addr;
        CycleBudget -= 4;
        byte lo = ReadGsuRam(Bus.Rambr, addr);
        byte hi = ReadGsuRam(Bus.Rambr, (ushort)(addr ^ 1));
        return (ushort)(lo | (hi << 8));
    }

    public void WriteRamWord(ushort addr, ushort value)
    {
        Cache.RamAddr = addr;
        CycleBudget -= 4;
        WriteGsuRam(Bus.Rambr, addr, (byte)value);
        WriteGsuRam(Bus.Rambr, (ushort)(addr ^ 1), (byte)(value >> 8));
    }

    private byte ReadGsuCodeMemory(byte bank, ushort addr)
    {
        int b = bank & 0x7F;

        if (b is 0x70 or 0x71)
            return ReadGsuRam((byte)(b & 1), addr);

        return ReadGsuRom(bank, addr);
    }

    private void FillCacheLine(ushort baseAddr, int line)
    {
        int dst = line << 4;

        for (int i = 0; i < 16; i++)
            CacheRam[dst + i] = ReadGsuCodeMemory(Bus.Pbr, (ushort)(baseAddr + i));

        Cache.ValidMask |= 1u << line;
        CycleBudget -= 16;
    }

    public struct GsuBusRegs
    {
        public ushort Sfr;
        public ushort Cbr;
        public byte Pbr;
        public byte Rombr;
        public byte Rambr;
        public byte Cfgr;
        public byte Clsr;
        public byte Vcr;
    }

    public struct GsuDrawRegs
    {
        public byte Scbr;
        public byte Scmr;
        public byte Colr;
        public byte Por;
        public byte Sreg;
        public byte Dreg;
        public byte RegLatch;
        public byte Bramr;
    }

    public struct GsuCache
    {
        public uint ValidMask;
        public ushort RamAddr;
        public byte Pipe;
        public byte RomBuffer;
        public byte PixelX;
        public byte PixelY;
        public byte PixelValid;
        public bool R15Modified;
    }
}
