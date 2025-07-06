namespace SuperRombadil.Cpu.Emulator;

internal readonly struct CpuEmulatorOperand(CpuEmulatorState s, CpuEmulatorBus b, CpuEmulatorAddr addr, CpuAddressingMode mode, bool old)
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
            else if (addr.High != null)
                return (b.Read(addr.High.Value), b.Read(addr.Low));
            else return b.Read(addr.Low);
        }
        set
        {
            if (mode == CpuAddressingMode.Accumulator)
                s.AC = value;
            else if (addr.High != null)
            {
                b.Write(addr.High.Value, value.High);
                b.Write(addr.Low, value.Low);
            }
            else b.Write(addr.Low, value.Low);
        }
    }
}
