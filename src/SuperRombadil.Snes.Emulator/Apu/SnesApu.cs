namespace SuperRombadil;

public partial class SnesApu
{
    private static readonly byte[] IplRom =
    [
        0xCD, 0xEF, 0xBD, 0xE8, 0x00, 0xC6, 0x1D, 0xD0, 0xFC, 0x8F, 0xAA, 0xF4, 0x8F, 0xBB, 0xF5, 0x78,
        0xCC, 0xF4, 0xD0, 0xFB, 0x2F, 0x19, 0xEB, 0xF4, 0xD0, 0xFC, 0x7E, 0xF4, 0xD0, 0x0B, 0xE4, 0xF5,
        0xCB, 0xF4, 0xD7, 0x00, 0xFC, 0xD0, 0xF3, 0xAB, 0x01, 0x10, 0xEF, 0x7E, 0xF4, 0x10, 0xEB, 0xBA,
        0xF6, 0xDA, 0x00, 0xBA, 0xF4, 0xC4, 0xF4, 0xDD, 0x5D, 0xD0, 0xDB, 0x1F, 0x00, 0x00, 0xC0, 0xFF,
    ];

    private readonly byte[] aram = new byte[0x10000];
    private readonly byte[] cpuToApu = new byte[4];
    private readonly byte[] apuToCpu = new byte[4];
    private readonly List<short> samples;
    private readonly Spc700 spc;
    private readonly SnesDsp dsp = new();
    private ApuState state;
    private TimerState timers;

    public byte[] Aram => aram;
    public Spc700 Cpu => spc;

    public SnesApu(List<short> samples)
    {
        this.samples = samples;
        spc = new Spc700(this);
    }

    public void Reset()
    {
        aram.AsSpan().Clear();
        cpuToApu.AsSpan().Clear();
        apuToCpu.AsSpan().Clear();
        state = new() { IplEnabled = true, TestReg = 0x0A };
        timers = default;
        dsp.Reset();
        spc.Reset();
    }

    public byte ReadCpuPort(int index) => apuToCpu[index & 3];

    public void WriteCpuPort(int index, byte value) => cpuToApu[index & 3] = value;

    public void StepMasterCycles(long masterCycles)
    {
        state.CycleRemainder += masterCycles * SnesTiming.ApuClockNumerator;
        long spcCycles = state.CycleRemainder / SnesTiming.ApuClockDenominator;
        state.CycleRemainder %= SnesTiming.ApuClockDenominator;

        if (spcCycles <= 0)
            return;

        state.SpcBudget += spcCycles;

        while (state.SpcBudget > 0)
            spc.Step();
    }

    public void SpcIdle() => TickCycle();

    public void SpcIdle(int count)
    {
        for (int i = 0; i < count; i++)
            TickCycle();
    }

    public byte SpcRead(ushort addr)
    {
        TickCycle();
        return ReadBus(addr);
    }

    public void SpcWrite(ushort addr, byte value)
    {
        TickCycle();
        WriteBus(addr, value);
    }

    public byte SpcPeek(ushort addr) => addr >= 0xFFC0 && state.IplEnabled ? IplRom[addr - 0xFFC0] : aram[addr];

    private void TickCycle()
    {
        state.SpcBudget--;

        if ((state.TestReg & 0b0000_0001) == 0 && ++timers.Div16 >= 16)
            StepTimerOverflow();

        if (++state.DspCycleAccum >= SnesTiming.SpcCyclesPerSample)
            StepDspSample();
    }

    private byte ReadBus(ushort addr)
    {
        if (addr >= 0xFFC0 && state.IplEnabled)
            return IplRom[addr - 0xFFC0];

        if (addr is < 0x00F0 or > 0x00FF)
            return aram[addr];

        return addr switch
        {
            0x00F2 => state.DspAddr,
            0x00F3 => dsp.Read(state.DspAddr),
            0x00F4 => cpuToApu[0],
            0x00F5 => cpuToApu[1],
            0x00F6 => cpuToApu[2],
            0x00F7 => cpuToApu[3],
            0x00F8 => state.Aux0,
            0x00F9 => state.Aux1,
            0x00FD => ReadTimerOutput(ref timers.Out0),
            0x00FE => ReadTimerOutput(ref timers.Out1),
            0x00FF => ReadTimerOutput(ref timers.Out2),
            _ => 0,
        };
    }

    private void WriteBus(ushort addr, byte value)
    {
        if ((state.TestReg & 0b0000_0010) != 0)
            aram[addr] = value;

        if (addr is < 0x00F0 or > 0x00FF)
            return;

        switch (addr)
        {
            case 0x00F0: WriteTest(value); break;
            case 0x00F1: WriteControl(value); break;
            case 0x00F2: state.DspAddr = value; break;
            case 0x00F3: dsp.Write(state.DspAddr, value); break;
            case 0x00F4: apuToCpu[0] = value; break;
            case 0x00F5: apuToCpu[1] = value; break;
            case 0x00F6: apuToCpu[2] = value; break;
            case 0x00F7: apuToCpu[3] = value; break;
            case 0x00F8: state.Aux0 = value; break;
            case 0x00F9: state.Aux1 = value; break;
            case 0x00FA: timers.Target0 = value; break;
            case 0x00FB: timers.Target1 = value; break;
            case 0x00FC: timers.Target2 = value; break;
        }
    }

    private void WriteTest(byte value)
    {
        if (spc.State.Flag(Spc700State.FlagP))
            return;

        bool prevRun = (state.TestReg & 0b0000_1001) == 0b0000_1000;
        state.TestReg = value;
        bool nextRun = (state.TestReg & 0b0000_1001) == 0b0000_1000;

        if (prevRun && !nextRun)
        {
            if (timers.En0 && timers.Line0) TickTimer(timers.Target0, ref timers.Stage0, ref timers.Out0);
            if (timers.En1 && timers.Line1) TickTimer(timers.Target1, ref timers.Stage1, ref timers.Out1);
            if (timers.En2 && timers.Line2) TickTimer(timers.Target2, ref timers.Stage2, ref timers.Out2);
            timers.Line0 = false;
            timers.Line1 = false;
            timers.Line2 = false;
        }
    }

    private void WriteControl(byte value)
    {
        EnableTimer((value & 0b0000_0001) != 0, ref timers.En0, ref timers.Stage0, ref timers.Out0);
        EnableTimer((value & 0b0000_0010) != 0, ref timers.En1, ref timers.Stage1, ref timers.Out1);
        EnableTimer((value & 0b0000_0100) != 0, ref timers.En2, ref timers.Stage2, ref timers.Out2);

        if ((value & 0b0001_0000) != 0)
        {
            cpuToApu[0] = 0;
            cpuToApu[1] = 0;
        }

        if ((value & 0b0010_0000) != 0)
        {
            cpuToApu[2] = 0;
            cpuToApu[3] = 0;
        }

        state.IplEnabled = (value & 0b1000_0000) != 0;
    }

    private static void EnableTimer(bool enabled, ref bool flag, ref byte stage, ref byte output)
    {
        if (!flag && enabled)
        {
            stage = 0;
            output = 0;
        }

        flag = enabled;
    }

    private void StepTimerOverflow()
    {
        timers.Div16 = 0;
        bool run = (state.TestReg & 0b0000_1000) != 0;
        StepTimerStage(run, timers.En2, timers.Target2, ref timers.Line2, ref timers.Stage2, ref timers.Out2);
        timers.Div8++;

        if (timers.Div8 < 8)
            return;

        timers.Div8 = 0;
        StepTimerStage(run, timers.En0, timers.Target0, ref timers.Line0, ref timers.Stage0, ref timers.Out0);
        StepTimerStage(run, timers.En1, timers.Target1, ref timers.Line1, ref timers.Stage1, ref timers.Out1);
    }

    private static void StepTimerStage(bool run, bool enabled, byte target, ref bool line, ref byte stage, ref byte output)
    {
        bool next = run && enabled;

        if (next)
            TickTimer(target, ref stage, ref output);

        line = next;
    }

    private static void TickTimer(byte target, ref byte stage, ref byte output)
    {
        stage++;

        if (stage != target)
            return;

        stage = 0;
        output = (byte)((output + 1) & 0x0F);
    }

    private void StepDspSample()
    {
        state.DspCycleAccum = 0;
        var (left, right) = dsp.StepSample(aram);
        samples.Add(left);
        samples.Add(right);
    }

    private static byte ReadTimerOutput(ref byte output)
    {
        byte val = output;
        output = 0;
        return val;
    }

    private struct ApuState
    {
        public bool IplEnabled;
        public byte TestReg;
        public byte DspAddr;
        public byte Aux0;
        public byte Aux1;
        public long CycleRemainder;
        public long SpcBudget;
        public int DspCycleAccum;
    }

    private struct TimerState
    {
        public int Div16;
        public int Div8;
        public bool En0;
        public bool En1;
        public bool En2;
        public bool Line0;
        public bool Line1;
        public bool Line2;
        public byte Target0;
        public byte Target1;
        public byte Target2;
        public byte Stage0;
        public byte Stage1;
        public byte Stage2;
        public byte Out0;
        public byte Out1;
        public byte Out2;
    }
}
