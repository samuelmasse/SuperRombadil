namespace SuperRombadil.Cpu.Emulator;

internal readonly struct CpuEmulatorExecutor(CpuEmulatorState s, CpuEmulatorBus b, CpuEmulatorProcessor p, CpuEmulatorOperand op)
{
    internal void Adc() => p.AC = p.AddWithCarry(op.V);
    internal void Sbc() => p.AC = p.SubWithBorrow(op.V);
}
