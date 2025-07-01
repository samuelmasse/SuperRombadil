namespace SuperRombadil.Cpu.Emulator;

public class CpuEmulatorLogger(CpuEmulatorState state, CpuEmulatorBus bus, CpuEmulator65C816 cpu)
{
    public string Log()
    {
        var opcode = bus.Peek(state.PC);
        var LL = bus.Peek((state.K, (ushort)(state.PC + 1)));
        var MM = bus.Peek((state.K, (ushort)(state.PC + 2)));
        var HH = bus.Peek((state.K, (ushort)(state.PC + 3)));

        CpuInstruction instruction;
        CpuAddressingMode mode;

        if (CpuOpcodeMap.TryDecodeOpcode((CpuOpcode)opcode, out var decode))
            (instruction, mode) = decode;
        else return string.Empty;

        return $"{instruction} {mode}";
    }
}
