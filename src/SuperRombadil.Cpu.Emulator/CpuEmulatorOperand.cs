namespace SuperRombadil.Cpu.Emulator;

internal readonly struct CpuEmulatorOperand(CpuEmulatorState s, CpuEmulatorBus b, CpuEmulatorAddr addr, CpuAddressingMode mode)
{
    public CpuEmulatorAddr Addr => addr;
    public CpuAddressingMode Mode => mode;

    public CpuWord V
    {
        get
        {
            if (mode == CpuAddressingMode.Accumulator)
                return s.AC;
            else return (b.Read(Addr.High), b.Read(Addr.Low));
        }
        set
        {
            if (mode == CpuAddressingMode.Accumulator)
                s.AC = value;
            else
            {
                b.Write(Addr.High, value.High);
                b.Write(Addr.Low, value.Low);
            }
        }
    }
}
