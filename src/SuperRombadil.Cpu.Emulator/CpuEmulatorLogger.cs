namespace SuperRombadil.Cpu.Emulator;

public class CpuEmulatorLogger(CpuEmulatorState state, CpuEmulatorBus bus, CpuEmulator65C816 cpu)
{
    public string Log()
    {
        var opcode = bus.Peek((state.K, state.PC));
        var LL = bus.Peek((state.K, (ushort)(state.PC + 1)));
        var MM = bus.Peek((state.K, (ushort)(state.PC + 2)));
        var HH = bus.Peek((state.K, (ushort)(state.PC + 3)));

        CpuInstruction instruction;
        CpuAddressingMode mode;

        if (CpuOpcodeMap.TryDecodeOpcode((CpuOpcode)opcode, out var decode))
            (instruction, mode) = decode;
        else return string.Empty;

        var small = cpu.Small(instruction);
        var size = cpu.Size(mode, small);

        string bc = $"{opcode:X2}";
        if (size > 1)
            bc += $" {LL:X2}";
        if (size > 2)
            bc += $" {MM:X2}";
        if (size > 3)
            bc += $" {HH:X2}";

        string p = $"{(state.Negative ? 'N' : 'n')}" +
            $"{(state.Overflow ? 'V' : 'v')}" +
            $"{(state.AccumulatorWidth ? 'M' : 'm')}" +
            $"{(state.IndexWidth ? 'X' : 'x')}" +
            $"{(state.Decimal ? 'D' : 'd')}" +
            $"{(state.Interrupt ? 'I' : 'i')}" +
            $"{(state.Zero ? 'Z' : 'z')}" +
            $"{(state.Carry ? 'C' : 'c')}";

        var reg = state.Reg;
        return $"{state.K:X2}{state.PC:X4}  {$"{instruction}",-30} A:{(ushort)reg.AC:X4} X:{(ushort)reg.X:X4} " +
            $"Y:{(ushort)reg.Y:X4} S:{(ushort)reg.S:X4} D:{(ushort)reg.D:X4} DB:{reg.DBR:X2} P:{p} BC:{bc}";
    }
}
