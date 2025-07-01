namespace SuperRombadil.Cpu.Emulator;

public readonly struct CpuEmulatorAddr
{
    public static implicit operator CpuEmulatorAddr((CpuTriple, CpuTriple) t) => new(t.Item1, t.Item2);
    public static implicit operator CpuEmulatorAddr(CpuTriple t) => new(t);
    public static implicit operator CpuEmulatorAddr(uint value) => new(value & 0xFFFFFF);
    public static implicit operator CpuEmulatorAddr((byte, ushort) t) => new CpuTriple(t.Item1, t.Item2);
    public static implicit operator CpuEmulatorAddr((byte, byte, byte) t) => new CpuTriple(t.Item1, t.Item2, t.Item3);

    private readonly CpuTriple low;
    private readonly CpuTriple high;

    public CpuTriple Low => low;
    public CpuTriple High => high;

    public CpuEmulatorAddr(CpuTriple low, CpuTriple high)
    {
        this.low = low;
        this.high = high;
    }

    public CpuEmulatorAddr(CpuTriple low)
    {
        this.low = low;
        high = low + 1;
    }
}
