namespace SuperRombadil;

public partial class SnesIo(CpuEmulatorState cpuState, SnesController controller1, SnesController controller2)
{
    private SnesIoRegisters regs;
    private SnesIoTimingState timing;
    private SnesAlu alu;

    public bool FastRom => regs.FastRom;
    public byte HdmaEnable => regs.HdmaEnable;
    public int Scanline => timing.Scanline;
    public int HClock => timing.HClock;
    public int Dot => timing.HClock >> 2;
    public bool OddFrame => timing.OddFrame;
    public bool InVBlank => timing.InVBlank;
    public bool InHBlank => timing.HClock < 4 || timing.HClock >= 1096;

    public void Reset()
    {
        regs = default;
        regs.WrIo = 0xFF;
        regs.HTime = 0x1FF;
        regs.VTime = 0x1FF;
        timing = default;
        alu.Reset();
        controller1.Reset();
        controller2.Reset();
    }

    public void StepAlu() => alu.Step();
    public void InvalidateFastLimits() => timing.InvalidateLimits();

    public bool TryFastAdvanceFullCycle(int clocks)
    {
        int nextH = timing.HClock + clocks;

        if (nextH >= timing.FastLimitHClock || nextH >= timing.NextBoundaryHClock || alu.IsBusy)
            return false;

        timing.HClock = nextH;
        return true;
    }

    public void SaveState(BinaryWriter w) { regs.SaveState(w); timing.SaveState(w); alu.SaveState(w); }

    public void LoadState(BinaryReader r) { regs.LoadState(r); timing.LoadState(r); alu.LoadState(r); }

    public void SetIrqLock() => cpuState.IrqLock = true;

    public void SyncCartridgeInterrupts(SnesCartridge cartridge)
    {
        cpuState.CartIrqPending = cartridge.IrqPending;

        if (cartridge.NmiPending)
        {
            cartridge.ClearNmi();
            cpuState.NmiPending = true;
        }
    }

    public void Advance(int clocks, SnesPpu ppu)
    {
        int nextH = timing.HClock + clocks;

        if (nextH < timing.FastLimitHClock)
        {
            timing.HClock = nextH;
            return;
        }

        AdvanceSlow(clocks, ppu);
    }

    public void ProcessCycleBoundary(SnesBus bus, SnesPpu ppu, SnesDma dma)
    {
        if (timing.HClock < timing.NextBoundaryHClock)
            return;

        ProcessCycleBoundarySlow(bus, ppu, dma);
    }

    private void AdvanceSlow(int clocks, SnesPpu ppu)
    {
        int remaining = clocks;

        while (remaining > 0)
        {
            int lineLength = GetLineLength(ppu);
            int step = Math.Min(remaining, DistanceToNextEvent(lineLength));
            timing.HClock += step;
            remaining -= step;
            AdvanceTimers(step);
            ProcessScanlineEvents(lineLength, ppu);
        }

        timing.RecomputeLimits(in regs, ppu.Overscan ? 240 : 225);
    }

    private void ProcessCycleBoundarySlow(SnesBus bus, SnesPpu ppu, SnesDma dma)
    {
        int vBlankStart = ppu.Overscan ? 240 : 225;

        if (!timing.HdmaInitRan && !timing.InHdma && timing.Scanline == 0 && timing.HClock >= SnesTiming.HdmaInitClock)
            RunHdmaBoundary(ref timing.HdmaInitRan, dma, bus, ppu, init: true);

        if (!timing.DramRefreshed && !timing.InDramRefresh && timing.HClock >= SnesTiming.DramRefreshClock)
        {
            timing.DramRefreshed = true;
            timing.InDramRefresh = true;
            timing.RecomputeLimits(in regs, vBlankStart);
            bus.StepDmaOverhead(SnesTiming.DramRefreshCycles);
            timing.InDramRefresh = false;
        }

        if (!timing.HdmaRan && !timing.InHdma && timing.Scanline < vBlankStart && timing.HClock >= SnesTiming.HdmaStartClock)
            RunHdmaBoundary(ref timing.HdmaRan, dma, bus, ppu, init: false);

        timing.RecomputeLimits(in regs, ppu.Overscan ? 240 : 225);
    }

    private void RunHdmaBoundary(ref bool ranFlag, SnesDma dma, SnesBus bus, SnesPpu ppu, bool init)
    {
        ranFlag = true;
        timing.InHdma = true;
        timing.RecomputeLimits(in regs, ppu.Overscan ? 240 : 225);
        if (init ? dma.InitHdma(regs.HdmaEnable, bus) : dma.RunHdmaScanline(regs.HdmaEnable, bus))
            cpuState.IrqLock = true;
        timing.InHdma = false;
    }

    private int DistanceToNextEvent(int lineLength)
    {
        int h = timing.HClock;
        int next = lineLength;
        if (timing.NmiDelay > 0) next = Math.Min(next, h + timing.NmiDelay);
        if (timing.IrqFlagDelay > 0) next = Math.Min(next, h + timing.IrqFlagDelay);
        if (timing.IrqLineDelay > 0) next = Math.Min(next, h + timing.IrqLineDelay);

        if (h < 2) next = Math.Min(next, 2);
        else if (timing.Scanline == 0 && h < SnesTiming.HdmaInitClock) next = Math.Min(next, SnesTiming.HdmaInitClock);
        else if (h < SnesTiming.DramRefreshClock) next = Math.Min(next, SnesTiming.DramRefreshClock);
        else if (h < SnesTiming.HdmaStartClock) next = Math.Min(next, SnesTiming.HdmaStartClock);

        if (regs.IrqMode is 1 or 3)
        {
            int hTarget = regs.HTime * 4;
            if (h < hTarget && hTarget < lineLength) next = Math.Min(next, hTarget);
            else if (h < hTarget + 4 && hTarget + 4 < lineLength) next = Math.Min(next, hTarget + 4);
        }

        return Math.Max(1, next - h);
    }

    private void AdvanceTimers(int step)
    {
        if (timing.AutoJoypadRemaining > 0)
            timing.AutoJoypadRemaining = Math.Max(0, timing.AutoJoypadRemaining - step);

        if (timing.NmiDelay > 0 && (timing.NmiDelay = Math.Max(0, timing.NmiDelay - step)) == 0)
            cpuState.NmiPending = true;

        if (timing.IrqLineDelay > 0 && (timing.IrqLineDelay = Math.Max(0, timing.IrqLineDelay - step)) == 0 && regs.IrqFlag)
            cpuState.IrqPending = true;

        if (timing.IrqFlagDelay > 0 && (timing.IrqFlagDelay = Math.Max(0, timing.IrqFlagDelay - step)) == 0 && regs.IrqMode != 0)
        {
            regs.IrqFlag = true;
            timing.IrqLineDelay = 4;
        }
    }

    private void ProcessScanlineEvents(int lineLength, SnesPpu ppu)
    {
        int vBlankStart = ppu.Overscan ? 240 : 225;

        if (timing.HClock == 2)
            ProcessVBlankBoundary(vBlankStart, ppu);

        EvaluateIrq(immediate: false);

        if (!timing.LineRendered && timing.Scanline < vBlankStart && timing.HClock >= SnesTiming.HdmaStartClock)
        {
            timing.LineRendered = true;
            ppu.FinishScanline(timing.Scanline);
        }

        if (timing.HClock >= lineLength)
            WrapScanline(lineLength, ppu);
    }

    private void ProcessVBlankBoundary(int vBlankStart, SnesPpu ppu)
    {
        if (timing.Scanline == 0)
        {
            regs.NmiFlag = false;
            regs.NmiPrevLine = false;
            ppu.BeginFrame(timing.OddFrame);
            return;
        }

        if (timing.Scanline == vBlankStart)
        {
            SetNmiFlag();
            ppu.EnterVBlank();

            if (regs.AutoJoypad)
            {
                regs.Joy1 = controller1.CurrentMask;
                regs.Joy2 = controller2.CurrentMask;
                timing.AutoJoypadRemaining = SnesTiming.AutoJoypadCycles;
            }
        }
    }

    private void WrapScanline(int lineLength, SnesPpu ppu)
    {
        int vBlankStart = ppu.Overscan ? 240 : 225;
        timing.HClock -= lineLength;
        timing.Scanline++;
        timing.DramRefreshed = false;
        timing.HdmaRan = false;
        timing.HdmaInitRan = false;
        timing.LineRendered = false;

        if (timing.Scanline >= SnesTiming.ScanlinesPerFrame)
        {
            timing.Scanline = 0;
            timing.OddFrame = !timing.OddFrame;
        }

        timing.InVBlank = timing.Scanline >= vBlankStart;
        ppu.BeginScanline();
        EvaluateIrq(immediate: false);
    }

    private int GetLineLength(SnesPpu ppu) =>
        timing.Scanline == 240 && timing.OddFrame && !ppu.Interlace
            ? SnesTiming.ShortScanlineMasterCycles
            : SnesTiming.MasterCyclesPerScanline;

    private void EvaluateIrq(bool immediate)
    {
        bool match = regs.IrqMode switch
        {
            1 => timing.HClock == regs.HTime * 4,
            2 => timing.Scanline == regs.VTime,
            3 => timing.Scanline == regs.VTime && timing.HClock == regs.HTime * 4,
            _ => false,
        };

        bool rising = !regs.IrqPrevTest && match;
        regs.IrqPrevTest = match;

        if (!rising)
            return;

        timing.IrqFlagDelay = immediate
            ? 2
            : regs.IrqMode == 2 ? 10 : 14;
    }

    private void SetNmiFlag()
    {
        regs.NmiFlag = true;
        UpdateNmiEdge(4);
    }

    private void UpdateNmiEdge(int delay)
    {
        bool line = regs.NmiEnabled && regs.NmiFlag;
        if (!regs.NmiPrevLine && line) timing.NmiDelay = delay;
        regs.NmiPrevLine = line;
    }
}
