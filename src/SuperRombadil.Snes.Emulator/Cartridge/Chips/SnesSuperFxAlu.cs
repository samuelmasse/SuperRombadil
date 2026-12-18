namespace SuperRombadil;

public static class SnesSuperFxAlu
{
    public static void ExecAddAdc(SnesSuperFxState s, int n)
    {
        int alt = s.Alt;
        ushort a = s.R[s.Draw.Sreg];
        ushort b = (alt & 2) != 0 ? (ushort)n : s.R[n];
        int carry = (alt & 1) != 0 && s.GetFlag(SnesSuperFxState.SfrCarry) ? 1 : 0;
        int sum = a + b + carry;
        ushort res = (ushort)sum;
        s.SetFlag(SnesSuperFxState.SfrCarry, sum > 0xFFFF);
        s.SetFlag(SnesSuperFxState.SfrOverflow, ((a ^ res) & (b ^ res) & 0x8000) != 0);
        WriteResultZS(s, s.Draw.Dreg, res);
    }

    public static void ExecSubSbcCmp(SnesSuperFxState s, int n)
    {
        int alt = s.Alt;
        ushort a = s.R[s.Draw.Sreg];
        ushort b = alt == 2 ? (ushort)n : s.R[n];
        int borrow = alt == 1 && !s.GetFlag(SnesSuperFxState.SfrCarry) ? 1 : 0;
        int diff = a - b - borrow;
        ushort res = (ushort)diff;
        s.SetFlag(SnesSuperFxState.SfrCarry, diff >= 0);
        s.SetFlag(SnesSuperFxState.SfrOverflow, ((a ^ b) & (a ^ res) & 0x8000) != 0);
        s.SetFlag(SnesSuperFxState.SfrZero, res == 0);
        s.SetFlag(SnesSuperFxState.SfrSign, (res & 0x8000) != 0);

        if (alt != 3)
            s.WriteReg(s.Draw.Dreg, res);

        s.ResetPrefixes();
    }

    public static void ExecMergeAndBic(SnesSuperFxState s, int n)
    {
        if (n == 0)
        {
            ushort merged = (ushort)((s.R[7] & 0xFF00) | (s.R[8] >> 8));
            s.WriteReg(s.Draw.Dreg, merged);
            s.SetFlag(SnesSuperFxState.SfrSign, (merged & 0x8080) != 0);
            s.SetFlag(SnesSuperFxState.SfrOverflow, (merged & 0xC0C0) != 0);
            s.SetFlag(SnesSuperFxState.SfrCarry, (merged & 0xE0E0) != 0);
            s.SetFlag(SnesSuperFxState.SfrZero, (merged & 0xF0F0) != 0);
            s.ResetPrefixes();
            return;
        }

        int alt = s.Alt;
        ushort a = s.R[s.Draw.Sreg];
        ushort b = (alt & 2) != 0 ? (ushort)n : s.R[n];
        ushort res = (alt & 1) != 0 ? (ushort)(a & ~b) : (ushort)(a & b);
        WriteResultZS(s, s.Draw.Dreg, res);
    }

    public static void ExecMult(SnesSuperFxState s, int n)
    {
        int alt = s.Alt;
        int a = (alt & 1) != 0 ? (s.R[s.Draw.Sreg] & 0xFF) : (sbyte)s.R[s.Draw.Sreg];
        int b = (alt & 2) != 0 ? n : ((alt & 1) != 0 ? (s.R[n] & 0xFF) : (sbyte)s.R[n]);
        s.CycleBudget -= (s.Bus.Cfgr & 0x20) != 0 ? 1 : 2;
        WriteResultZS(s, s.Draw.Dreg, (ushort)(a * b));
    }

    public static void ExecGroup9(SnesSuperFxState s, int lo)
    {
        switch (lo)
        {
            case 0x0:
                s.WriteRamWord(s.Cache.RamAddr, s.R[s.Draw.Sreg]);
                s.ResetPrefixes();
                break;
            case 0x1 or 0x2 or 0x3 or 0x4:
                s.WriteReg(11, (ushort)(s.R[15] + lo));
                s.ResetPrefixes();
                break;
            case 0x5:
                WriteResultZS(s, s.Draw.Dreg, (ushort)(sbyte)s.R[s.Draw.Sreg]);
                break;
            case 0x6:
                ushort v6 = s.R[s.Draw.Sreg];
                ushort r6 = (s.Alt & 1) != 0 && v6 == 0xFFFF ? (ushort)0 : (ushort)((short)v6 >> 1);
                s.SetFlag(SnesSuperFxState.SfrCarry, (v6 & 1) != 0);
                WriteResultZS(s, s.Draw.Dreg, r6);
                break;
            case 0x7:
                ushort v7 = s.R[s.Draw.Sreg];
                ushort r7 = (ushort)((v7 >> 1) | (s.GetFlag(SnesSuperFxState.SfrCarry) ? 0x8000 : 0));
                s.SetFlag(SnesSuperFxState.SfrCarry, (v7 & 1) != 0);
                WriteResultZS(s, s.Draw.Dreg, r7);
                break;
            case 0xE:
                ushort lob = (ushort)(s.R[s.Draw.Sreg] & 0xFF);
                s.WriteReg(s.Draw.Dreg, lob);
                s.SetFlag(SnesSuperFxState.SfrZero, lob == 0);
                s.SetFlag(SnesSuperFxState.SfrSign, (lob & 0x80) != 0);
                s.ResetPrefixes();
                break;
            case 0xF:
                ExecFmultLmult(s);
                break;
            default:
                ExecJumpReg(s, lo);
                break;
        }
    }

    public static void ExecHibOrXor(SnesSuperFxState s, int n)
    {
        if (n == 0)
        {
            ushort hib = (ushort)(s.R[s.Draw.Sreg] >> 8);
            s.WriteReg(s.Draw.Dreg, hib);
            s.SetFlag(SnesSuperFxState.SfrZero, hib == 0);
            s.SetFlag(SnesSuperFxState.SfrSign, (hib & 0x80) != 0);
            s.ResetPrefixes();
            return;
        }

        int alt = s.Alt;
        ushort a = s.R[s.Draw.Sreg];
        ushort b = (alt & 2) != 0 ? (ushort)n : s.R[n];
        ushort res = (alt & 1) != 0 ? (ushort)(a ^ b) : (ushort)(a | b);
        WriteResultZS(s, s.Draw.Dreg, res);
    }

    public static void WriteResultZS(SnesSuperFxState s, int dst, ushort value)
    {
        s.WriteReg(dst, value);
        s.SetFlag(SnesSuperFxState.SfrZero, value == 0);
        s.SetFlag(SnesSuperFxState.SfrSign, (value & 0x8000) != 0);
        s.ResetPrefixes();
    }

    private static void ExecFmultLmult(SnesSuperFxState s)
    {
        int prod = (short)s.R[s.Draw.Sreg] * (short)s.R[6];

        if ((s.Alt & 1) != 0)
            s.R[4] = (ushort)prod;

        s.CycleBudget -= (s.Bus.Cfgr & 0x20) != 0 ? 4 : 8;
        s.SetFlag(SnesSuperFxState.SfrCarry, (prod & 0x8000) != 0);
        WriteResultZS(s, s.Draw.Dreg, (ushort)(prod >> 16));
    }

    private static void ExecJumpReg(SnesSuperFxState s, int lo)
    {
        if ((s.Alt & 1) != 0)
        {
            s.Bus.Pbr = (byte)(s.R[lo] & 0x7F);
            s.WriteReg(15, s.R[s.Draw.Sreg]);
            s.Bus.Cbr = (ushort)(s.R[15] & 0xFFF0);
            s.Cache.ValidMask = 0;
        }
        else
        {
            s.WriteReg(15, s.R[lo]);
        }

        s.ResetPrefixes();
    }
}
