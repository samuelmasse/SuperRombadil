namespace SuperRombadil;

internal readonly struct CpuEmulatorOperand(
    CpuEmulatorState s,
    CpuEmulatorBus b,
    CpuEmulatorAddr addr,
    CpuAddressingMode mode,
    bool old,
    CpuWord immediate)
{
    public CpuEmulatorAddr Addr => addr;
    public CpuAddressingMode Mode => mode;
    public bool Old => old;

    public CpuWord V
    {
        get
        {
            if (mode == CpuAddressingMode.Accumulator)
                return s.AC;

            if (mode is CpuAddressingMode.Immediate or CpuAddressingMode.Immediate8)
                return immediate;

            byte low = b.Read(addr.Low);
            return addr.High != null ? new CpuWord(b.Read(addr.High.Value), low) : low;
        }
        set
        {
            if (mode == CpuAddressingMode.Accumulator)
                s.AC = value;
            else if (addr.High != null)
            {
                b.Write(addr.Low, value.Low);
                b.Write(addr.High.Value, value.High);
            }
            else b.Write(addr.Low, value.Low);
        }
    }
}
