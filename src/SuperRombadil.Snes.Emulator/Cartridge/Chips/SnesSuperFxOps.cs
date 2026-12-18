namespace SuperRombadil;

public static class SnesSuperFxOps
{
    public static void StepInstruction(SnesSuperFxState s)
    {
        byte op = s.Cache.Pipe;
        s.Cache.Pipe = s.ReadCode(s.R[15]);
        s.Cache.R15Modified = false;

        ExecuteOpcode(s, op);

        if (!s.Cache.R15Modified)
            s.R[15]++;
    }

    private static byte ReadImmByte(SnesSuperFxState s)
    {
        byte value = s.Cache.Pipe;
        s.R[15]++;
        s.Cache.Pipe = s.ReadCode(s.R[15]);
        return value;
    }

    private static ushort ReadImmWord(SnesSuperFxState s)
    {
        byte lo = ReadImmByte(s);
        byte hi = ReadImmByte(s);
        return (ushort)(lo | (hi << 8));
    }

    private static void ExecuteOpcode(SnesSuperFxState s, byte op)
    {
        int hi = op >> 4;
        int lo = op & 0x0F;

        switch (hi)
        {
            case 0x0: ExecGroup0(s, lo); break;
            case 0x1: ExecToOrMove(s, lo); break;
            case 0x2: ExecWith(s, lo); break;
            case 0x3: ExecGroup3(s, lo); break;
            case 0x4: ExecGroup4(s, lo); break;
            case 0x5: SnesSuperFxAlu.ExecAddAdc(s, lo); break;
            case 0x6: SnesSuperFxAlu.ExecSubSbcCmp(s, lo); break;
            case 0x7: SnesSuperFxAlu.ExecMergeAndBic(s, lo); break;
            case 0x8: SnesSuperFxAlu.ExecMult(s, lo); break;
            case 0x9: SnesSuperFxAlu.ExecGroup9(s, lo); break;
            case 0xA: ExecIbtLmsSms(s, lo); break;
            case 0xB: ExecFromOrMoves(s, lo); break;
            case 0xC: SnesSuperFxAlu.ExecHibOrXor(s, lo); break;
            case 0xD: ExecIncOrBank(s, lo); break;
            case 0xE: ExecDecOrGet(s, lo); break;
            case 0xF: ExecIwtLmSm(s, lo); break;
        }
    }

    private static void ExecGroup0(SnesSuperFxState s, int lo)
    {
        switch (lo)
        {
            case 0x0:
                SnesSuperFxPlot.Flush(s);
                s.SetFlag(SnesSuperFxState.SfrGo, false);
                s.SetFlag(SnesSuperFxState.SfrIrq, true);
                s.ResetPrefixes();
                break;
            case 0x1:
                s.ResetPrefixes();
                break;
            case 0x2:
                ushort newCbr = (ushort)(s.R[15] & 0xFFF0);
                if (s.Bus.Cbr != newCbr)
                {
                    s.Bus.Cbr = newCbr;
                    s.Cache.ValidMask = 0;
                }
                s.ResetPrefixes();
                break;
            case 0x3:
                ushort v3 = s.R[s.Draw.Sreg];
                ushort r3 = (ushort)(v3 >> 1);
                s.SetFlag(SnesSuperFxState.SfrCarry, (v3 & 1) != 0);
                SnesSuperFxAlu.WriteResultZS(s, s.Draw.Dreg, r3);
                break;
            case 0x4:
                ushort v4 = s.R[s.Draw.Sreg];
                ushort r4 = (ushort)((v4 << 1) | (s.GetFlag(SnesSuperFxState.SfrCarry) ? 1 : 0));
                s.SetFlag(SnesSuperFxState.SfrCarry, (v4 & 0x8000) != 0);
                SnesSuperFxAlu.WriteResultZS(s, s.Draw.Dreg, r4);
                break;
            default:
                ExecBranch(s, lo);
                break;
        }
    }

    private static void ExecBranch(SnesSuperFxState s, int lo)
    {
        sbyte disp = (sbyte)ReadImmByte(s);
        bool sf = s.GetFlag(SnesSuperFxState.SfrSign);
        bool vf = s.GetFlag(SnesSuperFxState.SfrOverflow);
        bool zf = s.GetFlag(SnesSuperFxState.SfrZero);
        bool cf = s.GetFlag(SnesSuperFxState.SfrCarry);

        bool take = lo switch
        {
            0x5 => true,
            0x6 => sf == vf,
            0x7 => sf != vf,
            0x8 => !zf,
            0x9 => zf,
            0xA => !sf,
            0xB => sf,
            0xC => !cf,
            0xD => cf,
            0xE => !vf,
            _ => vf,
        };

        if (take)
            s.WriteReg(15, (ushort)(s.R[15] + disp));
    }

    private static void ExecToOrMove(SnesSuperFxState s, int n)
    {
        if (s.GetFlag(SnesSuperFxState.SfrB))
        {
            s.WriteReg(n, s.R[s.Draw.Sreg]);
            s.ResetPrefixes();
            return;
        }

        s.Draw.Dreg = (byte)n;
    }

    private static void ExecWith(SnesSuperFxState s, int n)
    {
        s.Draw.Sreg = (byte)n;
        s.Draw.Dreg = (byte)n;
        s.SetFlag(SnesSuperFxState.SfrB, true);
    }

    private static void ExecFromOrMoves(SnesSuperFxState s, int n)
    {
        if (s.GetFlag(SnesSuperFxState.SfrB))
        {
            ushort val = s.R[n];
            s.SetFlag(SnesSuperFxState.SfrOverflow, (val & 0x0080) != 0);
            SnesSuperFxAlu.WriteResultZS(s, s.Draw.Dreg, val);
            return;
        }

        s.Draw.Sreg = (byte)n;
    }

    private static void ExecGroup3(SnesSuperFxState s, int lo)
    {
        if (lo < 0xC)
        {
            ushort addr = s.R[lo];

            if ((s.Alt & 1) != 0)
            {
                s.Cache.RamAddr = addr;
                s.CycleBudget -= 2;
                s.WriteGsuRam(s.Bus.Rambr, addr, (byte)s.R[s.Draw.Sreg]);
            }
            else
            {
                s.WriteRamWord(addr, s.R[s.Draw.Sreg]);
            }

            s.ResetPrefixes();
            return;
        }

        switch (lo)
        {
            case 0xC:
                s.R[12]--;
                s.SetFlag(SnesSuperFxState.SfrZero, s.R[12] == 0);
                s.SetFlag(SnesSuperFxState.SfrSign, (s.R[12] & 0x8000) != 0);
                if (s.R[12] != 0)
                    s.WriteReg(15, s.R[13]);
                s.ResetPrefixes();
                break;
            case 0xD: s.SetFlag(SnesSuperFxState.SfrAlt1, true); break;
            case 0xE: s.SetFlag(SnesSuperFxState.SfrAlt2, true); break;
            case 0xF: s.Bus.Sfr |= SnesSuperFxState.SfrAlt1 | SnesSuperFxState.SfrAlt2; break;
        }
    }

    private static void ExecGroup4(SnesSuperFxState s, int lo)
    {
        if (lo < 0xC)
        {
            ushort addr = s.R[lo];
            ushort val;

            if ((s.Alt & 1) != 0)
            {
                s.Cache.RamAddr = addr;
                s.CycleBudget -= 2;
                val = s.ReadGsuRam(s.Bus.Rambr, addr);
            }
            else
            {
                val = s.ReadRamWord(addr);
            }

            s.WriteReg(s.Draw.Dreg, val);
            s.ResetPrefixes();
            return;
        }

        switch (lo)
        {
            case 0xC:
                if ((s.Alt & 1) != 0)
                {
                    byte px = SnesSuperFxPlot.ReadPixel(s);
                    s.WriteReg(s.Draw.Dreg, px);
                    s.SetFlag(SnesSuperFxState.SfrZero, px == 0);
                    s.SetFlag(SnesSuperFxState.SfrSign, (px & 0x80) != 0);
                }
                else
                {
                    SnesSuperFxPlot.Plot(s);
                }
                s.ResetPrefixes();
                break;
            case 0xD:
                ushort sw = s.R[s.Draw.Sreg];
                SnesSuperFxAlu.WriteResultZS(s, s.Draw.Dreg, (ushort)((sw >> 8) | (sw << 8)));
                break;
            case 0xE:
                if ((s.Alt & 1) != 0)
                    s.Draw.Por = (byte)(s.R[s.Draw.Sreg] & 0x1F);
                else
                    SnesSuperFxPlot.WriteColor(s, (byte)s.R[s.Draw.Sreg]);
                s.ResetPrefixes();
                break;
            case 0xF:
                SnesSuperFxAlu.WriteResultZS(s, s.Draw.Dreg, (ushort)~s.R[s.Draw.Sreg]);
                break;
        }
    }

    private static void ExecIbtLmsSms(SnesSuperFxState s, int n)
    {
        byte imm = ReadImmByte(s);
        int alt = s.Alt;

        if (alt == 0)
            s.WriteReg(n, (ushort)(sbyte)imm);
        else if (alt == 2)
            s.WriteRamWord((ushort)(imm << 1), s.R[n]);
        else
            s.WriteReg(n, s.ReadRamWord((ushort)(imm << 1)));

        s.ResetPrefixes();
    }

    private static void ExecIncOrBank(SnesSuperFxState s, int n)
    {
        if (n < 15)
        {
            SnesSuperFxAlu.WriteResultZS(s, n, (ushort)(s.R[n] + 1));
            return;
        }

        int alt = s.Alt;

        if (alt == 2)
        {
            SnesSuperFxPlot.Flush(s);
            s.Bus.Rambr = (byte)(s.R[s.Draw.Sreg] & 1);
        }
        else if (alt == 3)
        {
            s.Bus.Rombr = (byte)(s.R[s.Draw.Sreg] & 0x7F);
        }
        else
        {
            SnesSuperFxPlot.WriteColor(s, s.Cache.RomBuffer);
        }

        s.ResetPrefixes();
    }

    private static void ExecDecOrGet(SnesSuperFxState s, int n)
    {
        if (n < 15)
        {
            SnesSuperFxAlu.WriteResultZS(s, n, (ushort)(s.R[n] - 1));
            return;
        }

        byte rb = s.Cache.RomBuffer;
        ushort val = s.Alt switch
        {
            1 => (ushort)((rb << 8) | (s.R[s.Draw.Sreg] & 0xFF)),
            2 => (ushort)((s.R[s.Draw.Sreg] & 0xFF00) | rb),
            3 => (ushort)(sbyte)rb,
            _ => rb,
        };
        s.WriteReg(s.Draw.Dreg, val);
        s.ResetPrefixes();
    }

    private static void ExecIwtLmSm(SnesSuperFxState s, int n)
    {
        ushort imm = ReadImmWord(s);
        int alt = s.Alt;

        if (alt == 0)
            s.WriteReg(n, imm);
        else if (alt == 2)
            s.WriteRamWord(imm, s.R[n]);
        else
            s.WriteReg(n, s.ReadRamWord(imm));

        s.ResetPrefixes();
    }
}
