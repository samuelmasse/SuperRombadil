namespace SuperRombadil;

public static class Spc700Ops
{
    public static int Execute(Spc700 cpu, ref Spc700State s, byte op) => (op & 0x0F) switch
    {
        0x0 => ExecCol0(cpu, ref s, op),
        0x1 => ExecTcall(cpu, ref s, op),
        0x2 => ExecSetClr1(cpu, op),
        0x3 => ExecBbsBbc(cpu, op),
        0x4 or 0x5 or 0x6 or 0x7 or 0x8 or 0x9 => ExecAluOrMov(cpu, ref s, op),
        0xA => ExecColA(cpu, ref s, op),
        0xB => ExecColB(cpu, ref s, op),
        0xC => ExecColC(cpu, ref s, op),
        0xD => ExecColD(cpu, ref s, op),
        0xE => ExecColE(cpu, ref s, op),
        _ => ExecColF(cpu, ref s, op),
    };

    private static int ExecCol0(Spc700 cpu, ref Spc700State s, byte op) => op switch
    {
        0x00 => 2,
        0x10 => cpu.Branch(!s.Flag(Spc700State.FlagN), 2),
        0x20 => SetFlag(ref s, Spc700State.FlagP, false, 2),
        0x30 => cpu.Branch(s.Flag(Spc700State.FlagN), 2),
        0x40 => SetFlag(ref s, Spc700State.FlagP, true, 2),
        0x50 => cpu.Branch(!s.Flag(Spc700State.FlagV), 2),
        0x60 => SetFlag(ref s, Spc700State.FlagC, false, 2),
        0x70 => cpu.Branch(s.Flag(Spc700State.FlagV), 2),
        0x80 => SetFlag(ref s, Spc700State.FlagC, true, 2),
        0x90 => cpu.Branch(!s.Flag(Spc700State.FlagC), 2),
        0xA0 => SetFlag(ref s, Spc700State.FlagI, true, 3),
        0xB0 => cpu.Branch(s.Flag(Spc700State.FlagC), 2),
        0xC0 => SetFlag(ref s, Spc700State.FlagI, false, 3),
        0xD0 => cpu.Branch(!s.Flag(Spc700State.FlagZ), 2),
        0xE0 => ClearVH(ref s),
        _ => cpu.Branch(s.Flag(Spc700State.FlagZ), 2),
    };

    private static int ExecTcall(Spc700 cpu, ref Spc700State s, byte op)
    {
        cpu.PushWord(s.Pc);
        s.Pc = cpu.ReadWord((ushort)(0xFFDE - ((op >> 4) << 1)));
        return 8;
    }

    private static int ExecSetClr1(Spc700 cpu, byte op)
    {
        ushort addr = cpu.Dp(cpu.Fetch());
        byte mask = (byte)(1 << (op >> 5));
        byte val = cpu.Read(addr);
        cpu.Write(addr, (op & 0x10) == 0 ? (byte)(val | mask) : (byte)(val & ~mask));
        return 4;
    }

    private static int ExecBbsBbc(Spc700 cpu, byte op)
    {
        byte val = cpu.Read(cpu.Dp(cpu.Fetch()));
        bool bitSet = (val & (1 << (op >> 5))) != 0;
        return cpu.Branch((op & 0x10) == 0 ? bitSet : !bitSet, 5);
    }

    private static int ExecAluOrMov(Spc700 cpu, ref Spc700State s, byte op)
    {
        if (op >= 0xC0)
            return ExecMovBlock(cpu, ref s, op);

        int alu = op >> 5;
        bool odd = (op & 0x10) != 0;

        switch (op & 0x0F)
        {
            case 4:
                s.A = Spc700Alu.ApplyBinary(ref s, alu, s.A, cpu.Read(cpu.Dp(odd ? (byte)(cpu.Fetch() + s.X) : cpu.Fetch())));
                return odd ? 4 : 3;
            case 5:
                s.A = Spc700Alu.ApplyBinary(ref s, alu, s.A, cpu.Read((ushort)(cpu.FetchWord() + (odd ? s.X : 0))));
                return odd ? 5 : 4;
            case 6:
                ushort addr6 = odd ? (ushort)(cpu.FetchWord() + s.Y) : cpu.Dp(s.X);
                s.A = Spc700Alu.ApplyBinary(ref s, alu, s.A, cpu.Read(addr6));
                return odd ? 5 : 3;
            case 7:
                ushort ptr7 = odd ? (ushort)(cpu.ReadDpWord(cpu.Fetch()) + s.Y) : cpu.ReadDpWord((byte)(cpu.Fetch() + s.X));
                s.A = Spc700Alu.ApplyBinary(ref s, alu, s.A, cpu.Read(ptr7));
                return 6;
            case 8:
                if (!odd)
                {
                    s.A = Spc700Alu.ApplyBinary(ref s, alu, s.A, cpu.Fetch());
                    return 2;
                }

                byte imm = cpu.Fetch();
                ushort dst8 = cpu.Dp(cpu.Fetch());
                byte res8 = Spc700Alu.ApplyBinary(ref s, alu, cpu.Read(dst8), imm);

                if (alu != 3)
                    cpu.Write(dst8, res8);

                return 5;
            default:
                ushort src9 = odd ? cpu.Dp(s.Y) : cpu.Dp(cpu.Fetch());
                ushort dst9 = odd ? cpu.Dp(s.X) : cpu.Dp(cpu.Fetch());
                byte valSrc = cpu.Read(src9);
                byte res9 = Spc700Alu.ApplyBinary(ref s, alu, cpu.Read(dst9), valSrc);

                if (alu != 3)
                    cpu.Write(dst9, res9);

                return odd ? 5 : 6;
        }
    }

    private static int ExecMovBlock(Spc700 cpu, ref Spc700State s, byte op)
    {
        switch (op)
        {
            case 0xC4: cpu.Write(cpu.Dp(cpu.Fetch()), s.A); return 4;
            case 0xC5: cpu.Write(cpu.FetchWord(), s.A); return 5;
            case 0xC6: cpu.Write(cpu.Dp(s.X), s.A); return 4;
            case 0xC7: cpu.Write(cpu.ReadDpWord((byte)(cpu.Fetch() + s.X)), s.A); return 7;
            case 0xC8: Spc700Alu.Compare(ref s, s.X, cpu.Fetch()); return 2;
            case 0xC9: cpu.Write(cpu.FetchWord(), s.X); return 5;
            case 0xD4: cpu.Write(cpu.Dp((byte)(cpu.Fetch() + s.X)), s.A); return 5;
            case 0xD5: cpu.Write((ushort)(cpu.FetchWord() + s.X), s.A); return 6;
            case 0xD6: cpu.Write((ushort)(cpu.FetchWord() + s.Y), s.A); return 6;
            case 0xD7: cpu.Write((ushort)(cpu.ReadDpWord(cpu.Fetch()) + s.Y), s.A); return 7;
            case 0xD8: cpu.Write(cpu.Dp(cpu.Fetch()), s.X); return 4;
            case 0xD9: cpu.Write(cpu.Dp((byte)(cpu.Fetch() + s.Y)), s.X); return 5;
            case 0xE4: s.A = s.SetNz(cpu.Read(cpu.Dp(cpu.Fetch()))); return 3;
            case 0xE5: s.A = s.SetNz(cpu.Read(cpu.FetchWord())); return 4;
            case 0xE6: s.A = s.SetNz(cpu.Read(cpu.Dp(s.X))); return 3;
            case 0xE7: s.A = s.SetNz(cpu.Read(cpu.ReadDpWord((byte)(cpu.Fetch() + s.X)))); return 6;
            case 0xE8: s.A = s.SetNz(cpu.Fetch()); return 2;
            case 0xE9: s.X = s.SetNz(cpu.Read(cpu.FetchWord())); return 4;
            case 0xF4: s.A = s.SetNz(cpu.Read(cpu.Dp((byte)(cpu.Fetch() + s.X)))); return 4;
            case 0xF5: s.A = s.SetNz(cpu.Read((ushort)(cpu.FetchWord() + s.X))); return 5;
            case 0xF6: s.A = s.SetNz(cpu.Read((ushort)(cpu.FetchWord() + s.Y))); return 5;
            case 0xF7: s.A = s.SetNz(cpu.Read((ushort)(cpu.ReadDpWord(cpu.Fetch()) + s.Y))); return 6;
            case 0xF8: s.X = s.SetNz(cpu.Read(cpu.Dp(cpu.Fetch()))); return 3;
            default: s.X = s.SetNz(cpu.Read(cpu.Dp((byte)(cpu.Fetch() + s.Y)))); return 4;
        }
    }

    private static int ExecColA(Spc700 cpu, ref Spc700State s, byte op)
    {
        switch (op)
        {
            case 0x0A: case 0x2A: case 0x4A: case 0x6A: case 0x8A: case 0xAA: case 0xCA: case 0xEA:
                return ExecMemBit(cpu, ref s, op);
            case 0x1A:
                byte dp1 = cpu.Fetch();
                ushort dec = (ushort)(cpu.ReadDpWord(dp1) - 1);
                cpu.WriteDpWord(dp1, s.SetNz16(dec));
                return 6;
            case 0x3A:
                byte dp3 = cpu.Fetch();
                ushort inc = (ushort)(cpu.ReadDpWord(dp3) + 1);
                cpu.WriteDpWord(dp3, s.SetNz16(inc));
                return 6;
            case 0x5A: Spc700Alu.CmpW(ref s, cpu.ReadDpWord(cpu.Fetch())); return 4;
            case 0x7A: Spc700Alu.AddW(ref s, cpu.ReadDpWord(cpu.Fetch())); return 5;
            case 0x9A: Spc700Alu.SubW(ref s, cpu.ReadDpWord(cpu.Fetch())); return 5;
            case 0xBA: s.Ya = s.SetNz16(cpu.ReadDpWord(cpu.Fetch())); return 5;
            case 0xDA: cpu.WriteDpWord(cpu.Fetch(), s.Ya); return 5;
            default:
                byte src = cpu.Read(cpu.Dp(cpu.Fetch()));
                cpu.Write(cpu.Dp(cpu.Fetch()), src);
                return 5;
        }
    }

    private static int ExecMemBit(Spc700 cpu, ref Spc700State s, byte op)
    {
        ushort raw = cpu.FetchWord();
        ushort addr = (ushort)(raw & 0x1FFF);
        int bit = raw >> 13;
        byte val = cpu.Read(addr);
        bool bitVal = ((val >> bit) & 1) != 0;

        switch (op)
        {
            case 0x0A: s.SetFlag(Spc700State.FlagC, s.Flag(Spc700State.FlagC) || bitVal); return 5;
            case 0x2A: s.SetFlag(Spc700State.FlagC, s.Flag(Spc700State.FlagC) || !bitVal); return 5;
            case 0x4A: s.SetFlag(Spc700State.FlagC, s.Flag(Spc700State.FlagC) && bitVal); return 4;
            case 0x6A: s.SetFlag(Spc700State.FlagC, s.Flag(Spc700State.FlagC) && !bitVal); return 4;
            case 0x8A: s.SetFlag(Spc700State.FlagC, s.Flag(Spc700State.FlagC) ^ bitVal); return 5;
            case 0xAA: s.SetFlag(Spc700State.FlagC, bitVal); return 4;
            case 0xCA:
                byte mask = (byte)(1 << bit);
                cpu.Write(addr, s.Flag(Spc700State.FlagC) ? (byte)(val | mask) : (byte)(val & ~mask));
                return 6;
            default:
                cpu.Write(addr, (byte)(val ^ (1 << bit)));
                return 5;
        }
    }

    private static int ExecColB(Spc700 cpu, ref Spc700State s, byte op)
    {
        bool odd = (op & 0x10) != 0;
        ushort addr = cpu.Dp(odd ? (byte)(cpu.Fetch() + s.X) : cpu.Fetch());

        if (op < 0xC0)
        {
            cpu.Write(addr, Spc700Alu.ApplyRmw(ref s, op >> 5, cpu.Read(addr)));
            return odd ? 5 : 4;
        }

        if (op < 0xE0)
        {
            cpu.Write(addr, s.Y);
            return odd ? 5 : 4;
        }

        s.Y = s.SetNz(cpu.Read(addr));
        return odd ? 4 : 3;
    }

    private static int ExecColC(Spc700 cpu, ref Spc700State s, byte op)
    {
        bool odd = (op & 0x10) != 0;

        if (op < 0xC0)
        {
            if (odd)
            {
                s.A = Spc700Alu.ApplyRmw(ref s, op >> 5, s.A);
                return 2;
            }

            ushort addr = cpu.FetchWord();
            cpu.Write(addr, Spc700Alu.ApplyRmw(ref s, op >> 5, cpu.Read(addr)));
            return 5;
        }

        switch (op)
        {
            case 0xCC: cpu.Write(cpu.FetchWord(), s.Y); return 5;
            case 0xDC: s.Y = s.SetNz((byte)(s.Y - 1)); return 2;
            case 0xEC: s.Y = s.SetNz(cpu.Read(cpu.FetchWord())); return 4;
            default: s.Y = s.SetNz((byte)(s.Y + 1)); return 2;
        }
    }

    private static int ExecColD(Spc700 cpu, ref Spc700State s, byte op)
    {
        switch (op)
        {
            case 0x0D: cpu.Push(s.Psw); return 4;
            case 0x1D: s.X = s.SetNz((byte)(s.X - 1)); return 2;
            case 0x2D: cpu.Push(s.A); return 4;
            case 0x3D: s.X = s.SetNz((byte)(s.X + 1)); return 2;
            case 0x4D: cpu.Push(s.X); return 4;
            case 0x5D: s.X = s.SetNz(s.A); return 2;
            case 0x6D: cpu.Push(s.Y); return 4;
            case 0x7D: s.A = s.SetNz(s.X); return 2;
            case 0x8D: s.Y = s.SetNz(cpu.Fetch()); return 2;
            case 0x9D: s.X = s.SetNz(s.Sp); return 2;
            case 0xAD: Spc700Alu.Compare(ref s, s.Y, cpu.Fetch()); return 2;
            case 0xBD: s.Sp = s.X; return 2;
            case 0xCD: s.X = s.SetNz(cpu.Fetch()); return 2;
            case 0xDD: s.A = s.SetNz(s.Y); return 2;
            case 0xED: s.SetFlag(Spc700State.FlagC, !s.Flag(Spc700State.FlagC)); return 3;
            default: s.Y = s.SetNz(s.A); return 2;
        }
    }

    private static int ExecColE(Spc700 cpu, ref Spc700State s, byte op)
    {
        switch (op)
        {
            case 0x0E:
                ushort a0 = cpu.FetchWord();
                byte v0 = cpu.Read(a0);
                s.SetNz((byte)(s.A - v0));
                cpu.Write(a0, (byte)(v0 | s.A));
                return 6;
            case 0x1E: Spc700Alu.Compare(ref s, s.X, cpu.Read(cpu.FetchWord())); return 4;
            case 0x2E: return cpu.Branch(s.A != cpu.Read(cpu.Dp(cpu.Fetch())), 5);
            case 0x3E: Spc700Alu.Compare(ref s, s.X, cpu.Read(cpu.Dp(cpu.Fetch()))); return 3;
            case 0x4E:
                ushort a4 = cpu.FetchWord();
                byte v4 = cpu.Read(a4);
                s.SetNz((byte)(s.A - v4));
                cpu.Write(a4, (byte)(v4 & ~s.A));
                return 6;
            case 0x5E: Spc700Alu.Compare(ref s, s.Y, cpu.Read(cpu.FetchWord())); return 4;
            case 0x6E:
                ushort d6 = cpu.Dp(cpu.Fetch());
                byte v6 = (byte)(cpu.Read(d6) - 1);
                cpu.Write(d6, v6);
                return cpu.Branch(v6 != 0, 5);
            case 0x7E: Spc700Alu.Compare(ref s, s.Y, cpu.Read(cpu.Dp(cpu.Fetch()))); return 3;
            case 0x8E: s.Psw = cpu.Pull(); return 4;
            case 0x9E: Spc700Alu.Div(ref s); return 12;
            case 0xAE: s.A = cpu.Pull(); return 4;
            case 0xBE: Spc700Alu.Das(ref s); return 3;
            case 0xCE: s.X = cpu.Pull(); return 4;
            case 0xDE: return cpu.Branch(s.A != cpu.Read(cpu.Dp((byte)(cpu.Fetch() + s.X))), 6);
            case 0xEE: s.Y = cpu.Pull(); return 4;
            default: s.Y--; return cpu.Branch(s.Y != 0, 4);
        }
    }

    private static int ExecColF(Spc700 cpu, ref Spc700State s, byte op)
    {
        switch (op)
        {
            case 0x0F:
                cpu.PushWord(s.Pc);
                cpu.Push(s.Psw);
                s.SetFlag(Spc700State.FlagB, true);
                s.SetFlag(Spc700State.FlagI, false);
                s.Pc = cpu.ReadWord(0xFFDE);
                return 8;
            case 0x1F: s.Pc = cpu.ReadWord((ushort)(cpu.FetchWord() + s.X)); return 6;
            case 0x2F: return cpu.Branch(true, 2);
            case 0x3F: ushort callTarget = cpu.FetchWord(); cpu.PushWord(s.Pc); s.Pc = callTarget; return 8;
            case 0x4F: byte pageOffset = cpu.Fetch(); cpu.PushWord(s.Pc); s.Pc = (ushort)(0xFF00 | pageOffset); return 6;
            case 0x5F: s.Pc = cpu.FetchWord(); return 3;
            case 0x6F: s.Pc = cpu.PullWord(); return 5;
            case 0x7F: s.Psw = cpu.Pull(); s.Pc = cpu.PullWord(); return 6;
            case 0x8F: byte imm = cpu.Fetch(); cpu.Write(cpu.Dp(cpu.Fetch()), imm); return 5;
            case 0x9F: s.A = s.SetNz((byte)((s.A << 4) | (s.A >> 4))); return 5;
            case 0xAF: cpu.Write(cpu.Dp(s.X++), s.A); return 4;
            case 0xBF: s.A = s.SetNz(cpu.Read(cpu.Dp(s.X++))); return 4;
            case 0xCF: Spc700Alu.Mul(ref s); return 9;
            case 0xDF: Spc700Alu.Daa(ref s); return 3;
            default: s.Halted = true; return 3;
        }
    }

    private static int SetFlag(ref Spc700State s, byte mask, bool value, int cycles)
    {
        s.SetFlag(mask, value);
        return cycles;
    }

    private static int ClearVH(ref Spc700State s)
    {
        s.SetFlag(Spc700State.FlagV | Spc700State.FlagH, false);
        return 2;
    }
}
