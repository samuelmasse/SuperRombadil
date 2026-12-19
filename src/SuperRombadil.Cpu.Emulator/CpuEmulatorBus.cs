namespace SuperRombadil;

public abstract class CpuEmulatorBus
{
    private long cycles;
    private CpuEmulatorState? attachedState;

    public long Cycles => cycles;

    public byte this[CpuTriple index]
    {
        get => Read(index);
        set => Write(index, value);
    }

    public abstract byte Peek(CpuTriple addr);

    public byte Read(CpuTriple addr)
    {
        PollInterrupts();
        return ReadCore(addr);
    }

    public void Write(CpuTriple addr, byte value)
    {
        PollInterrupts();
        WriteCore(addr, value);
    }

    public void Idle()
    {
        PollInterrupts();
        IdleCore();
    }

    public void ResetCycles() => cycles = 0;

    public void SetCycles(long value) => cycles = value;

    internal void AttachState(CpuEmulatorState state) => attachedState = state;

    private void PollInterrupts()
    {
        CpuEmulatorState? s = attachedState;

        if (s == null || s.IrqLock)
            return;

        if (s.NmiPending)
            s.LatchedNmi = true;

        s.LatchedIrq = (s.IrqPending || s.CartIrqPending) && !s.Interrupt;
    }

    public ushort Word(CpuTriple index)
    {
        byte low = Read(index);
        byte high = Read(index + 1);
        return (ushort)(low | (high << 8));
    }

    public ushort WordBank(byte bank, ushort offset)
    {
        byte low = Read((bank, offset));
        byte high = Read((bank, (ushort)(offset + 1)));
        return (ushort)(low | (high << 8));
    }

    protected void AdvanceCycles(int count) => cycles += count;

    protected abstract byte ReadCore(CpuTriple addr);

    protected abstract void WriteCore(CpuTriple addr, byte value);

    protected virtual void IdleCore() => AdvanceCycles(1);
}
