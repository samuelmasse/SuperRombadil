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
            case CpuInstruction.CMP: exec.Cmp(); break;
            case CpuInstruction.CPX: exec.Cpx(); break;
            case CpuInstruction.CPY: exec.Cpy(); break;
            case CpuInstruction.INC: exec.Inc(); break;
            case CpuInstruction.DEC: exec.Dec(); break;
            case CpuInstruction.INX: exec.Inx(); break;
            case CpuInstruction.INY: exec.Iny(); break;
            case CpuInstruction.DEX: exec.Dex(); break;
            case CpuInstruction.DEY: exec.Dey(); break;
            case CpuInstruction.AND: exec.And(); break;
            case CpuInstruction.EOR: exec.Eor(); break;
            case CpuInstruction.ORA: exec.Ora(); break;
            case CpuInstruction.BIT: exec.Bit(); break;
            case CpuInstruction.TRB: exec.Trb(); break;
            case CpuInstruction.TSB: exec.Tsb(); break;
            case CpuInstruction.ASL: exec.Asl(); break;
            case CpuInstruction.LSR: exec.Lsr(); break;
            case CpuInstruction.ROL: exec.Rol(); break;
            case CpuInstruction.ROR: exec.Ror(); break;
            case CpuInstruction.BCC: exec.Bcc(); break;
            case CpuInstruction.BCS: exec.Bcs(); break;
            case CpuInstruction.BEQ: exec.Beq(); break;
            case CpuInstruction.BMI: exec.Bmi(); break;
            case CpuInstruction.BNE: exec.Bne(); break;
            case CpuInstruction.BPL: exec.Bpl(); break;
            case CpuInstruction.BRA: exec.Bra(); break;
            case CpuInstruction.BVC: exec.Bvc(); break;
            case CpuInstruction.BVS: exec.Bvs(); break;
            case CpuInstruction.BRL: exec.Brl(); break;
            case CpuInstruction.JMP: exec.Jmp(); break;
            case CpuInstruction.JSL: exec.Jsl(); break;
            case CpuInstruction.JSR: exec.Jsr(); break;
            case CpuInstruction.RTS: exec.Rts(); break;
            case CpuInstruction.RTL: exec.Rtl(); break;
            case CpuInstruction.BRK: exec.Brk(); break;
            case CpuInstruction.COP: exec.Cop(); break;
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
