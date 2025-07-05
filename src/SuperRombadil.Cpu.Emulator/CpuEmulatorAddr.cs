namespace SuperRombadil.Cpu.Emulator;

public readonly struct CpuEmulatorAddr
{
    public static implicit operator CpuEmulatorAddr((CpuTriple, CpuTriple) t) => new(t.Item1, t.Item2);
    public static implicit operator CpuEmulatorAddr(CpuTriple t) => new(t);
    public static implicit operator CpuEmulatorAddr(uint value) => new(value & 0xFFFFFF);
    public static implicit operator CpuEmulatorAddr((byte, ushort) t) => new CpuTriple(t.Item1, t.Item2);
    public static implicit operator CpuEmulatorAddr((byte, byte, byte) t) => new CpuTriple(t.Item1, t.Item2, t.Item3);

    public readonly CpuTriple Low;
    public readonly CpuTriple? High;

    public CpuEmulatorAddr(CpuTriple low, CpuTriple? high)
    {
        Low = low;
        High = high;
    }

    public CpuEmulatorAddr(CpuTriple low)
    {
        Low = low;
        High = low + 1;
    }
}
