namespace SuperRombadil;

public class CpuEmulator65C816
{
    private const byte FlagOld = 1 << 0;
    private const byte FlagAccImm = 1 << 1;
    private const byte FlagIdxImm = 1 << 2;
    private const byte FlagWriteOrRmw = 1 << 3;
    private const byte FlagImmediate = 1 << 4;
    private const byte FlagValid = 1 << 5;

    private static readonly OpcodeInfo[] opcodeTable = BuildOpcodeTable();

    private readonly CpuEmulatorState state;
    private readonly CpuEmulatorBus bus;

    public CpuEmulator65C816(CpuEmulatorState state, CpuEmulatorBus bus)
    {
        this.state = state;
        this.bus = bus;
        bus.AttachState(state);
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
        byte k = state.K;
        ushort pc = state.PC;
        byte code = bus.Read((k, pc));
        ref readonly OpcodeInfo info = ref opcodeTable[code];

        if ((info.Flags & FlagValid) == 0)
            throw new InvalidOperationException($"Unknown 65C816 opcode 0x{code:X2} at {k:X2}:{pc:X4}.");

        StepDecoded(in info, k, pc);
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

    private void StepDecoded(in OpcodeInfo info, byte k, ushort pc)
    {
        byte flags = info.Flags;
        bool old = (flags & FlagOld) != 0;
        bool small = ((flags & FlagAccImm) != 0 && state.AccumulatorWidth)
            || ((flags & FlagIdxImm) != 0 && state.IndexWidth);
        int size = (flags & FlagImmediate) != 0 && small ? info.BaseSize - 1 : info.BaseSize;

        byte ll = size > 1 ? bus.Read((k, (ushort)(pc + 1))) : (byte)0;
        byte mm = size > 2 ? bus.Read((k, (ushort)(pc + 2))) : (byte)0;
        byte hh = size > 3 ? bus.Read((k, (ushort)(pc + 3))) : (byte)0;

        CpuAddressingMode mode = info.Mode;
        CpuEmulatorAddr addr = mode is CpuAddressingMode.Implied or CpuAddressingMode.Accumulator
            ? default
            : ResolveAddr(
                mode,
                new(state, bus, (hh, mm, ll), state.DBR, state.Emulation, old, (flags & FlagWriteOrRmw) != 0));

        if (small)
            addr = new(addr.Low, null);

        CpuWord immediate = new(mm, ll);
        var exec = new CpuEmulatorExecutor(state, bus, new(state, bus), new(state, bus, addr, mode, old, immediate));
        state.PC = (ushort)(pc + size);
        CpuEmulatorDispatch.Execute(info.Instruction, exec);
    }

    private static bool IsWriteOrRmw(CpuInstruction instruction) => instruction is
        CpuInstruction.STA or CpuInstruction.STX or CpuInstruction.STY or CpuInstruction.STZ or
        CpuInstruction.INC or CpuInstruction.DEC or CpuInstruction.ASL or CpuInstruction.LSR or
        CpuInstruction.ROL or CpuInstruction.ROR or CpuInstruction.TRB or CpuInstruction.TSB;

    private static OpcodeInfo[] BuildOpcodeTable()
    {
        var table = new OpcodeInfo[256];

        for (int code = 0; code < 256; code++)
        {
            if (!CpuOpcodeMap.TryDecodeOpcode((CpuOpcode)code, out var decode))
                continue;

            var (instruction, mode) = decode;
            var (accImm, idxImm) = CpuImmediateMap.Get(instruction);
            byte flags = FlagValid;
            if (CpuOldMap.Get(instruction) && mode != CpuAddressingMode.AbsoluteIndirectX) flags |= FlagOld;
            if (accImm) flags |= FlagAccImm;
            if (idxImm) flags |= FlagIdxImm;
            if (IsWriteOrRmw(instruction)) flags |= FlagWriteOrRmw;
            if (mode == CpuAddressingMode.Immediate) flags |= FlagImmediate;
            table[code] = new(instruction, mode, (byte)CpuAddressingModeSize.Get(mode), flags);
        }

        return table;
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

    private readonly struct OpcodeInfo(CpuInstruction instruction, CpuAddressingMode mode, byte baseSize, byte flags)
    {
        public readonly CpuInstruction Instruction = instruction;
        public readonly CpuAddressingMode Mode = mode;
        public readonly byte BaseSize = baseSize;
        public readonly byte Flags = flags;
    }
}
