namespace SuperRombadil.Cpu;

public static class CpuOpcodeMap
{
    private static readonly Dictionary<(CpuInstruction, CpuAddressingMode), CpuOpcode> toOpcode = [];
    private static readonly (CpuInstruction, CpuAddressingMode)?[] fromOpcode =
        new (CpuInstruction, CpuAddressingMode)?[0x100];

    static CpuOpcodeMap()
    {
        Register(CpuInstruction.ADC,
            (CpuAddressingMode.Immediate, CpuOpcode.ADC_IM),
            (CpuAddressingMode.Direct, CpuOpcode.ADC_D),
            (CpuAddressingMode.DirectX, CpuOpcode.ADC_DX),
            (CpuAddressingMode.Absolute, CpuOpcode.ADC_ABS),
            (CpuAddressingMode.AbsoluteX, CpuOpcode.ADC_ABSX),
            (CpuAddressingMode.AbsoluteY, CpuOpcode.ADC_ABSY),
            (CpuAddressingMode.DirectIndirectX, CpuOpcode.ADC_DIX),
            (CpuAddressingMode.DirectIndirectY, CpuOpcode.ADC_DIY),
            (CpuAddressingMode.DirectIndirect, CpuOpcode.ADC_DI),
            (CpuAddressingMode.DirectIndirectLong, CpuOpcode.ADC_DIL),
            (CpuAddressingMode.DirectIndirectLongY, CpuOpcode.ADC_DILY),
            (CpuAddressingMode.StackRelative, CpuOpcode.ADC_STK),
            (CpuAddressingMode.StackRelativeIndirectY, CpuOpcode.ADC_STKY),
            (CpuAddressingMode.Long, CpuOpcode.ADC_LNG),
            (CpuAddressingMode.LongX, CpuOpcode.ADC_LNGX)
        );

        Register(CpuInstruction.SBC,
            (CpuAddressingMode.Immediate, CpuOpcode.SBC_IM),
            (CpuAddressingMode.Direct, CpuOpcode.SBC_D),
            (CpuAddressingMode.DirectX, CpuOpcode.SBC_DX),
            (CpuAddressingMode.Absolute, CpuOpcode.SBC_ABS),
            (CpuAddressingMode.AbsoluteX, CpuOpcode.SBC_ABSX),
            (CpuAddressingMode.AbsoluteY, CpuOpcode.SBC_ABSY),
            (CpuAddressingMode.DirectIndirectX, CpuOpcode.SBC_DIX),
            (CpuAddressingMode.DirectIndirectY, CpuOpcode.SBC_DIY),
            (CpuAddressingMode.DirectIndirect, CpuOpcode.SBC_DI),
            (CpuAddressingMode.DirectIndirectLong, CpuOpcode.SBC_DIL),
            (CpuAddressingMode.DirectIndirectLongY, CpuOpcode.SBC_DILY),
            (CpuAddressingMode.StackRelative, CpuOpcode.SBC_STK),
            (CpuAddressingMode.StackRelativeIndirectY, CpuOpcode.SBC_STKY),
            (CpuAddressingMode.Long, CpuOpcode.SBC_LNG),
            (CpuAddressingMode.LongX, CpuOpcode.SBC_LNGX)
        );

        Register(CpuInstruction.CMP,
            (CpuAddressingMode.Immediate, CpuOpcode.CMP_IM),
            (CpuAddressingMode.Direct, CpuOpcode.CMP_D),
            (CpuAddressingMode.DirectX, CpuOpcode.CMP_DX),
            (CpuAddressingMode.Absolute, CpuOpcode.CMP_ABS),
            (CpuAddressingMode.AbsoluteX, CpuOpcode.CMP_ABSX),
            (CpuAddressingMode.AbsoluteY, CpuOpcode.CMP_ABSY),
            (CpuAddressingMode.DirectIndirectX, CpuOpcode.CMP_DIX),
            (CpuAddressingMode.DirectIndirectY, CpuOpcode.CMP_DIY),
            (CpuAddressingMode.DirectIndirect, CpuOpcode.CMP_DI),
            (CpuAddressingMode.DirectIndirectLong, CpuOpcode.CMP_DIL),
            (CpuAddressingMode.DirectIndirectLongY, CpuOpcode.CMP_DILY),
            (CpuAddressingMode.StackRelative, CpuOpcode.CMP_STK),
            (CpuAddressingMode.StackRelativeIndirectY, CpuOpcode.CMP_STKY),
            (CpuAddressingMode.Long, CpuOpcode.CMP_LNG),
            (CpuAddressingMode.LongX, CpuOpcode.CMP_LNGX)
        );

        Register(CpuInstruction.CPX,
            (CpuAddressingMode.Immediate, CpuOpcode.CPX_IM),
            (CpuAddressingMode.Direct, CpuOpcode.CPX_D),
            (CpuAddressingMode.Absolute, CpuOpcode.CPX_ABS)
        );

        Register(CpuInstruction.CPY,
            (CpuAddressingMode.Immediate, CpuOpcode.CPY_IM),
            (CpuAddressingMode.Direct, CpuOpcode.CPY_D),
            (CpuAddressingMode.Absolute, CpuOpcode.CPY_ABS)
        );

        Register(CpuInstruction.DEC,
            (CpuAddressingMode.Accumulator, CpuOpcode.DEC_ACC),
            (CpuAddressingMode.Direct, CpuOpcode.DEC_D),
            (CpuAddressingMode.Absolute, CpuOpcode.DEC_ABS),
            (CpuAddressingMode.DirectX, CpuOpcode.DEC_DX),
            (CpuAddressingMode.AbsoluteX, CpuOpcode.DEC_ABSX)
        );

        Register(CpuInstruction.INC,
            (CpuAddressingMode.Accumulator, CpuOpcode.INC_ACC),
            (CpuAddressingMode.Direct, CpuOpcode.INC_D),
            (CpuAddressingMode.Absolute, CpuOpcode.INC_ABS),
            (CpuAddressingMode.DirectX, CpuOpcode.INC_DX),
            (CpuAddressingMode.AbsoluteX, CpuOpcode.INC_ABSX)
        );

        Register(CpuInstruction.DEX, (CpuAddressingMode.Implied, CpuOpcode.DEX));
        Register(CpuInstruction.DEY, (CpuAddressingMode.Implied, CpuOpcode.DEY));
        Register(CpuInstruction.INX, (CpuAddressingMode.Implied, CpuOpcode.INX));
        Register(CpuInstruction.INY, (CpuAddressingMode.Implied, CpuOpcode.INY));

        Register(CpuInstruction.AND,
            (CpuAddressingMode.DirectIndirectX, CpuOpcode.AND_DIX),
            (CpuAddressingMode.StackRelative, CpuOpcode.AND_STK),
            (CpuAddressingMode.Direct, CpuOpcode.AND_D),
            (CpuAddressingMode.DirectIndirectLong, CpuOpcode.AND_DIL),
            (CpuAddressingMode.Immediate, CpuOpcode.AND_IM),
            (CpuAddressingMode.Absolute, CpuOpcode.AND_ABS),
            (CpuAddressingMode.Long, CpuOpcode.AND_LNG),
            (CpuAddressingMode.DirectIndirectY, CpuOpcode.AND_DIY),
            (CpuAddressingMode.DirectIndirect, CpuOpcode.AND_DI),
            (CpuAddressingMode.StackRelativeIndirectY, CpuOpcode.AND_STKY),
            (CpuAddressingMode.DirectX, CpuOpcode.AND_DX),
            (CpuAddressingMode.DirectIndirectLongY, CpuOpcode.AND_DILY),
            (CpuAddressingMode.AbsoluteY, CpuOpcode.AND_ABSY),
            (CpuAddressingMode.AbsoluteX, CpuOpcode.AND_ABSX),
            (CpuAddressingMode.LongX, CpuOpcode.AND_LNGX)
        );

        Register(CpuInstruction.EOR,
            (CpuAddressingMode.DirectIndirectX, CpuOpcode.EOR_DIX),
            (CpuAddressingMode.StackRelative, CpuOpcode.EOR_STK),
            (CpuAddressingMode.Direct, CpuOpcode.EOR_D),
            (CpuAddressingMode.DirectIndirectLong, CpuOpcode.EOR_DIL),
            (CpuAddressingMode.Immediate, CpuOpcode.EOR_IM),
            (CpuAddressingMode.Absolute, CpuOpcode.EOR_ABS),
            (CpuAddressingMode.Long, CpuOpcode.EOR_LNG),
            (CpuAddressingMode.DirectIndirectY, CpuOpcode.EOR_DIY),
            (CpuAddressingMode.DirectIndirect, CpuOpcode.EOR_DI),
            (CpuAddressingMode.StackRelativeIndirectY, CpuOpcode.EOR_STKY),
            (CpuAddressingMode.DirectX, CpuOpcode.EOR_DX),
            (CpuAddressingMode.DirectIndirectLongY, CpuOpcode.EOR_DILY),
            (CpuAddressingMode.AbsoluteY, CpuOpcode.EOR_ABSY),
            (CpuAddressingMode.AbsoluteX, CpuOpcode.EOR_ABSX),
            (CpuAddressingMode.LongX, CpuOpcode.EOR_LNGX)
        );

        Register(CpuInstruction.ORA,
            (CpuAddressingMode.DirectIndirectX, CpuOpcode.ORA_DIX),
            (CpuAddressingMode.StackRelative, CpuOpcode.ORA_STK),
            (CpuAddressingMode.Direct, CpuOpcode.ORA_D),
            (CpuAddressingMode.DirectIndirectLong, CpuOpcode.ORA_DIL),
            (CpuAddressingMode.Immediate, CpuOpcode.ORA_IM),
            (CpuAddressingMode.Absolute, CpuOpcode.ORA_ABS),
            (CpuAddressingMode.Long, CpuOpcode.ORA_LNG),
            (CpuAddressingMode.DirectIndirectY, CpuOpcode.ORA_DIY),
            (CpuAddressingMode.DirectIndirect, CpuOpcode.ORA_DI),
            (CpuAddressingMode.StackRelativeIndirectY, CpuOpcode.ORA_STKY),
            (CpuAddressingMode.DirectX, CpuOpcode.ORA_DX),
            (CpuAddressingMode.DirectIndirectLongY, CpuOpcode.ORA_DILY),
            (CpuAddressingMode.AbsoluteY, CpuOpcode.ORA_ABSY),
            (CpuAddressingMode.AbsoluteX, CpuOpcode.ORA_ABSX),
            (CpuAddressingMode.LongX, CpuOpcode.ORA_LNGX)
        );

        Register(CpuInstruction.BIT,
            (CpuAddressingMode.Direct, CpuOpcode.BIT_D),
            (CpuAddressingMode.Absolute, CpuOpcode.BIT_ABS),
            (CpuAddressingMode.DirectX, CpuOpcode.BIT_DX),
            (CpuAddressingMode.AbsoluteX, CpuOpcode.BIT_ABSX),
            (CpuAddressingMode.Immediate, CpuOpcode.BIT_IM)
        );

        Register(CpuInstruction.TRB,
            (CpuAddressingMode.Direct, CpuOpcode.TRB_D),
            (CpuAddressingMode.Absolute, CpuOpcode.TRB_ABS)
        );

        Register(CpuInstruction.TSB,
            (CpuAddressingMode.Direct, CpuOpcode.TSB_D),
            (CpuAddressingMode.Absolute, CpuOpcode.TSB_ABS)
        );

        Register(CpuInstruction.ASL,
            (CpuAddressingMode.Direct, CpuOpcode.ASL_D),
            (CpuAddressingMode.Accumulator, CpuOpcode.ASL_ACC),
            (CpuAddressingMode.Absolute, CpuOpcode.ASL_ABS),
            (CpuAddressingMode.DirectX, CpuOpcode.ASL_DX),
            (CpuAddressingMode.AbsoluteX, CpuOpcode.ASL_ABSX)
        );

        Register(CpuInstruction.LSR,
            (CpuAddressingMode.Direct, CpuOpcode.LSR_D),
            (CpuAddressingMode.Accumulator, CpuOpcode.LSR_ACC),
            (CpuAddressingMode.Absolute, CpuOpcode.LSR_ABS),
            (CpuAddressingMode.DirectX, CpuOpcode.LSR_DX),
            (CpuAddressingMode.AbsoluteX, CpuOpcode.LSR_ABSX)
        );

        Register(CpuInstruction.ROL,
            (CpuAddressingMode.Direct, CpuOpcode.ROL_D),
            (CpuAddressingMode.Accumulator, CpuOpcode.ROL_ACC),
            (CpuAddressingMode.Absolute, CpuOpcode.ROL_ABS),
            (CpuAddressingMode.DirectX, CpuOpcode.ROL_DX),
            (CpuAddressingMode.AbsoluteX, CpuOpcode.ROL_ABSX)
        );

        Register(CpuInstruction.ROR,
            (CpuAddressingMode.Direct, CpuOpcode.ROR_D),
            (CpuAddressingMode.Accumulator, CpuOpcode.ROR_ACC),
            (CpuAddressingMode.Absolute, CpuOpcode.ROR_ABS),
            (CpuAddressingMode.DirectX, CpuOpcode.ROR_DX),
            (CpuAddressingMode.AbsoluteX, CpuOpcode.ROR_ABSX)
        );

        Register(CpuInstruction.BCC, CpuAddressingMode.Relative8, CpuOpcode.BCC);
        Register(CpuInstruction.BCS, CpuAddressingMode.Relative8, CpuOpcode.BCS);
        Register(CpuInstruction.BEQ, CpuAddressingMode.Relative8, CpuOpcode.BEQ);
        Register(CpuInstruction.BMI, CpuAddressingMode.Relative8, CpuOpcode.BMI);
        Register(CpuInstruction.BNE, CpuAddressingMode.Relative8, CpuOpcode.BNE);
        Register(CpuInstruction.BPL, CpuAddressingMode.Relative8, CpuOpcode.BPL);
        Register(CpuInstruction.BRA, CpuAddressingMode.Relative8, CpuOpcode.BRA);
        Register(CpuInstruction.BVC, CpuAddressingMode.Relative8, CpuOpcode.BVC);
        Register(CpuInstruction.BVS, CpuAddressingMode.Relative8, CpuOpcode.BVS);

        Register(CpuInstruction.BRL, CpuAddressingMode.Relative16, CpuOpcode.BRL);

        Register(CpuInstruction.JMP, CpuAddressingMode.Absolute, CpuOpcode.JMP_ABS);
        Register(CpuInstruction.JMP, CpuAddressingMode.Long, CpuOpcode.JMP_LNG);
        Register(CpuInstruction.JMP, CpuAddressingMode.AbsoluteIndirect, CpuOpcode.JMP_AI);
        Register(CpuInstruction.JMP, CpuAddressingMode.AbsoluteIndirectX, CpuOpcode.JMP_AIX);
        Register(CpuInstruction.JMP, CpuAddressingMode.AbsoluteIndirectLong, CpuOpcode.JMP_AIL);

        Register(CpuInstruction.JSL, CpuAddressingMode.Long, CpuOpcode.JSL);

        Register(CpuInstruction.JSR, CpuAddressingMode.Absolute, CpuOpcode.JSR);
        Register(CpuInstruction.JSR, CpuAddressingMode.AbsoluteIndirectX, CpuOpcode.JSR_AIX);

        Register(CpuInstruction.RTS, CpuAddressingMode.Implied, CpuOpcode.RTS);
        Register(CpuInstruction.RTL, CpuAddressingMode.Implied, CpuOpcode.RTL);

        Register(CpuInstruction.BRK, CpuAddressingMode.Implied, CpuOpcode.BRK);
        Register(CpuInstruction.COP, CpuAddressingMode.Immediate, CpuOpcode.COP);

        Register(CpuInstruction.RTI, CpuAddressingMode.Implied, CpuOpcode.RTI);

        Register(CpuInstruction.CLC, CpuAddressingMode.Implied, CpuOpcode.CLC);
        Register(CpuInstruction.CLD, CpuAddressingMode.Implied, CpuOpcode.CLD);
        Register(CpuInstruction.CLI, CpuAddressingMode.Implied, CpuOpcode.CLI);
        Register(CpuInstruction.CLV, CpuAddressingMode.Implied, CpuOpcode.CLV);

        Register(CpuInstruction.SEC, CpuAddressingMode.Implied, CpuOpcode.SEC);
        Register(CpuInstruction.SED, CpuAddressingMode.Implied, CpuOpcode.SED);
        Register(CpuInstruction.SEI, CpuAddressingMode.Implied, CpuOpcode.SEI);

        Register(CpuInstruction.REP, CpuAddressingMode.Immediate, CpuOpcode.REP);
        Register(CpuInstruction.SEP, CpuAddressingMode.Immediate, CpuOpcode.SEP);

        Register(CpuInstruction.LDA,
            (CpuAddressingMode.DirectIndirectX, CpuOpcode.LDA_DIX),
            (CpuAddressingMode.StackRelative, CpuOpcode.LDA_STK),
            (CpuAddressingMode.Direct, CpuOpcode.LDA_D),
            (CpuAddressingMode.DirectIndirectLong, CpuOpcode.LDA_DIL),
            (CpuAddressingMode.Immediate, CpuOpcode.LDA_IM),
            (CpuAddressingMode.Absolute, CpuOpcode.LDA_ABS),
            (CpuAddressingMode.Long, CpuOpcode.LDA_LNG),
            (CpuAddressingMode.DirectIndirectY, CpuOpcode.LDA_DIY),
            (CpuAddressingMode.DirectIndirect, CpuOpcode.LDA_DI),
            (CpuAddressingMode.StackRelativeIndirectY, CpuOpcode.LDA_STKY),
            (CpuAddressingMode.DirectX, CpuOpcode.LDA_DX),
            (CpuAddressingMode.DirectIndirectLongY, CpuOpcode.LDA_DILY),
            (CpuAddressingMode.AbsoluteY, CpuOpcode.LDA_ABSY),
            (CpuAddressingMode.AbsoluteX, CpuOpcode.LDA_ABSX),
            (CpuAddressingMode.LongX, CpuOpcode.LDA_LNGX)
        );

        Register(CpuInstruction.LDX,
            (CpuAddressingMode.Immediate, CpuOpcode.LDX_IM),
            (CpuAddressingMode.Direct, CpuOpcode.LDX_D),
            (CpuAddressingMode.Absolute, CpuOpcode.LDX_ABS),
            (CpuAddressingMode.DirectY, CpuOpcode.LDX_DY),
            (CpuAddressingMode.AbsoluteY, CpuOpcode.LDX_ABSY)
        );

        Register(CpuInstruction.LDY,
            (CpuAddressingMode.Immediate, CpuOpcode.LDY_IM),
            (CpuAddressingMode.Direct, CpuOpcode.LDY_D),
            (CpuAddressingMode.Absolute, CpuOpcode.LDY_ABS),
            (CpuAddressingMode.DirectX, CpuOpcode.LDY_DX),
            (CpuAddressingMode.AbsoluteX, CpuOpcode.LDY_ABSX)
        );

        Register(CpuInstruction.STA,
            (CpuAddressingMode.DirectIndirectX, CpuOpcode.STA_DIX),
            (CpuAddressingMode.StackRelative, CpuOpcode.STA_STK),
            (CpuAddressingMode.Direct, CpuOpcode.STA_D),
            (CpuAddressingMode.DirectIndirectLong, CpuOpcode.STA_DIL),
            (CpuAddressingMode.Absolute, CpuOpcode.STA_ABS),
            (CpuAddressingMode.Long, CpuOpcode.STA_LNG),
            (CpuAddressingMode.DirectIndirectY, CpuOpcode.STA_DIY),
            (CpuAddressingMode.DirectIndirect, CpuOpcode.STA_DI),
            (CpuAddressingMode.StackRelativeIndirectY, CpuOpcode.STA_STKY),
            (CpuAddressingMode.DirectX, CpuOpcode.STA_DX),
            (CpuAddressingMode.DirectIndirectLongY, CpuOpcode.STA_DILY),
            (CpuAddressingMode.AbsoluteY, CpuOpcode.STA_ABSY),
            (CpuAddressingMode.AbsoluteX, CpuOpcode.STA_ABSX),
            (CpuAddressingMode.LongX, CpuOpcode.STA_LNGX)
        );

        Register(CpuInstruction.STX,
            (CpuAddressingMode.Direct, CpuOpcode.STX_D),
            (CpuAddressingMode.Absolute, CpuOpcode.STX_ABS),
            (CpuAddressingMode.DirectY, CpuOpcode.STX_DY)
        );

        Register(CpuInstruction.STY,
            (CpuAddressingMode.Direct, CpuOpcode.STY_D),
            (CpuAddressingMode.Absolute, CpuOpcode.STY_ABS),
            (CpuAddressingMode.DirectX, CpuOpcode.STY_DX)
        );

        Register(CpuInstruction.STZ,
            (CpuAddressingMode.Direct, CpuOpcode.STZ_D),
            (CpuAddressingMode.DirectX, CpuOpcode.STZ_DX),
            (CpuAddressingMode.Absolute, CpuOpcode.STZ_ABS),
            (CpuAddressingMode.AbsoluteX, CpuOpcode.STZ_ABSX)
        );

        Register(CpuInstruction.MVN, CpuAddressingMode.SourceDestination, CpuOpcode.MVN_SRCDST);
        Register(CpuInstruction.MVP, CpuAddressingMode.SourceDestination, CpuOpcode.MVP_SRCDST);

        Register(CpuInstruction.NOP, CpuAddressingMode.Implied, CpuOpcode.NOP);
        Register(CpuInstruction.WDM, CpuAddressingMode.Immediate, CpuOpcode.WDM_IM);

        Register(CpuInstruction.PEA, CpuAddressingMode.Immediate, CpuOpcode.PEA_IM);
        Register(CpuInstruction.PEI, CpuAddressingMode.Direct, CpuOpcode.PEI_D);
        Register(CpuInstruction.PER, CpuAddressingMode.Immediate, CpuOpcode.PER_IM);

        Register(CpuInstruction.PHA, CpuAddressingMode.Implied, CpuOpcode.PHA);
        Register(CpuInstruction.PHX, CpuAddressingMode.Implied, CpuOpcode.PHX);
        Register(CpuInstruction.PHY, CpuAddressingMode.Implied, CpuOpcode.PHY);
        Register(CpuInstruction.PLA, CpuAddressingMode.Implied, CpuOpcode.PLA);
        Register(CpuInstruction.PLX, CpuAddressingMode.Implied, CpuOpcode.PLX);
        Register(CpuInstruction.PLY, CpuAddressingMode.Implied, CpuOpcode.PLY);

        Register(CpuInstruction.PHB, CpuAddressingMode.Implied, CpuOpcode.PHB);
        Register(CpuInstruction.PHD, CpuAddressingMode.Implied, CpuOpcode.PHD);
        Register(CpuInstruction.PHK, CpuAddressingMode.Implied, CpuOpcode.PHK);
        Register(CpuInstruction.PHP, CpuAddressingMode.Implied, CpuOpcode.PHP);
        Register(CpuInstruction.PLB, CpuAddressingMode.Implied, CpuOpcode.PLB);
        Register(CpuInstruction.PLD, CpuAddressingMode.Implied, CpuOpcode.PLD);
        Register(CpuInstruction.PLP, CpuAddressingMode.Implied, CpuOpcode.PLP);

        Register(CpuInstruction.STP, CpuAddressingMode.Implied, CpuOpcode.STP);
        Register(CpuInstruction.WAI, CpuAddressingMode.Implied, CpuOpcode.WAI);

        Register(CpuInstruction.TAX, CpuAddressingMode.Implied, CpuOpcode.TAX);
        Register(CpuInstruction.TAY, CpuAddressingMode.Implied, CpuOpcode.TAY);
        Register(CpuInstruction.TSX, CpuAddressingMode.Implied, CpuOpcode.TSX);
        Register(CpuInstruction.TXA, CpuAddressingMode.Implied, CpuOpcode.TXA);
        Register(CpuInstruction.TXS, CpuAddressingMode.Implied, CpuOpcode.TXS);
        Register(CpuInstruction.TXY, CpuAddressingMode.Implied, CpuOpcode.TXY);
        Register(CpuInstruction.TYA, CpuAddressingMode.Implied, CpuOpcode.TYA);
        Register(CpuInstruction.TYX, CpuAddressingMode.Implied, CpuOpcode.TYX);

        Register(CpuInstruction.TCD, CpuAddressingMode.Implied, CpuOpcode.TCD);
        Register(CpuInstruction.TCS, CpuAddressingMode.Implied, CpuOpcode.TCS);
        Register(CpuInstruction.TDC, CpuAddressingMode.Implied, CpuOpcode.TDC);
        Register(CpuInstruction.TSC, CpuAddressingMode.Implied, CpuOpcode.TSC);

        Register(CpuInstruction.XBA, CpuAddressingMode.Implied, CpuOpcode.XBA);

        Register(CpuInstruction.XCE, CpuAddressingMode.Implied, CpuOpcode.XCE);
    }

    public static bool TryEncodeOpcode(CpuInstruction op, CpuAddressingMode mode, out CpuOpcode opcode) =>
        toOpcode.TryGetValue((op, mode), out opcode);

    public static bool TryDecodeOpcode(CpuOpcode opcode, out (CpuInstruction, CpuAddressingMode) decode)
    {
        var val = fromOpcode[(byte)opcode];
        decode = val.GetValueOrDefault();
        return val != null;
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
