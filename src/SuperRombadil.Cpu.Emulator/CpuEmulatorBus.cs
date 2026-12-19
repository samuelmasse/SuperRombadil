namespace SuperRombadil;

public abstract class CpuEmulatorBus
{
    private long cycles;
    private Action? cycleStart;

    public long Cycles => cycles;

    public byte this[CpuTriple index]
    {
        get => Read(index);
        set => Write(index, value);
    }

    public abstract byte Peek(CpuTriple addr);

    public byte Read(CpuTriple addr)
    {
        cycleStart?.Invoke();
        return ReadCore(addr);
    }

    public void Write(CpuTriple addr, byte value)
    {
        cycleStart?.Invoke();
        WriteCore(addr, value);
    }

    public void Idle()
    {
        cycleStart?.Invoke();
        IdleCore();
    }

    public void ResetCycles() => cycles = 0;

    public void SetCycles(long value) => cycles = value;

    internal void AttachCycleStart(Action hook) => cycleStart = hook;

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
