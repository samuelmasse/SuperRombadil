namespace SuperRombadil;

public struct SnesIoRegisters
{
    public bool NmiEnabled;
    public bool NmiFlag;
    public bool NmiPrevLine;
    public bool IrqFlag;
    public bool IrqPrevTest;
    public byte IrqMode;
    public bool AutoJoypad;
    public bool FastRom;
    public byte WrIo;
    public ushort HTime;
    public ushort VTime;
    public byte HdmaEnable;
    public ushort Joy1;
    public ushort Joy2;

    public readonly void SaveState(BinaryWriter w)
    {
        w.Write(NmiEnabled);
        w.Write(NmiFlag);
        w.Write(NmiPrevLine);
        w.Write(IrqFlag);
        w.Write(IrqPrevTest);
        w.Write(IrqMode);
        w.Write(AutoJoypad);
        w.Write(FastRom);
        w.Write(WrIo);
        w.Write(HTime);
        w.Write(VTime);
        w.Write(HdmaEnable);
        w.Write(Joy1);
        w.Write(Joy2);
    }

    public void LoadState(BinaryReader r)
    {
        NmiEnabled = r.ReadBoolean();
        NmiFlag = r.ReadBoolean();
        NmiPrevLine = r.ReadBoolean();
        IrqFlag = r.ReadBoolean();
        IrqPrevTest = r.ReadBoolean();
        IrqMode = r.ReadByte();
        AutoJoypad = r.ReadBoolean();
        FastRom = r.ReadBoolean();
        WrIo = r.ReadByte();
        HTime = r.ReadUInt16();
        VTime = r.ReadUInt16();
        HdmaEnable = r.ReadByte();
        Joy1 = r.ReadUInt16();
        Joy2 = r.ReadUInt16();
    }
}

public struct SnesIoTimingState
{
    public int Scanline;
    public int HClock;
    public bool OddFrame;
    public bool InVBlank;
    public bool DramRefreshed;
    public bool InDramRefresh;
    public bool HdmaInitRan;
    public bool HdmaRan;
    public bool InHdma;
    public bool LineRendered;
    public int AutoJoypadRemaining;
    public int NmiDelay;
    public int IrqFlagDelay;
    public int IrqLineDelay;
    public int FastLimitHClock;
    public int NextBoundaryHClock;

    public void InvalidateLimits()
    {
        FastLimitHClock = 0;
        NextBoundaryHClock = 0;
    }

    public void RecomputeLimits(in SnesIoRegisters regs, int vBlankStart)
    {
        NextBoundaryHClock = ComputeBoundaryLimit(vBlankStart);
        FastLimitHClock = ComputeFastLimit(in regs, vBlankStart);
    }

    private readonly int ComputeBoundaryLimit(int vBlankStart)
    {
        if (!HdmaInitRan && !InHdma && Scanline == 0)
            return SnesTiming.HdmaInitClock;

        if (!DramRefreshed && !InDramRefresh)
            return SnesTiming.DramRefreshClock;

        if (!HdmaRan && !InHdma && Scanline < vBlankStart)
            return SnesTiming.HdmaStartClock;

        return int.MaxValue;
    }

    private readonly int ComputeFastLimit(in SnesIoRegisters regs, int vBlankStart)
    {
        if (HClock < 2 || AutoJoypadRemaining > 0 || NmiDelay > 0 || IrqFlagDelay > 0 || IrqLineDelay > 0 || regs.IrqPrevTest)
            return 0;

        int limit = SnesTiming.ShortScanlineMasterCycles;

        if (!LineRendered && Scanline < vBlankStart && SnesTiming.HdmaStartClock < limit)
            limit = SnesTiming.HdmaStartClock;

        byte irqMode = regs.IrqMode;

        if (irqMode == 2)
            return Scanline == regs.VTime ? 0 : limit;

        if (irqMode is 1 or 3 && (irqMode == 1 || Scanline == regs.VTime))
        {
            int hTarget = regs.HTime * 4;

            if (HClock <= hTarget)
                limit = Math.Min(limit, hTarget);
            else if (HClock <= hTarget + 4)
                limit = Math.Min(limit, hTarget + 4);
        }

        return limit;
    }

    public readonly void SaveState(BinaryWriter w)
    {
        w.Write(Scanline);
        w.Write(HClock);
        w.Write(OddFrame);
        w.Write(InVBlank);
        w.Write(DramRefreshed);
        w.Write(InDramRefresh);
        w.Write(HdmaInitRan);
        w.Write(HdmaRan);
        w.Write(InHdma);
        w.Write(LineRendered);
        w.Write(AutoJoypadRemaining);
        w.Write(NmiDelay);
        w.Write(IrqFlagDelay);
        w.Write(IrqLineDelay);
    }

    public void LoadState(BinaryReader r)
    {
        Scanline = r.ReadInt32();
        HClock = r.ReadInt32();
        OddFrame = r.ReadBoolean();
        InVBlank = r.ReadBoolean();
        DramRefreshed = r.ReadBoolean();
        InDramRefresh = r.ReadBoolean();
        HdmaInitRan = r.ReadBoolean();
        HdmaRan = r.ReadBoolean();
        InHdma = r.ReadBoolean();
        LineRendered = r.ReadBoolean();
        AutoJoypadRemaining = r.ReadInt32();
        NmiDelay = r.ReadInt32();
        IrqFlagDelay = r.ReadInt32();
        IrqLineDelay = r.ReadInt32();
        FastLimitHClock = 0;
        NextBoundaryHClock = 0;
    }
}
