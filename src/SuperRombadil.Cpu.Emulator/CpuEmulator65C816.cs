namespace SuperRombadil;

public class CpuEmulator65C816
{
    private readonly CpuEmulatorState state;
    private readonly CpuEmulatorBus bus;

    public CpuEmulator65C816(CpuEmulatorState state, CpuEmulatorBus bus)
    {
        this.state = state;
        this.bus = bus;
        bus.AttachCycleStart(PollInterrupts);
    }

    public void Reset() => Reset(bus.WordBank(0, 0xFFFC));

    public void Reset(ushort pc)
    {
        state.Reg = default;
        state.ClearControl();
        bus.ResetCycles();
        state.Cycles = 0;
        state.PC = pc;
        state.Reg.S = 0x01FF;
        state.Reg.Interrupt = true;
        state.Reg.AccumulatorWidth = true;
        state.Reg.IndexWidth = true;
        state.Reg.Emulation = true;
    }

    public void TriggerNmi()
    {
        state.NmiPending = true;
        state.LatchedNmi = true;
    }

    public void SetIrq(bool asserted)
    {
        state.IrqPending = asserted;
        state.LatchedIrq = asserted && !state.Interrupt;
    }

    public void Step()
    {
        if (state.Stopped)
        {
            bus.Idle();
            state.Cycles = bus.Cycles;
            return;
        }

        if (state.Waiting)
        {
            StepWaiting();
            state.Cycles = bus.Cycles;
            return;
        }

        if (state.LatchedNmi)
        {
            state.LatchedNmi = false;
            state.NmiPending = false;
            state.IrqLock = false;
            new CpuEmulatorProcessor(state, bus).HardwareInterrupt(0xFFEA, 0xFFFA);
            state.Cycles = bus.Cycles;
            return;
        }

        if (state.LatchedIrq)
        {
            state.LatchedIrq = false;
            state.IrqLock = false;
            new CpuEmulatorProcessor(state, bus).HardwareInterrupt(0xFFEE, 0xFFFE);
            state.Cycles = bus.Cycles;
            return;
        }

        state.IrqLock = false;
        byte code = bus[(state.K, state.PC)];

        if (!CpuOpcodeMap.TryDecodeOpcode((CpuOpcode)code, out var decode))
            throw new InvalidOperationException($"Unknown 65C816 opcode 0x{code:X2} at {state.K:X2}:{state.PC:X4}.");

        Step(decode.Item1, decode.Item2);
        state.Cycles = bus.Cycles;
    }

    public bool Small(CpuInstruction instruction)
    {
        var (acc, idx) = CpuImmediateMap.Get(instruction);
        return (acc && state.AccumulatorWidth) || (idx && state.IndexWidth);
    }

    public int Size(CpuAddressingMode mode, bool small)
    {
        int size = CpuAddressingModeSize.Get(mode);
        return mode == CpuAddressingMode.Immediate && small ? size - 1 : size;
    }

    private void PollInterrupts()
    {
        if (state.IrqLock)
            return;

        if (state.NmiPending)
            state.LatchedNmi = true;

        state.LatchedIrq = (state.IrqPending || state.CartIrqPending) && !state.Interrupt;
    }

    private void StepWaiting()
    {
        bool irq = state.IrqPending || state.CartIrqPending;

        if (!state.NmiPending && !irq)
        {
            bus.Idle();
            return;
        }

        state.Waiting = false;
        state.IrqLock = false;

        if (state.NmiPending)
        {
            state.NmiPending = false;
            state.LatchedNmi = false;
            new CpuEmulatorProcessor(state, bus).HardwareInterrupt(0xFFEA, 0xFFFA);
            return;
        }

        if (irq && !state.Interrupt)
        {
            state.LatchedIrq = false;
            new CpuEmulatorProcessor(state, bus).HardwareInterrupt(0xFFEE, 0xFFFE);
            return;
        }

        bus.Idle();
    }

    private void Step(CpuInstruction instruction, CpuAddressingMode mode)
    {
        bool old = CpuOldMap.Get(instruction) && mode != CpuAddressingMode.AbsoluteIndirectX;
        bool small = Small(instruction);
        int size = Size(mode, small);
        bool writeOrRmw = IsWriteOrRmw(instruction);

        byte ll = size > 1 ? bus[(state.K, (ushort)(state.PC + 1))] : (byte)0;
        byte mm = size > 2 ? bus[(state.K, (ushort)(state.PC + 2))] : (byte)0;
        byte hh = size > 3 ? bus[(state.K, (ushort)(state.PC + 3))] : (byte)0;

        var addr = ResolveAddr(mode, new(state, bus, (hh, mm, ll), state.DBR, state.Emulation, old, writeOrRmw));

        if (small)
            addr = new(addr.Low, null);

        CpuWord immediate = new(mm, ll);
        var exec = new CpuEmulatorExecutor(state, bus, new(state, bus), new(state, bus, addr, mode, old, immediate));
        state.PC += (ushort)size;

        if (!ExecuteAluOrFlow(instruction, exec) && !ExecuteFlagsAndMemory(instruction, exec))
            ExecuteStackAndTransfer(instruction, exec);
    }

    private static bool IsWriteOrRmw(CpuInstruction instruction) => instruction is
        CpuInstruction.STA or CpuInstruction.STX or CpuInstruction.STY or CpuInstruction.STZ or
        CpuInstruction.INC or CpuInstruction.DEC or CpuInstruction.ASL or CpuInstruction.LSR or
        CpuInstruction.ROL or CpuInstruction.ROR or CpuInstruction.TRB or CpuInstruction.TSB;

    private static bool ExecuteAluOrFlow(CpuInstruction instruction, CpuEmulatorExecutor exec)
    {
        switch (instruction)
        {
            case CpuInstruction.ADC: exec.Adc(); return true;
            case CpuInstruction.SBC: exec.Sbc(); return true;
            case CpuInstruction.CMP: exec.Cmp(); return true;
            case CpuInstruction.CPX: exec.Cpx(); return true;
            case CpuInstruction.CPY: exec.Cpy(); return true;
            case CpuInstruction.INC: exec.Inc(); return true;
            case CpuInstruction.DEC: exec.Dec(); return true;
            case CpuInstruction.INX: exec.Inx(); return true;
            case CpuInstruction.INY: exec.Iny(); return true;
            case CpuInstruction.DEX: exec.Dex(); return true;
            case CpuInstruction.DEY: exec.Dey(); return true;
            case CpuInstruction.AND: exec.And(); return true;
            case CpuInstruction.EOR: exec.Eor(); return true;
            case CpuInstruction.ORA: exec.Ora(); return true;
            case CpuInstruction.BIT: exec.Bit(); return true;
            case CpuInstruction.TRB: exec.Trb(); return true;
            case CpuInstruction.TSB: exec.Tsb(); return true;
            case CpuInstruction.ASL: exec.Asl(); return true;
            case CpuInstruction.LSR: exec.Lsr(); return true;
            case CpuInstruction.ROL: exec.Rol(); return true;
            case CpuInstruction.ROR: exec.Ror(); return true;
            case CpuInstruction.BCC: exec.Bcc(); return true;
            case CpuInstruction.BCS: exec.Bcs(); return true;
            case CpuInstruction.BEQ: exec.Beq(); return true;
            case CpuInstruction.BMI: exec.Bmi(); return true;
            case CpuInstruction.BNE: exec.Bne(); return true;
            case CpuInstruction.BPL: exec.Bpl(); return true;
            case CpuInstruction.BRA: exec.Bra(); return true;
            case CpuInstruction.BVC: exec.Bvc(); return true;
            case CpuInstruction.BVS: exec.Bvs(); return true;
            case CpuInstruction.BRL: exec.Brl(); return true;
            case CpuInstruction.JMP: exec.Jmp(); return true;
            case CpuInstruction.JSL: exec.Jsl(); return true;
            case CpuInstruction.JSR: exec.Jsr(); return true;
            case CpuInstruction.RTS: exec.Rts(); return true;
            case CpuInstruction.RTL: exec.Rtl(); return true;
            case CpuInstruction.BRK: exec.Brk(); return true;
            case CpuInstruction.COP: exec.Cop(); return true;
            case CpuInstruction.RTI: exec.Rti(); return true;
            default: return false;
        }
    }

    private static bool ExecuteFlagsAndMemory(CpuInstruction instruction, CpuEmulatorExecutor exec)
    {
        switch (instruction)
        {
            case CpuInstruction.CLC: exec.Clc(); return true;
            case CpuInstruction.CLD: exec.Cld(); return true;
            case CpuInstruction.CLI: exec.Cli(); return true;
            case CpuInstruction.CLV: exec.Clv(); return true;
            case CpuInstruction.SEC: exec.Sec(); return true;
            case CpuInstruction.SED: exec.Sed(); return true;
            case CpuInstruction.SEI: exec.Sei(); return true;
            case CpuInstruction.REP: exec.Rep(); return true;
            case CpuInstruction.SEP: exec.Sep(); return true;
            case CpuInstruction.LDA: exec.Lda(); return true;
            case CpuInstruction.LDX: exec.Ldx(); return true;
            case CpuInstruction.LDY: exec.Ldy(); return true;
            case CpuInstruction.STA: exec.Sta(); return true;
            case CpuInstruction.STX: exec.Stx(); return true;
            case CpuInstruction.STY: exec.Sty(); return true;
            case CpuInstruction.STZ: exec.Stz(); return true;
            case CpuInstruction.MVN: exec.Mvn(); return true;
            case CpuInstruction.MVP: exec.Mvp(); return true;
            case CpuInstruction.NOP: exec.Nop(); return true;
            case CpuInstruction.WDM: exec.Wdm(); return true;
            default: return false;
        }
    }

    private static void ExecuteStackAndTransfer(CpuInstruction instruction, CpuEmulatorExecutor exec)
    {
        switch (instruction)
        {
            case CpuInstruction.PEA: exec.Pea(); break;
            case CpuInstruction.PEI: exec.Pei(); break;
            case CpuInstruction.PER: exec.Per(); break;
            case CpuInstruction.PHA: exec.Pha(); break;
            case CpuInstruction.PHX: exec.Phx(); break;
            case CpuInstruction.PHY: exec.Phy(); break;
            case CpuInstruction.PLA: exec.Pla(); break;
            case CpuInstruction.PLX: exec.Plx(); break;
            case CpuInstruction.PLY: exec.Ply(); break;
            case CpuInstruction.PHB: exec.Phb(); break;
            case CpuInstruction.PHD: exec.Phd(); break;
            case CpuInstruction.PHK: exec.Phk(); break;
            case CpuInstruction.PHP: exec.Php(); break;
            case CpuInstruction.PLB: exec.Plb(); break;
            case CpuInstruction.PLD: exec.Pld(); break;
            case CpuInstruction.PLP: exec.Plp(); break;
            case CpuInstruction.STP: exec.Stp(); break;
            case CpuInstruction.WAI: exec.Wai(); break;
            case CpuInstruction.TAX: exec.Tax(); break;
            case CpuInstruction.TAY: exec.Tay(); break;
            case CpuInstruction.TSX: exec.Tsx(); break;
            case CpuInstruction.TXA: exec.Txa(); break;
            case CpuInstruction.TXS: exec.Txs(); break;
            case CpuInstruction.TXY: exec.Txy(); break;
            case CpuInstruction.TYA: exec.Tya(); break;
            case CpuInstruction.TYX: exec.Tyx(); break;
            case CpuInstruction.TCD: exec.Tcd(); break;
            case CpuInstruction.TCS: exec.Tcs(); break;
            case CpuInstruction.TDC: exec.Tdc(); break;
            case CpuInstruction.TSC: exec.Tsc(); break;
            case CpuInstruction.XBA: exec.Xba(); break;
            case CpuInstruction.XCE: exec.Xce(); break;
        }
    }

    private static CpuEmulatorAddr ResolveAddr(CpuAddressingMode mode, CpuEmulatorAddresser addr) => mode switch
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
        CpuAddressingMode.Immediate or CpuAddressingMode.Immediate8 => addr.Immediate(),
        CpuAddressingMode.Implied => default,
        CpuAddressingMode.Long => addr.Long(),
        CpuAddressingMode.LongX => addr.LongX(),
        CpuAddressingMode.Relative8 => addr.Relative8(),
        CpuAddressingMode.Relative16 => addr.Relative16(),
        CpuAddressingMode.SourceDestination => addr.SourceDestination(),
        CpuAddressingMode.StackRelative => addr.StackRelative(),
        CpuAddressingMode.StackRelativeIndirectY => addr.StackRelativeIndirectY(),
        _ => throw new UnreachableException(),
    };
}
