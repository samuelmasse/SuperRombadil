namespace SuperRombadil.Cpu.Emulator;

public class CpuEmulator65C816(CpuEmulatorState state, CpuEmulatorBus bus)
{
    public void Reset(ushort? pc = null)
    {
        state.Reg = default;
        state.Cycles = 0;
        state.PC = pc ?? bus.Word((0, 0xFFFC));
        state.Reg.S = 0x01FF;
        state.Reg.Interrupt = true;
        state.Reg.AccumulatorWidth = true;
        state.Reg.IndexWidth = true;
        state.Reg.Emulation = true;
    }

    public void Step()
    {
        var code = bus[(state.K, state.PC)];

        if (CpuOpcodeMap.TryDecodeOpcode((CpuOpcode)code, out var decode))
        {
            var (instruction, mode) = decode;
            Step(instruction, mode);
        }
        else throw new Exception();
    }

    private void Step(CpuInstruction instruction, CpuAddressingMode mode)
    {
        int size = Size(instruction, mode);
        var addr = Addr(instruction, mode);
        var exec = new CpuEmulatorExecutor(state, bus, new(state, bus), new(state, bus, addr, mode));

        switch (instruction)
        {
            case CpuInstruction.ADC: exec.Adc(); break;
            case CpuInstruction.SBC: exec.Sbc(); break;
        }

        state.PC += (ushort)size;
    }

    public int Size(CpuInstruction instruction, CpuAddressingMode mode)
    {
        int size = CpuAddressingModeSize.Get(mode);

        if (mode == CpuAddressingMode.Immediate)
        {
            var (acc, idx) = CpuImmediateMap.Get(instruction);
            if (acc && state.AccumulatorWidth)
                size--;
            if (idx && state.IndexWidth)
                size--;
        }

        return size;
    }

    public CpuEmulatorAddr Addr(CpuInstruction instruction, CpuAddressingMode mode)
    {
        var LL = bus[(state.K, (ushort)(state.PC + 1))];
        var MM = bus[(state.K, (ushort)(state.PC + 2))];
        var HH = bus[(state.K, (ushort)(state.PC + 3))];
        var old = CpuOldMap.Get(instruction);
        return Addr(mode, new(state, bus, (HH, MM, LL), state.DBR, state.Emulation, old));
    }

    private CpuEmulatorAddr Addr(CpuAddressingMode mode, CpuEmulatorAddresser addr) => mode switch
    {
        CpuAddressingMode.Absolute => addr.Absolute(),
        CpuAddressingMode.AbsoluteJump => addr.AbsoluteJump(),
        CpuAddressingMode.AbsoluteX => addr.AbsoluteX(),
        CpuAddressingMode.AbsoluteY => addr.AbsoluteY(),
        CpuAddressingMode.AbsoluteIndirect => addr.AbsoluteIndirect(),
        CpuAddressingMode.AbsoluteIndirectLong => addr.AbsoluteIndirectLong(),
        CpuAddressingMode.AbsoluteIndirectX => addr.AbsoluteIndirectX(),
        CpuAddressingMode.Accumulator => default,
        CpuAddressingMode.Direct => addr.Direct(),
        CpuAddressingMode.DirectX => addr.DirectX(),
        CpuAddressingMode.DirectY => addr.DirectY(),
        CpuAddressingMode.DirectIndirect => addr.DirectIndirect(),
        CpuAddressingMode.DirectIndirectLong => addr.DirectIndirectLong(),
        CpuAddressingMode.DirectIndirectX => addr.DirectIndirectX(),
        CpuAddressingMode.DirectIndirectY => addr.DirectIndirectY(),
        CpuAddressingMode.DirectIndirectLongY => addr.DirectIndirectLongY(),
        CpuAddressingMode.Immediate => addr.Immediate(),
        CpuAddressingMode.Implied => default,
        CpuAddressingMode.Long => addr.Long(),
        CpuAddressingMode.LongX => addr.LongX(),
        CpuAddressingMode.Relative8 => addr.Relative8(),
        CpuAddressingMode.Relative16 => addr.Relative16(),
        CpuAddressingMode.SourceDestination => addr.SourceDestination(),
        CpuAddressingMode.StackRelative => addr.StackRelative(),
        CpuAddressingMode.StackRelativeIndirectY => addr.StackRelativeIndirectY(),
        _ => throw new NotImplementedException(),
    };
}
