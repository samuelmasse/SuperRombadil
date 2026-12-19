namespace SuperRombadil;

public partial class SnesCx4(SnesCartridge cartridge) : ISnesCoprocessor
{
    private static readonly uint[] dataRom = BuildDataRom();
    private readonly byte[] ram = new byte[0xC00];
    private readonly byte[] vectors = new byte[0x20];
    private readonly uint[] regs = new uint[16];
    private readonly ushort[] stackPage = new ushort[8];
    private readonly byte[] stackPc = new byte[8];
    private Cx4State state;

    public bool IrqPending => false;
    public bool NmiPending => false;
    public byte[] Ram => ram;
    public uint[] Regs => regs;
    public uint[] DataRom => dataRom;

    public void Reset()
    {
        ram.AsSpan().Clear();
        vectors.AsSpan().Clear();
        regs.AsSpan().Clear();
        stackPage.AsSpan().Clear();
        stackPc.AsSpan().Clear();
        state = new() { WaitConfig = 0x44 };
    }

    public void ClearNmi()
    {
    }

    public void Step(int masterCycles)
    {
    }

    public void ObserveDmaRegister(ushort addr, byte value)
    {
    }

    public bool TryReadDma(byte bank, ushort addr, byte openBus, out byte value) => TryRead(bank, addr, openBus, out value);

    public bool TryRead(byte bank, ushort addr, byte openBus, out byte value)
    {
        if ((bank & 0x7F) >= 0x40 || addr < 0x6000 || addr >= 0x8000)
        {
            value = 0;
            return false;
        }

        if ((addr & 0x0FFF) < 0x0C00)
        {
            value = ram[addr & 0x0FFF];
            return true;
        }

        if (addr < 0x7F40)
        {
            value = 0;
            return true;
        }

        value = ReadRegister(addr);
        return true;
    }

    public bool TryWrite(byte bank, ushort addr, byte value)
    {
        if ((bank & 0x7F) >= 0x40 || addr < 0x6000 || addr >= 0x8000)
            return false;

        if ((addr & 0x0FFF) < 0x0C00)
        {
            ram[addr & 0x0FFF] = value;
            return true;
        }

        if (addr >= 0x7F40)
            WriteRegister(addr, value);

        return true;
    }

    public byte ReadLoRomByte(uint snesAddr)
    {
        byte bank = (byte)((snesAddr >> 16) & 0x7F);
        ushort off = (ushort)(snesAddr & 0xFFFF);
        int romOffset = (bank << 15) | (off & 0x7FFF);
        return cartridge.ReadRomMirrored(romOffset);
    }

    public ushort FetchOpcode()
    {
        uint addr = (state.RomBase + ((uint)state.CurrentPage << 9) + ((uint)state.Pc << 1)) & 0xFFFFFF;
        byte lo = ReadLoRomByte(addr);
        byte hi = ReadLoRomByte(addr + 1);
        state.Pc++;
        return (ushort)(lo | (hi << 8));
    }

    public void PushCall()
    {
        stackPage[state.Sp & 7] = state.CurrentPage;
        stackPc[state.Sp & 7] = state.Pc;
        state.Sp = (byte)((state.Sp + 1) & 7);
    }

    public void PopCall()
    {
        state.Sp = (byte)((state.Sp - 1) & 7);
        state.CurrentPage = stackPage[state.Sp & 7];
        state.Pc = stackPc[state.Sp & 7];
    }

    private byte ReadRegister(ushort addr)
    {
        if (addr is >= 0x7F60 and <= 0x7F7F)
            return vectors[addr - 0x7F60];

        if (addr is >= 0x7F80 and <= 0x7FFF)
        {
            int regOff = (addr - 0x7F80) & 0x3F;
            if (regOff >= 0x30)
                return 0;

            return (byte)(regs[regOff / 3] >> ((regOff % 3) * 8));
        }

        return addr switch
        {
            0x7F40 => (byte)state.DmaSource,
            0x7F41 => (byte)(state.DmaSource >> 8),
            0x7F42 => (byte)(state.DmaSource >> 16),
            0x7F43 => (byte)state.DmaLength,
            0x7F44 => (byte)(state.DmaLength >> 8),
            0x7F45 => (byte)state.DmaDest,
            0x7F46 => (byte)(state.DmaDest >> 8),
            0x7F48 => state.CachePage,
            0x7F49 => (byte)state.RomBase,
            0x7F4A => (byte)(state.RomBase >> 8),
            0x7F4B => (byte)(state.RomBase >> 16),
            0x7F4C => state.CacheLock,
            0x7F4D => (byte)state.ProgramPage,
            0x7F4E => (byte)((state.ProgramPage >> 8) & 0x7F),
            0x7F4F => state.Pc,
            0x7F50 => state.WaitConfig,
            0x7F51 => state.IrqConfig,
            0x7F52 => state.RomConfig,
            0x7F5E => (byte)(state.Running ? 0x40 : 0x00),
            _ => 0,
        };
    }

    private void WriteRegister(ushort addr, byte value)
    {
        if (addr is >= 0x7F60 and <= 0x7F7F)
        {
            vectors[addr - 0x7F60] = value;
            return;
        }

        if (addr is >= 0x7F80 and <= 0x7FFF)
        {
            int regOff = (addr - 0x7F80) & 0x3F;
            if (regOff >= 0x30)
                return;

            int idx = regOff / 3;
            int shift = (regOff % 3) * 8;
            regs[idx] = (regs[idx] & ~(0xFFu << shift)) | ((uint)value << shift);
            return;
        }

        switch (addr)
        {
            case 0x7F40: state.DmaSource = (state.DmaSource & 0xFFFF00) | value; break;
            case 0x7F41: state.DmaSource = (state.DmaSource & 0xFF00FF) | ((uint)value << 8); break;
            case 0x7F42: state.DmaSource = (state.DmaSource & 0x00FFFF) | ((uint)value << 16); break;
            case 0x7F43: state.DmaLength = (ushort)((state.DmaLength & 0xFF00) | value); break;
            case 0x7F44: state.DmaLength = (ushort)((state.DmaLength & 0x00FF) | (value << 8)); break;
            case 0x7F45: state.DmaDest = (ushort)((state.DmaDest & 0xFF00) | value); break;
            case 0x7F46: state.DmaDest = (ushort)((state.DmaDest & 0x00FF) | (value << 8)); break;
            case 0x7F47: RunDma(); break;
            case 0x7F48: state.CachePage = (byte)(value & 0x01); break;
            case 0x7F49: state.RomBase = (state.RomBase & 0xFFFF00) | value; break;
            case 0x7F4A: state.RomBase = (state.RomBase & 0xFF00FF) | ((uint)value << 8); break;
            case 0x7F4B: state.RomBase = (state.RomBase & 0x00FFFF) | ((uint)value << 16); break;
            case 0x7F4C: state.CacheLock = (byte)(value & 0x03); break;
            case 0x7F4D: state.ProgramPage = (ushort)((state.ProgramPage & 0x7F00) | value); break;
            case 0x7F4E: state.ProgramPage = (ushort)((state.ProgramPage & 0x00FF) | ((value & 0x7F) << 8)); break;
            case 0x7F4F: RunProgram(value); break;
            case 0x7F50: state.WaitConfig = (byte)(value & 0x77); break;
            case 0x7F51: state.IrqConfig = (byte)(value & 0x01); break;
            case 0x7F52: state.RomConfig = (byte)(value & 0x01); break;
            case 0x7F53: state.Running = false; break;
        }
    }

    private void RunDma()
    {
        uint src = state.DmaSource;
        int dst = state.DmaDest;

        for (int i = 0; i < state.DmaLength; i++)
        {
            byte val = ReadLoRomByte(src);
            src = (src + 1) & 0xFFFFFF;

            if ((src & 0xFFFF) == 0)
                src |= 0x8000;

            if (dst is >= 0x6000 and < 0x6C00)
                ram[dst - 0x6000] = val;

            dst = (dst + 1) & 0xFFFF;
        }
    }

    private void RunProgram(byte startPc)
    {
        state.CurrentPage = state.ProgramPage;
        state.Pc = startPc;
        state.Running = true;

        for (int limit = 0; state.Running && limit < 200_000; limit++)
            SnesCx4Ops.Execute(this, ref state, FetchOpcode());

        state.Running = false;
    }

    private static uint[] BuildDataRom()
    {
        uint[] rom = new uint[1024];

        for (int i = 0; i < 256; i++)
        {
            rom[i] = i == 0 ? 0xFFFFFFu : (uint)(0x800000 / i);
            rom[0x100 + i] = (uint)(0x100000 * Math.Sqrt(i));
        }

        for (int i = 0; i < 128; i++)
        {
            double rad = i * Math.PI / 256.0;
            rom[0x200 + i] = (uint)(0x1000000 * Math.Sin(rad));
            rom[0x280 + i] = (uint)(0x800000 / (Math.PI / 2.0) * Math.Asin(i / 128.0));
            rom[0x300 + i] = i == 64 ? 0x10000u : (uint)(0x10000 * Math.Tan(rad));
            rom[0x380 + i] = i == 0 ? 0xFFFFFFu : (uint)(0x1000000 * Math.Cos(rad));
        }

        return rom;
    }
}

public struct Cx4State
{
    public uint A;
    public uint MulHigh;
    public uint MulLow;
    public uint ExtData;
    public uint RomData;
    public uint RamData;
    public uint ExtPtr;
    public uint RamPtr;
    public uint RomBase;
    public uint DmaSource;
    public ushort DmaLength;
    public ushort DmaDest;
    public ushort ProgramPage;
    public ushort CurrentPage;
    public byte Pc;
    public byte Sp;
    public byte CachePage;
    public byte CacheLock;
    public byte WaitConfig;
    public byte IrqConfig;
    public byte RomConfig;
    public bool Zero;
    public bool Negative;
    public bool Carry;
    public bool Overflow;
    public bool Running;
}
