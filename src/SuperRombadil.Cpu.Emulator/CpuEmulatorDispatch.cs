namespace SuperRombadil;

internal static class CpuEmulatorDispatch
{
    internal static void Execute(CpuInstruction instruction, CpuEmulatorExecutor exec)
    {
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
            case CpuInstruction.RTI: exec.Rti(); break;
            case CpuInstruction.CLC: exec.Clc(); break;
            case CpuInstruction.CLD: exec.Cld(); break;
            case CpuInstruction.CLI: exec.Cli(); break;
            case CpuInstruction.CLV: exec.Clv(); break;
            case CpuInstruction.SEC: exec.Sec(); break;
            case CpuInstruction.SED: exec.Sed(); break;
            case CpuInstruction.SEI: exec.Sei(); break;
            case CpuInstruction.REP: exec.Rep(); break;
            case CpuInstruction.SEP: exec.Sep(); break;
            case CpuInstruction.LDA: exec.Lda(); break;
            case CpuInstruction.LDX: exec.Ldx(); break;
            case CpuInstruction.LDY: exec.Ldy(); break;
            case CpuInstruction.STA: exec.Sta(); break;
            case CpuInstruction.STX: exec.Stx(); break;
            case CpuInstruction.STY: exec.Sty(); break;
            case CpuInstruction.STZ: exec.Stz(); break;
            case CpuInstruction.MVN: exec.Mvn(); break;
            case CpuInstruction.MVP: exec.Mvp(); break;
            case CpuInstruction.NOP: exec.Nop(); break;
            case CpuInstruction.WDM: exec.Wdm(); break;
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
}
