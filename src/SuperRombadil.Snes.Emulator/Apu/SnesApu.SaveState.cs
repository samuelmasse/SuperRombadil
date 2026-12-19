namespace SuperRombadil;

public partial class SnesApu
{
    public void SaveState(BinaryWriter w)
    {
        w.Write(aram);
        w.Write(cpuToApu);
        w.Write(apuToCpu);
        w.Write(state.IplEnabled);
        w.Write(state.TestReg);
        w.Write(state.DspAddr);
        w.Write(state.Aux0);
        w.Write(state.Aux1);
        w.Write(state.CycleRemainder);
        w.Write(state.SpcBudget);
        w.Write(state.DspCycleAccum);
        SaveTimers(w);
        spc.SaveState(w);
        dsp.SaveState(w);
    }

    public void LoadState(BinaryReader r)
    {
        SnesStateCodec.ReadBytes(r, aram);
        SnesStateCodec.ReadBytes(r, cpuToApu);
        SnesStateCodec.ReadBytes(r, apuToCpu);
        state.IplEnabled = r.ReadBoolean();
        state.TestReg = r.ReadByte();
        state.DspAddr = r.ReadByte();
        state.Aux0 = r.ReadByte();
        state.Aux1 = r.ReadByte();
        state.CycleRemainder = r.ReadInt64();
        state.SpcBudget = r.ReadInt64();
        state.DspCycleAccum = r.ReadInt32();
        LoadTimers(r);
        spc.LoadState(r);
        dsp.LoadState(r);
    }

    private void SaveTimers(BinaryWriter w)
    {
        w.Write(timers.Div16);
        w.Write(timers.Div8);
        w.Write(timers.En0);
        w.Write(timers.En1);
        w.Write(timers.En2);
        w.Write(timers.Line0);
        w.Write(timers.Line1);
        w.Write(timers.Line2);
        w.Write(timers.Target0);
        w.Write(timers.Target1);
        w.Write(timers.Target2);
        w.Write(timers.Stage0);
        w.Write(timers.Stage1);
        w.Write(timers.Stage2);
        w.Write(timers.Out0);
        w.Write(timers.Out1);
        w.Write(timers.Out2);
    }

    private void LoadTimers(BinaryReader r)
    {
        timers.Div16 = r.ReadInt32();
        timers.Div8 = r.ReadInt32();
        timers.En0 = r.ReadBoolean();
        timers.En1 = r.ReadBoolean();
        timers.En2 = r.ReadBoolean();
        timers.Line0 = r.ReadBoolean();
        timers.Line1 = r.ReadBoolean();
        timers.Line2 = r.ReadBoolean();
        timers.Target0 = r.ReadByte();
        timers.Target1 = r.ReadByte();
        timers.Target2 = r.ReadByte();
        timers.Stage0 = r.ReadByte();
        timers.Stage1 = r.ReadByte();
        timers.Stage2 = r.ReadByte();
        timers.Out0 = r.ReadByte();
        timers.Out1 = r.ReadByte();
        timers.Out2 = r.ReadByte();
    }
}
