namespace SuperRombadil;

public class SnesUpd77C25 : ISnesCoprocessor
{
    private const int ClockNumerator = 760;
    private const int ClockDenominator = 2148;
    private const ushort SrRqm = 0x8000;
    private const ushort SrDrs = 0x1000;
    private const ushort SrDrc = 0x0400;

    private readonly SnesUpd77C25Memory mem = new();
    private readonly SnesUpd77C25Registers regs = new();
    private readonly SnesUpd77C25Map mapMode;
    private SnesUpd77C25Flags flagA;
    private SnesUpd77C25Flags flagB;
    private int mulProduct;
    private int cycleAccum;

    public bool IrqPending => false;
    public bool NmiPending => false;

    public SnesUpd77C25(SnesCartridge cartridge, SnesChipType chipType, Func<string, byte[]?>? firmwareLoader)
    {
        mapMode = SelectMapMode(cartridge);
        string firmwareName = GetFirmwareFileName(chipType);
        byte[]? firmware = firmwareLoader?.Invoke(firmwareName);

        if (firmware == null)
            throw new FileNotFoundException($"Missing required DSP firmware '{firmwareName}'.", firmwareName);

        LoadFirmware(firmware);
        Reset();
    }

    public void Reset()
    {
        mem.DataRam.AsSpan().Clear();
        mem.Stack.AsSpan().Clear();
        mem.Pc = 0;
        mem.Rp = 0x3FF;
        mem.Dp = 0;
        mem.Sp = 0;
        regs.AccA = 0;
        regs.AccB = 0;
        regs.Tr = 0;
        regs.Trb = 0;
        regs.K = 0;
        regs.L = 0;
        regs.Sr = 0;
        regs.Dr = 0;
        flagA.Clear();
        flagB.Clear();
        mulProduct = 0;
        cycleAccum = 0;
    }

    public void ClearNmi()
    {
    }

    public void ObserveDmaRegister(ushort addr, byte value)
    {
    }

    public void SaveState(BinaryWriter w)
    {
        mem.SaveState(w);
        regs.SaveState(w);
        w.Write(flagA.RawBits);
        w.Write(flagB.RawBits);
        w.Write(mulProduct);
        w.Write(cycleAccum);
    }

    public void LoadState(BinaryReader r)
    {
        mem.LoadState(r);
        regs.LoadState(r);
        flagA.RawBits = r.ReadByte();
        flagB.RawBits = r.ReadByte();
        mulProduct = r.ReadInt32();
        cycleAccum = r.ReadInt32();
    }

    public void Step(int masterCycles)
    {
        cycleAccum += masterCycles * ClockNumerator;

        while (cycleAccum >= ClockDenominator)
        {
            cycleAccum -= ClockDenominator;
            StepInstruction();
        }
    }

    public bool TryRead(byte bank, ushort addr, byte openBus, out byte value)
    {
        if (!TryDecodePort(bank, addr, out bool isStatus))
        {
            value = 0;
            return false;
        }

        value = isStatus ? (byte)(regs.Sr >> 8) : ReadHostDr();
        return true;
    }

    public bool TryWrite(byte bank, ushort addr, byte value)
    {
        if (!TryDecodePort(bank, addr, out bool isStatus))
            return false;

        if (!isStatus)
            WriteHostDr(value);

        return true;
    }

    public bool TryReadDma(byte bank, ushort addr, byte openBus, out byte value) =>
        TryRead(bank, addr, openBus, out value);

    private byte ReadHostDr()
    {
        if ((regs.Sr & SrDrc) != 0)
        {
            regs.Sr = (ushort)(regs.Sr & ~SrRqm);
            return (byte)regs.Dr;
        }

        if ((regs.Sr & SrDrs) == 0)
        {
            regs.Sr |= SrDrs;
            return (byte)regs.Dr;
        }

        regs.Sr = (ushort)(regs.Sr & ~(SrDrs | SrRqm));
        return (byte)(regs.Dr >> 8);
    }

    private void WriteHostDr(byte value)
    {
        if ((regs.Sr & SrDrc) != 0)
        {
            regs.Sr = (ushort)(regs.Sr & ~SrRqm);
            regs.Dr = (ushort)((regs.Dr & 0xFF00) | value);
            return;
        }

        if ((regs.Sr & SrDrs) == 0)
        {
            regs.Sr |= SrDrs;
            regs.Dr = (ushort)((regs.Dr & 0xFF00) | value);
            return;
        }

        regs.Sr = (ushort)(regs.Sr & ~(SrDrs | SrRqm));
        regs.Dr = (ushort)((regs.Dr & 0x00FF) | (value << 8));
    }

    private void StepInstruction()
    {
        uint op = mem.ProgRom[mem.Pc];
        mem.Pc = (ushort)((mem.Pc + 1) & 0x7FF);
        uint kind = op >> 22;

        if (kind == 2)
            SnesUpd77C25Ops.ExecJump(mem, regs, ref flagA, ref flagB, op);
        else if (kind == 3)
            ExecLoad(op);
        else
            ExecAlu(op);
    }

    private void ExecLoad(uint op)
    {
        ushort imm = (ushort)((op >> 6) & 0xFFFF);
        int dst = (int)(op & 0xF);
        SnesUpd77C25Ops.WriteDst(mem, regs, dst, imm);
        mulProduct = (short)regs.K * (short)regs.L;
    }

    private void ExecAlu(uint op)
    {
        SnesUpd77C25Ops.ExecAlu(mem, regs, ref flagA, ref flagB, mulProduct, op);
        mulProduct = (short)regs.K * (short)regs.L;
    }

    private bool TryDecodePort(byte bank, ushort addr, out bool isStatus)
    {
        byte lowBank = (byte)(bank & 0x7F);

        switch (mapMode)
        {
            case SnesUpd77C25Map.HiRom:
                if (lowBank <= 0x1F && addr is >= 0x6000 and <= 0x7FFF)
                {
                    isStatus = (addr & 0x1000) != 0;
                    return true;
                }
                break;

            case SnesUpd77C25Map.LoRomNoSram:
                if (lowBank is >= 0x30 and <= 0x3F && addr >= 0x8000)
                {
                    isStatus = (addr & 0x4000) != 0;
                    return true;
                }
                break;

            case SnesUpd77C25Map.LoRomSram:
                if (lowBank is >= 0x20 and <= 0x3F && addr >= 0x8000)
                {
                    isStatus = (addr & 0x4000) != 0;
                    return true;
                }
                break;

            case SnesUpd77C25Map.LoRom2M:
                if (lowBank is >= 0x60 and <= 0x6F && addr < 0x8000)
                {
                    isStatus = (addr & 0x4000) != 0;
                    return true;
                }
                break;
        }

        isStatus = false;
        return false;
    }

    private void LoadFirmware(byte[] data)
    {
        if (data.Length == 8192)
        {
            bool bigEndian = IsBigEndianRaw(data);
            LoadRaw8K(data, bigEndian);
            return;
        }

        if (data.Length == 10240)
        {
            LoadPadded10K(data);
            return;
        }

        throw new InvalidDataException($"Invalid DSP firmware size {data.Length}; expected 8192 or 10240 bytes.");
    }

    private void LoadRaw8K(byte[] data, bool bigEndian)
    {
        for (int i = 0; i < 2048; i++)
        {
            int o = i * 3;
            mem.ProgRom[i] = bigEndian
                ? (uint)((data[o] << 16) | (data[o + 1] << 8) | data[o + 2])
                : (uint)(data[o] | (data[o + 1] << 8) | (data[o + 2] << 16));
        }

        for (int i = 0; i < 1024; i++)
        {
            int o = 6144 + (i * 2);
            mem.DataRom[i] = bigEndian
                ? (ushort)((data[o] << 8) | data[o + 1])
                : (ushort)(data[o] | (data[o + 1] << 8));
        }
    }

    private void LoadPadded10K(byte[] data)
    {
        for (int i = 0; i < 2048; i++)
        {
            int o = i * 4;
            mem.ProgRom[i] = (uint)((data[o] << 16) | (data[o + 1] << 8) | data[o + 2]);
        }

        for (int i = 0; i < 1024; i++)
        {
            int o = 8192 + (i * 2);
            mem.DataRom[i] = (ushort)((data[o] << 8) | data[o + 1]);
        }
    }

    private static bool IsBigEndianRaw(byte[] data)
    {
        for (int i = 0; i < 4; i++)
        {
            int o = i * 3;
            byte jrqmLow = (byte)(i * 4);

            if (data[o] == jrqmLow && data[o + 1] == 0xC0 && data[o + 2] == 0x97)
                return false;

            if (data[o] == 0x97 && data[o + 1] == 0xC0 && data[o + 2] == jrqmLow)
                return true;
        }

        return false;
    }

    private static SnesUpd77C25Map SelectMapMode(SnesCartridge cartridge)
    {
        if (cartridge.Header.MappingMode != SnesMappingMode.LoRom)
            return SnesUpd77C25Map.HiRom;

        if (cartridge.Rom.Length > 0x100000)
            return SnesUpd77C25Map.LoRom2M;

        return cartridge.Header.SramSize > 0 ? SnesUpd77C25Map.LoRomSram : SnesUpd77C25Map.LoRomNoSram;
    }

    private static string GetFirmwareFileName(SnesChipType chipType) => chipType switch
    {
        SnesChipType.Dsp1 => "dsp1.rom",
        SnesChipType.Dsp1B => "dsp1b.rom",
        SnesChipType.Dsp2 => "dsp2.rom",
        SnesChipType.Dsp4 => "dsp4.rom",
        _ => throw new InvalidOperationException($"Unsupported DSP chip type '{chipType}'."),
    };
}
