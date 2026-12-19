namespace SuperRombadil;

public static class CpuOpcodeMap
{
    private static readonly Dictionary<(CpuInstruction, CpuAddressingMode), CpuOpcode> toOpcode = [];
    private static readonly (CpuInstruction, CpuAddressingMode)?[] fromOpcode =
        new (CpuInstruction, CpuAddressingMode)?[0x100];

    static CpuOpcodeMap()
    {
        RegisterAlu15(CpuInstruction.ADC,
            CpuOpcode.ADC_IM, CpuOpcode.ADC_D, CpuOpcode.ADC_DX, CpuOpcode.ADC_ABS, CpuOpcode.ADC_ABSX,
            CpuOpcode.ADC_ABSY, CpuOpcode.ADC_DIX, CpuOpcode.ADC_DIY, CpuOpcode.ADC_DI, CpuOpcode.ADC_DIL,
            CpuOpcode.ADC_DILY, CpuOpcode.ADC_STK, CpuOpcode.ADC_STKY, CpuOpcode.ADC_LNG, CpuOpcode.ADC_LNGX);

        RegisterAlu15(CpuInstruction.SBC,
            CpuOpcode.SBC_IM, CpuOpcode.SBC_D, CpuOpcode.SBC_DX, CpuOpcode.SBC_ABS, CpuOpcode.SBC_ABSX,
            CpuOpcode.SBC_ABSY, CpuOpcode.SBC_DIX, CpuOpcode.SBC_DIY, CpuOpcode.SBC_DI, CpuOpcode.SBC_DIL,
            CpuOpcode.SBC_DILY, CpuOpcode.SBC_STK, CpuOpcode.SBC_STKY, CpuOpcode.SBC_LNG, CpuOpcode.SBC_LNGX);

        RegisterAlu15(CpuInstruction.CMP,
            CpuOpcode.CMP_IM, CpuOpcode.CMP_D, CpuOpcode.CMP_DX, CpuOpcode.CMP_ABS, CpuOpcode.CMP_ABSX,
            CpuOpcode.CMP_ABSY, CpuOpcode.CMP_DIX, CpuOpcode.CMP_DIY, CpuOpcode.CMP_DI, CpuOpcode.CMP_DIL,
            CpuOpcode.CMP_DILY, CpuOpcode.CMP_STK, CpuOpcode.CMP_STKY, CpuOpcode.CMP_LNG, CpuOpcode.CMP_LNGX);

        RegisterAlu15(CpuInstruction.AND,
            CpuOpcode.AND_IM, CpuOpcode.AND_D, CpuOpcode.AND_DX, CpuOpcode.AND_ABS, CpuOpcode.AND_ABSX,
            CpuOpcode.AND_ABSY, CpuOpcode.AND_DIX, CpuOpcode.AND_DIY, CpuOpcode.AND_DI, CpuOpcode.AND_DIL,
            CpuOpcode.AND_DILY, CpuOpcode.AND_STK, CpuOpcode.AND_STKY, CpuOpcode.AND_LNG, CpuOpcode.AND_LNGX);

        RegisterAlu15(CpuInstruction.EOR,
            CpuOpcode.EOR_IM, CpuOpcode.EOR_D, CpuOpcode.EOR_DX, CpuOpcode.EOR_ABS, CpuOpcode.EOR_ABSX,
            CpuOpcode.EOR_ABSY, CpuOpcode.EOR_DIX, CpuOpcode.EOR_DIY, CpuOpcode.EOR_DI, CpuOpcode.EOR_DIL,
            CpuOpcode.EOR_DILY, CpuOpcode.EOR_STK, CpuOpcode.EOR_STKY, CpuOpcode.EOR_LNG, CpuOpcode.EOR_LNGX);

        RegisterAlu15(CpuInstruction.ORA,
            CpuOpcode.ORA_IM, CpuOpcode.ORA_D, CpuOpcode.ORA_DX, CpuOpcode.ORA_ABS, CpuOpcode.ORA_ABSX,
            CpuOpcode.ORA_ABSY, CpuOpcode.ORA_DIX, CpuOpcode.ORA_DIY, CpuOpcode.ORA_DI, CpuOpcode.ORA_DIL,
            CpuOpcode.ORA_DILY, CpuOpcode.ORA_STK, CpuOpcode.ORA_STKY, CpuOpcode.ORA_LNG, CpuOpcode.ORA_LNGX);

        RegisterAlu15(CpuInstruction.LDA,
            CpuOpcode.LDA_IM, CpuOpcode.LDA_D, CpuOpcode.LDA_DX, CpuOpcode.LDA_ABS, CpuOpcode.LDA_ABSX,
            CpuOpcode.LDA_ABSY, CpuOpcode.LDA_DIX, CpuOpcode.LDA_DIY, CpuOpcode.LDA_DI, CpuOpcode.LDA_DIL,
            CpuOpcode.LDA_DILY, CpuOpcode.LDA_STK, CpuOpcode.LDA_STKY, CpuOpcode.LDA_LNG, CpuOpcode.LDA_LNGX);

        Register(CpuInstruction.STA,
            (CpuAddressingMode.DirectIndirectX, CpuOpcode.STA_DIX), (CpuAddressingMode.StackRelative, CpuOpcode.STA_STK),
            (CpuAddressingMode.Direct, CpuOpcode.STA_D), (CpuAddressingMode.DirectIndirectLong, CpuOpcode.STA_DIL),
            (CpuAddressingMode.Absolute, CpuOpcode.STA_ABS), (CpuAddressingMode.Long, CpuOpcode.STA_LNG),
            (CpuAddressingMode.DirectIndirectY, CpuOpcode.STA_DIY), (CpuAddressingMode.DirectIndirect, CpuOpcode.STA_DI),
            (CpuAddressingMode.StackRelativeIndirectY, CpuOpcode.STA_STKY), (CpuAddressingMode.DirectX, CpuOpcode.STA_DX),
            (CpuAddressingMode.DirectIndirectLongY, CpuOpcode.STA_DILY), (CpuAddressingMode.AbsoluteY, CpuOpcode.STA_ABSY),
            (CpuAddressingMode.AbsoluteX, CpuOpcode.STA_ABSX), (CpuAddressingMode.LongX, CpuOpcode.STA_LNGX));

        Register(CpuInstruction.CPX, (CpuAddressingMode.Immediate, CpuOpcode.CPX_IM),
            (CpuAddressingMode.Direct, CpuOpcode.CPX_D), (CpuAddressingMode.Absolute, CpuOpcode.CPX_ABS));
        Register(CpuInstruction.CPY, (CpuAddressingMode.Immediate, CpuOpcode.CPY_IM),
            (CpuAddressingMode.Direct, CpuOpcode.CPY_D), (CpuAddressingMode.Absolute, CpuOpcode.CPY_ABS));

        RegisterRmw5(CpuInstruction.DEC, CpuOpcode.DEC_ACC, CpuOpcode.DEC_D, CpuOpcode.DEC_ABS, CpuOpcode.DEC_DX, CpuOpcode.DEC_ABSX);
        RegisterRmw5(CpuInstruction.INC, CpuOpcode.INC_ACC, CpuOpcode.INC_D, CpuOpcode.INC_ABS, CpuOpcode.INC_DX, CpuOpcode.INC_ABSX);
        RegisterRmw5(CpuInstruction.ASL, CpuOpcode.ASL_ACC, CpuOpcode.ASL_D, CpuOpcode.ASL_ABS, CpuOpcode.ASL_DX, CpuOpcode.ASL_ABSX);
        RegisterRmw5(CpuInstruction.LSR, CpuOpcode.LSR_ACC, CpuOpcode.LSR_D, CpuOpcode.LSR_ABS, CpuOpcode.LSR_DX, CpuOpcode.LSR_ABSX);
        RegisterRmw5(CpuInstruction.ROL, CpuOpcode.ROL_ACC, CpuOpcode.ROL_D, CpuOpcode.ROL_ABS, CpuOpcode.ROL_DX, CpuOpcode.ROL_ABSX);
        RegisterRmw5(CpuInstruction.ROR, CpuOpcode.ROR_ACC, CpuOpcode.ROR_D, CpuOpcode.ROR_ABS, CpuOpcode.ROR_DX, CpuOpcode.ROR_ABSX);

        Register(CpuInstruction.BIT, (CpuAddressingMode.Direct, CpuOpcode.BIT_D), (CpuAddressingMode.Absolute, CpuOpcode.BIT_ABS),
            (CpuAddressingMode.DirectX, CpuOpcode.BIT_DX), (CpuAddressingMode.AbsoluteX, CpuOpcode.BIT_ABSX),
            (CpuAddressingMode.Immediate, CpuOpcode.BIT_IM));
        Register(CpuInstruction.TRB, (CpuAddressingMode.Direct, CpuOpcode.TRB_D), (CpuAddressingMode.Absolute, CpuOpcode.TRB_ABS));
        Register(CpuInstruction.TSB, (CpuAddressingMode.Direct, CpuOpcode.TSB_D), (CpuAddressingMode.Absolute, CpuOpcode.TSB_ABS));

        Register(CpuInstruction.LDX, (CpuAddressingMode.Immediate, CpuOpcode.LDX_IM), (CpuAddressingMode.Direct, CpuOpcode.LDX_D),
            (CpuAddressingMode.Absolute, CpuOpcode.LDX_ABS), (CpuAddressingMode.DirectY, CpuOpcode.LDX_DY),
            (CpuAddressingMode.AbsoluteY, CpuOpcode.LDX_ABSY));
        Register(CpuInstruction.LDY, (CpuAddressingMode.Immediate, CpuOpcode.LDY_IM), (CpuAddressingMode.Direct, CpuOpcode.LDY_D),
            (CpuAddressingMode.Absolute, CpuOpcode.LDY_ABS), (CpuAddressingMode.DirectX, CpuOpcode.LDY_DX),
            (CpuAddressingMode.AbsoluteX, CpuOpcode.LDY_ABSX));
        Register(CpuInstruction.STX, (CpuAddressingMode.Direct, CpuOpcode.STX_D), (CpuAddressingMode.Absolute, CpuOpcode.STX_ABS),
            (CpuAddressingMode.DirectY, CpuOpcode.STX_DY));
        Register(CpuInstruction.STY, (CpuAddressingMode.Direct, CpuOpcode.STY_D), (CpuAddressingMode.Absolute, CpuOpcode.STY_ABS),
            (CpuAddressingMode.DirectX, CpuOpcode.STY_DX));
        Register(CpuInstruction.STZ, (CpuAddressingMode.Direct, CpuOpcode.STZ_D), (CpuAddressingMode.DirectX, CpuOpcode.STZ_DX),
            (CpuAddressingMode.Absolute, CpuOpcode.STZ_ABS), (CpuAddressingMode.AbsoluteX, CpuOpcode.STZ_ABSX));

        Register(CpuInstruction.JMP, (CpuAddressingMode.AbsoluteJump, CpuOpcode.JMP_ABS), (CpuAddressingMode.Long, CpuOpcode.JMP_LNG),
            (CpuAddressingMode.AbsoluteIndirect, CpuOpcode.JMP_AI), (CpuAddressingMode.AbsoluteIndirectX, CpuOpcode.JMP_AIX),
            (CpuAddressingMode.AbsoluteIndirectLong, CpuOpcode.JMP_AIL));
        Register(CpuInstruction.JSR, (CpuAddressingMode.AbsoluteJump, CpuOpcode.JSR),
            (CpuAddressingMode.AbsoluteIndirectX, CpuOpcode.JSR_AIX));
        Register(CpuInstruction.JSL, CpuAddressingMode.Long, CpuOpcode.JSL);
        Register(CpuInstruction.BRL, CpuAddressingMode.Relative16, CpuOpcode.BRL);

        RegisterMode(CpuAddressingMode.Relative8,
            (CpuInstruction.BCC, CpuOpcode.BCC), (CpuInstruction.BCS, CpuOpcode.BCS), (CpuInstruction.BEQ, CpuOpcode.BEQ),
            (CpuInstruction.BMI, CpuOpcode.BMI), (CpuInstruction.BNE, CpuOpcode.BNE), (CpuInstruction.BPL, CpuOpcode.BPL),
            (CpuInstruction.BRA, CpuOpcode.BRA), (CpuInstruction.BVC, CpuOpcode.BVC), (CpuInstruction.BVS, CpuOpcode.BVS));

        RegisterMode(CpuAddressingMode.Immediate8,
            (CpuInstruction.BRK, CpuOpcode.BRK), (CpuInstruction.COP, CpuOpcode.COP), (CpuInstruction.REP, CpuOpcode.REP),
            (CpuInstruction.SEP, CpuOpcode.SEP), (CpuInstruction.WDM, CpuOpcode.WDM_IM));

        Register(CpuInstruction.MVN, CpuAddressingMode.SourceDestination, CpuOpcode.MVN_SRCDST);
        Register(CpuInstruction.MVP, CpuAddressingMode.SourceDestination, CpuOpcode.MVP_SRCDST);
        Register(CpuInstruction.PEA, CpuAddressingMode.Immediate, CpuOpcode.PEA_IM);
        Register(CpuInstruction.PEI, CpuAddressingMode.Direct, CpuOpcode.PEI_D);
        Register(CpuInstruction.PER, CpuAddressingMode.Immediate, CpuOpcode.PER_IM);

        RegisterMode(CpuAddressingMode.Implied,
            (CpuInstruction.DEX, CpuOpcode.DEX), (CpuInstruction.DEY, CpuOpcode.DEY),
            (CpuInstruction.INX, CpuOpcode.INX), (CpuInstruction.INY, CpuOpcode.INY),
            (CpuInstruction.RTS, CpuOpcode.RTS), (CpuInstruction.RTL, CpuOpcode.RTL), (CpuInstruction.RTI, CpuOpcode.RTI),
            (CpuInstruction.CLC, CpuOpcode.CLC), (CpuInstruction.CLD, CpuOpcode.CLD),
            (CpuInstruction.CLI, CpuOpcode.CLI), (CpuInstruction.CLV, CpuOpcode.CLV),
            (CpuInstruction.SEC, CpuOpcode.SEC), (CpuInstruction.SED, CpuOpcode.SED), (CpuInstruction.SEI, CpuOpcode.SEI),
            (CpuInstruction.NOP, CpuOpcode.NOP), (CpuInstruction.STP, CpuOpcode.STP), (CpuInstruction.WAI, CpuOpcode.WAI),
            (CpuInstruction.PHA, CpuOpcode.PHA), (CpuInstruction.PHX, CpuOpcode.PHX), (CpuInstruction.PHY, CpuOpcode.PHY),
            (CpuInstruction.PLA, CpuOpcode.PLA), (CpuInstruction.PLX, CpuOpcode.PLX), (CpuInstruction.PLY, CpuOpcode.PLY),
            (CpuInstruction.PHB, CpuOpcode.PHB), (CpuInstruction.PHD, CpuOpcode.PHD), (CpuInstruction.PHK, CpuOpcode.PHK),
            (CpuInstruction.PHP, CpuOpcode.PHP), (CpuInstruction.PLB, CpuOpcode.PLB),
            (CpuInstruction.PLD, CpuOpcode.PLD), (CpuInstruction.PLP, CpuOpcode.PLP),
            (CpuInstruction.TAX, CpuOpcode.TAX), (CpuInstruction.TAY, CpuOpcode.TAY),
            (CpuInstruction.TSX, CpuOpcode.TSX), (CpuInstruction.TXA, CpuOpcode.TXA),
            (CpuInstruction.TXS, CpuOpcode.TXS), (CpuInstruction.TXY, CpuOpcode.TXY),
            (CpuInstruction.TYA, CpuOpcode.TYA), (CpuInstruction.TYX, CpuOpcode.TYX),
            (CpuInstruction.TCD, CpuOpcode.TCD), (CpuInstruction.TCS, CpuOpcode.TCS),
            (CpuInstruction.TDC, CpuOpcode.TDC), (CpuInstruction.TSC, CpuOpcode.TSC),
            (CpuInstruction.XBA, CpuOpcode.XBA), (CpuInstruction.XCE, CpuOpcode.XCE));
    }

    public static bool TryEncodeOpcode(CpuInstruction op, CpuAddressingMode mode, out CpuOpcode opcode) =>
        toOpcode.TryGetValue((op, mode), out opcode);

    public static bool TryDecodeOpcode(CpuOpcode opcode, out (CpuInstruction, CpuAddressingMode) decode)
    {
        var val = fromOpcode[(byte)opcode];
        decode = val.GetValueOrDefault();
        return val != null;
    }

    private static void RegisterAlu15(
        CpuInstruction instr,
        CpuOpcode im, CpuOpcode d, CpuOpcode dx, CpuOpcode abs, CpuOpcode absX,
        CpuOpcode absY, CpuOpcode dix, CpuOpcode diy, CpuOpcode di, CpuOpcode dil,
        CpuOpcode dily, CpuOpcode stk, CpuOpcode stky, CpuOpcode lng, CpuOpcode lngX)
    {
        Register(instr, CpuAddressingMode.Immediate, im);
        Register(instr, CpuAddressingMode.Direct, d);
        Register(instr, CpuAddressingMode.DirectX, dx);
        Register(instr, CpuAddressingMode.Absolute, abs);
        Register(instr, CpuAddressingMode.AbsoluteX, absX);
        Register(instr, CpuAddressingMode.AbsoluteY, absY);
        Register(instr, CpuAddressingMode.DirectIndirectX, dix);
        Register(instr, CpuAddressingMode.DirectIndirectY, diy);
        Register(instr, CpuAddressingMode.DirectIndirect, di);
        Register(instr, CpuAddressingMode.DirectIndirectLong, dil);
        Register(instr, CpuAddressingMode.DirectIndirectLongY, dily);
        Register(instr, CpuAddressingMode.StackRelative, stk);
        Register(instr, CpuAddressingMode.StackRelativeIndirectY, stky);
        Register(instr, CpuAddressingMode.Long, lng);
        Register(instr, CpuAddressingMode.LongX, lngX);
    }

    private static void RegisterRmw5(CpuInstruction instr, CpuOpcode acc, CpuOpcode d, CpuOpcode abs, CpuOpcode dx, CpuOpcode absX)
    {
        Register(instr, CpuAddressingMode.Accumulator, acc);
        Register(instr, CpuAddressingMode.Direct, d);
        Register(instr, CpuAddressingMode.Absolute, abs);
        Register(instr, CpuAddressingMode.DirectX, dx);
        Register(instr, CpuAddressingMode.AbsoluteX, absX);
    }

    private static void RegisterMode(CpuAddressingMode mode, params (CpuInstruction instr, CpuOpcode opcode)[] variants)
    {
        foreach (var (instr, opcode) in variants)
            Register(instr, mode, opcode);
    }

    private static void Register(CpuInstruction instr, params (CpuAddressingMode mode, CpuOpcode opcode)[] variants)
    {
        foreach (var (mode, opcode) in variants)
            Register(instr, mode, opcode);
    }

    private static void Register(CpuInstruction instruction, CpuAddressingMode mode, CpuOpcode opcode)
    {
        toOpcode[(instruction, mode)] = opcode;
        fromOpcode[(byte)opcode] = (instruction, mode);
    }
}
