namespace SuperRombadil;

public static class SnesUpd77C25Ops
{
    private const ushort SrRqm = 0x8000;

    public static void ExecAlu(
        SnesUpd77C25Memory mem,
        SnesUpd77C25Registers regs,
        ref SnesUpd77C25Flags flagA,
        ref SnesUpd77C25Flags flagB,
        int mulProduct,
        uint op)
    {
        bool ret = ((op >> 22) & 1) != 0;
        int pSel = (int)((op >> 20) & 3);
        int alu = (int)((op >> 16) & 0xF);
        int asl = (int)((op >> 15) & 1);
        int dpl = (int)((op >> 13) & 3);
        int dph = (int)((op >> 9) & 0xF);
        int rpdcr = (int)((op >> 8) & 1);
        int src = (int)((op >> 4) & 0xF);
        int dst = (int)(op & 0xF);

        ushort idb = ReadSrc(mem, regs, flagA, src);
        ushort p = SelectP(mem, pSel, idb, mulProduct);

        if (alu != 0)
            ApplyAlu(regs, ref flagA, ref flagB, alu, asl, p);

        WriteDst(mem, regs, dst, idb);
        AdjustPointers(mem, dst, dpl, dph, rpdcr);

        if (ret)
        {
            mem.Sp = (byte)((mem.Sp - 1) & 3);
            mem.Pc = mem.Stack[mem.Sp];
        }
    }

    public static void ExecJump(
        SnesUpd77C25Memory mem,
        SnesUpd77C25Registers regs,
        ref SnesUpd77C25Flags flagA,
        ref SnesUpd77C25Flags flagB,
        uint op)
    {
        int brch = (int)((op >> 13) & 0x1FF);
        ushort na = (ushort)((op >> 2) & 0x7FF);

        if (brch == 0x140)
        {
            mem.Stack[mem.Sp] = mem.Pc;
            mem.Sp = (byte)((mem.Sp + 1) & 3);
            mem.Pc = na;
            return;
        }

        if (ShouldJump(mem, regs, flagA, flagB, brch))
            mem.Pc = na;
    }

    public static void WriteDst(SnesUpd77C25Memory mem, SnesUpd77C25Registers regs, int dst, ushort value)
    {
        switch (dst)
        {
            case 0x01: regs.AccA = value; break;
            case 0x02: regs.AccB = value; break;
            case 0x03: regs.Tr = value; break;
            case 0x04: mem.Dp = (byte)value; break;
            case 0x05: mem.Rp = (ushort)(value & 0x3FF); break;
            case 0x06:
                regs.Dr = value;
                regs.Sr |= SrRqm;
                break;
            case 0x07: regs.Sr = (ushort)((regs.Sr & 0x9000) | (value & 0x6F83)); break;
            case 0x0A: regs.K = value; break;
            case 0x0B:
                regs.K = value;
                regs.L = mem.DataRom[mem.Rp];
                break;
            case 0x0C:
                regs.L = value;
                regs.K = mem.DataRam[mem.Dp | 0x40];
                break;
            case 0x0D: regs.L = value; break;
            case 0x0E: regs.Trb = value; break;
            case 0x0F: mem.DataRam[mem.Dp] = value; break;
        }
    }

    private static ushort ReadSrc(SnesUpd77C25Memory mem, SnesUpd77C25Registers regs, SnesUpd77C25Flags flagA, int src)
    {
        switch (src)
        {
            case 0x00: return regs.Trb;
            case 0x01: return regs.AccA;
            case 0x02: return regs.AccB;
            case 0x03: return regs.Tr;
            case 0x04: return mem.Dp;
            case 0x05: return mem.Rp;
            case 0x06: return mem.DataRom[mem.Rp];
            case 0x07: return (ushort)(0x8000 - (flagA.S1 ? 1 : 0));
            case 0x08:
                regs.Sr |= SrRqm;
                return regs.Dr;
            case 0x09: return regs.Dr;
            case 0x0A: return regs.Sr;
            case 0x0D: return regs.K;
            case 0x0E: return regs.L;
            case 0x0F: return mem.DataRam[mem.Dp];
            default: return 0;
        }
    }

    private static ushort SelectP(SnesUpd77C25Memory mem, int pSel, ushort idb, int mulProduct) => pSel switch
    {
        0 => mem.DataRam[mem.Dp],
        1 => idb,
        2 => (ushort)(mulProduct >> 15),
        _ => (ushort)(mulProduct << 1),
    };

    private static void ApplyAlu(
        SnesUpd77C25Registers regs,
        ref SnesUpd77C25Flags flagA,
        ref SnesUpd77C25Flags flagB,
        int alu,
        int asl,
        ushort p)
    {
        if (asl == 0)
            regs.AccA = ComputeAlu(regs.AccA, p, flagB.C ? 1 : 0, alu, ref flagA);
        else
            regs.AccB = ComputeAlu(regs.AccB, p, flagA.C ? 1 : 0, alu, ref flagB);
    }

    private static ushort ComputeAlu(ushort q, ushort p, int otherC, int alu, ref SnesUpd77C25Flags f)
    {
        switch (alu)
        {
            case 0x01: return LogicOp((ushort)(q | p), false, ref f);
            case 0x02: return LogicOp((ushort)(q & p), false, ref f);
            case 0x03: return LogicOp((ushort)(q ^ p), false, ref f);
            case 0x04: return SubOp(q, p, 0, ref f);
            case 0x05: return AddOp(q, p, 0, ref f);
            case 0x06: return SubOp(q, p, otherC, ref f);
            case 0x07: return AddOp(q, p, otherC, ref f);
            case 0x08: return SubOp(q, 1, 0, ref f);
            case 0x09: return AddOp(q, 1, 0, ref f);
            case 0x0A: return LogicOp((ushort)~q, false, ref f);
            case 0x0B: return LogicOp((ushort)((q >> 1) | (q & 0x8000)), (q & 1) != 0, ref f);
            case 0x0C: return LogicOp((ushort)((q << 1) | otherC), (q & 0x8000) != 0, ref f);
            case 0x0D: return LogicOp((ushort)((q << 2) | 3), false, ref f);
            case 0x0E: return LogicOp((ushort)((q << 4) | 0xF), false, ref f);
            case 0x0F: return LogicOp((ushort)((q >> 8) | (q << 8)), false, ref f);
            default: return q;
        }
    }

    private static ushort LogicOp(ushort r, bool carry, ref SnesUpd77C25Flags f)
    {
        f.SetLogicResult(r, carry);
        return r;
    }

    private static ushort AddOp(ushort q, ushort p, int c, ref SnesUpd77C25Flags f)
    {
        int ures = q + p + c;
        int sres = (short)q + (short)p + c;
        ushort r = (ushort)ures;
        f.SetArithResult(r, ures > 0xFFFF, sres < -32768 || sres > 32767);
        return r;
    }

    private static ushort SubOp(ushort q, ushort p, int c, ref SnesUpd77C25Flags f)
    {
        int ures = q - p - c;
        int sres = (short)q - (short)p - c;
        ushort r = (ushort)ures;
        f.SetArithResult(r, ures < 0, sres < -32768 || sres > 32767);
        return r;
    }

    private static void AdjustPointers(SnesUpd77C25Memory mem, int dst, int dpl, int dph, int rpdcr)
    {
        if (dst != 0x04)
        {
            byte lo = dpl switch
            {
                1 => (byte)((mem.Dp + 1) & 0x0F),
                2 => (byte)((mem.Dp - 1) & 0x0F),
                3 => 0,
                _ => (byte)(mem.Dp & 0x0F),
            };
            mem.Dp = (byte)(((mem.Dp & 0xF0) ^ (dph << 4)) | lo);
        }

        if (dst != 0x05 && rpdcr != 0)
            mem.Rp = (ushort)((mem.Rp - 1) & 0x3FF);
    }

    private static bool ShouldJump(
        SnesUpd77C25Memory mem,
        SnesUpd77C25Registers regs,
        SnesUpd77C25Flags flagA,
        SnesUpd77C25Flags flagB,
        int brch) => brch switch
    {
        0x100 => true,
        0x080 => !flagA.C,
        0x082 => flagA.C,
        0x084 => !flagB.C,
        0x086 => flagB.C,
        0x088 => !flagA.Z,
        0x08A => flagA.Z,
        0x08C => !flagB.Z,
        0x08E => flagB.Z,
        0x090 => !flagA.Ov0,
        0x092 => flagA.Ov0,
        0x094 => !flagB.Ov0,
        0x096 => flagB.Ov0,
        0x098 => !flagA.Ov1,
        0x09A => flagA.Ov1,
        0x09C => !flagB.Ov1,
        0x09E => flagB.Ov1,
        0x0A0 => !flagA.S0,
        0x0A2 => flagA.S0,
        0x0A4 => !flagB.S0,
        0x0A6 => flagB.S0,
        0x0A8 => !flagA.S1,
        0x0AA => flagA.S1,
        0x0AC => !flagB.S1,
        0x0AE => flagB.S1,
        0x0B0 => (mem.Dp & 0x0F) == 0,
        0x0B1 => (mem.Dp & 0x0F) != 0,
        0x0B2 => (mem.Dp & 0x0F) == 0x0F,
        0x0B3 => (mem.Dp & 0x0F) != 0x0F,
        0x0B4 or 0x0B8 => true,
        0x0B6 or 0x0BA => false,
        0x0BC => (regs.Sr & SrRqm) == 0,
        0x0BE => (regs.Sr & SrRqm) != 0,
        _ => false,
    };
}
