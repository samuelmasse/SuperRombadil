namespace SuperRombadil;

public static class Spc700Ops
{
    public static void Execute(Spc700 cpu, ref Spc700State s, byte op)
    {
        switch (op & 0x0F)
        {
            case 0x0: ExecCol0(cpu, ref s, op); break;
            case 0x1: ExecTcall(cpu, ref s, op); break;
            case 0x2: ExecSetClr1(cpu, op); break;
            case 0x3: ExecBbsBbc(cpu, op); break;
            case 0x4: case 0x5: case 0x6: case 0x7: case 0x8: case 0x9: ExecAluOrMov(cpu, ref s, op); break;
            case 0xA: ExecColA(cpu, ref s, op); break;
            case 0xB: ExecColB(cpu, ref s, op); break;
            case 0xC: ExecColC(cpu, ref s, op); break;
            case 0xD: ExecColD(cpu, ref s, op); break;
            case 0xE: ExecColE(cpu, ref s, op); break;
            default: ExecColF(cpu, ref s, op); break;
        }
    }

    private static void ExecCol0(Spc700 cpu, ref Spc700State s, byte op)
    {
        switch (op)
        {
            case 0x00: cpu.Idle(); break;
            case 0x10: cpu.Branch(!s.Flag(Spc700State.FlagN)); break;
            case 0x20: cpu.Idle(); s.SetFlag(Spc700State.FlagP, false); break;
            case 0x30: cpu.Branch(s.Flag(Spc700State.FlagN)); break;
            case 0x40: cpu.Idle(); s.SetFlag(Spc700State.FlagP, true); break;
            case 0x50: cpu.Branch(!s.Flag(Spc700State.FlagV)); break;
            case 0x60: cpu.Idle(); s.SetFlag(Spc700State.FlagC, false); break;
            case 0x70: cpu.Branch(s.Flag(Spc700State.FlagV)); break;
            case 0x80: cpu.Idle(); s.SetFlag(Spc700State.FlagC, true); break;
            case 0x90: cpu.Branch(!s.Flag(Spc700State.FlagC)); break;
            case 0xA0: cpu.Idle(2); s.SetFlag(Spc700State.FlagI, true); break;
            case 0xB0: cpu.Branch(s.Flag(Spc700State.FlagC)); break;
            case 0xC0: cpu.Idle(2); s.SetFlag(Spc700State.FlagI, false); break;
            case 0xD0: cpu.Branch(!s.Flag(Spc700State.FlagZ)); break;
            case 0xE0: cpu.Idle(); s.SetFlag(Spc700State.FlagV | Spc700State.FlagH, false); break;
            default: cpu.Branch(s.Flag(Spc700State.FlagZ)); break;
        }
    }

    private static void ExecTcall(Spc700 cpu, ref Spc700State s, byte op)
    {
        cpu.Idle(2);
        cpu.PushWord(s.Pc);
        cpu.Idle();
        s.Pc = cpu.ReadWord((ushort)(0xFFDE - ((op >> 4) << 1)));
    }

    private static void ExecSetClr1(Spc700 cpu, byte op)
    {
        ushort addr = cpu.Dp(cpu.Fetch());
        byte mask = (byte)(1 << (op >> 5));
        byte val = cpu.Read(addr);
        cpu.Write(addr, (op & 0x10) == 0 ? (byte)(val | mask) : (byte)(val & ~mask));
    }

    private static void ExecBbsBbc(Spc700 cpu, byte op)
    {
        byte val = cpu.Read(cpu.Dp(cpu.Fetch()));
        cpu.Idle();
        bool bitSet = (val & (1 << (op >> 5))) != 0;
        cpu.Branch((op & 0x10) == 0 ? bitSet : !bitSet);
    }

    private static void ExecAluOrMov(Spc700 cpu, ref Spc700State s, byte op)
    {
        if (op >= 0xC0)
        {
            Spc700MemOps.ExecMovBlock(cpu, ref s, op);
            return;
        }

        int alu = op >> 5;
        bool odd = (op & 0x10) != 0;

        switch (op & 0x0F)
        {
            case 4:
                byte dp4 = cpu.Fetch();
                if (odd) { cpu.Idle(); dp4 = (byte)(dp4 + s.X); }
                s.A = Spc700Alu.ApplyBinary(ref s, alu, s.A, cpu.Read(cpu.Dp(dp4)));
                break;
            case 5:
                ushort a5 = cpu.FetchWord();
                if (odd) { cpu.Idle(); a5 = (ushort)(a5 + s.X); }
                s.A = Spc700Alu.ApplyBinary(ref s, alu, s.A, cpu.Read(a5));
                break;
            case 6:
                ushort a6;
                if (odd) { a6 = cpu.FetchWord(); cpu.Idle(); a6 = (ushort)(a6 + s.Y); }
                else { cpu.Idle(); a6 = cpu.Dp(s.X); }
                s.A = Spc700Alu.ApplyBinary(ref s, alu, s.A, cpu.Read(a6));
                break;
            case 7:
                ushort ptr7 = odd ? Spc700MemOps.ReadIndY(cpu, s.Y) : Spc700MemOps.ReadIndX(cpu, s.X);
                s.A = Spc700Alu.ApplyBinary(ref s, alu, s.A, cpu.Read(ptr7));
                break;
            case 8: ExecAluImm(cpu, ref s, alu, odd); break;
            default: ExecAluDp(cpu, ref s, alu, odd); break;
        }
    }

    private static void ExecAluImm(Spc700 cpu, ref Spc700State s, int alu, bool odd)
    {
        if (!odd)
        {
            s.A = Spc700Alu.ApplyBinary(ref s, alu, s.A, cpu.Fetch());
            return;
        }

        byte imm = cpu.Fetch();
        ushort dst = cpu.Dp(cpu.Fetch());
        byte res = Spc700Alu.ApplyBinary(ref s, alu, cpu.Read(dst), imm);
        if (alu != 3) cpu.Write(dst, res); else cpu.Idle();
    }

    private static void ExecAluDp(Spc700 cpu, ref Spc700State s, int alu, bool odd)
    {
        if (odd)
        {
            cpu.Idle();
            byte vy = cpu.Read(cpu.Dp(s.Y));
            ushort dx = cpu.Dp(s.X);
            byte r = Spc700Alu.ApplyBinary(ref s, alu, cpu.Read(dx), vy);
            if (alu != 3) cpu.Write(dx, r); else cpu.Idle();
            return;
        }

        byte vs = cpu.Read(cpu.Dp(cpu.Fetch()));
        ushort dst = cpu.Dp(cpu.Fetch());
        byte res = Spc700Alu.ApplyBinary(ref s, alu, cpu.Read(dst), vs);
        if (alu != 3) cpu.Write(dst, res); else cpu.Idle();
    }

    private static void ExecColA(Spc700 cpu, ref Spc700State s, byte op)
    {
        switch (op)
        {
            case 0x0A: case 0x2A: case 0x4A: case 0x6A: case 0x8A: case 0xAA: case 0xCA: case 0xEA:
                Spc700MemOps.ExecMemBit(cpu, ref s, op);
                break;
            case 0x1A: Spc700MemOps.ExecIncDecW(cpu, ref s, -1); break;
            case 0x3A: Spc700MemOps.ExecIncDecW(cpu, ref s, 1); break;
            case 0x5A: Spc700Alu.CmpW(ref s, cpu.ReadDpWord(cpu.Fetch())); break;
            case 0x7A: Spc700Alu.AddW(ref s, cpu.ReadDpWordIdle(cpu.Fetch())); break;
            case 0x9A: Spc700Alu.SubW(ref s, cpu.ReadDpWordIdle(cpu.Fetch())); break;
            case 0xBA: s.Ya = s.SetNz16(cpu.ReadDpWordIdle(cpu.Fetch())); break;
            case 0xDA: cpu.WriteDpWord(cpu.Fetch(), s.Ya); break;
            default:
                byte src = cpu.Read(cpu.Dp(cpu.Fetch()));
                cpu.Write(cpu.Dp(cpu.Fetch()), src);
                break;
        }
    }

    private static void ExecColB(Spc700 cpu, ref Spc700State s, byte op)
    {
        bool odd = (op & 0x10) != 0;
        byte dp = cpu.Fetch();

        if (odd)
        {
            cpu.Idle();
            dp = (byte)(dp + s.X);
        }

        ushort addr = cpu.Dp(dp);

        if (op < 0xC0)
            cpu.Write(addr, Spc700Alu.ApplyRmw(ref s, op >> 5, cpu.Read(addr)));
        else if (op < 0xE0)
            Spc700MemOps.WriteWithDummyRead(cpu, addr, s.Y);
        else s.Y = s.SetNz(cpu.Read(addr));
    }

    private static void ExecColC(Spc700 cpu, ref Spc700State s, byte op)
    {
        bool odd = (op & 0x10) != 0;

        if (op < 0xC0)
        {
            if (odd)
            {
                cpu.Idle();
                s.A = Spc700Alu.ApplyRmw(ref s, op >> 5, s.A);
                return;
            }

            ushort addr = cpu.FetchWord();
            cpu.Write(addr, Spc700Alu.ApplyRmw(ref s, op >> 5, cpu.Read(addr)));
            return;
        }

        switch (op)
        {
            case 0xCC: Spc700MemOps.WriteWithDummyRead(cpu, cpu.FetchWord(), s.Y); break;
            case 0xDC: cpu.Idle(); s.Y = s.SetNz((byte)(s.Y - 1)); break;
            case 0xEC: s.Y = s.SetNz(cpu.Read(cpu.FetchWord())); break;
            default: cpu.Idle(); s.Y = s.SetNz((byte)(s.Y + 1)); break;
        }
    }

    private static void ExecColD(Spc700 cpu, ref Spc700State s, byte op)
    {
        switch (op)
        {
            case 0x0D: cpu.Idle(2); cpu.Push(s.Psw); break;
            case 0x1D: cpu.Idle(); s.X = s.SetNz((byte)(s.X - 1)); break;
            case 0x2D: cpu.Idle(2); cpu.Push(s.A); break;
            case 0x3D: cpu.Idle(); s.X = s.SetNz((byte)(s.X + 1)); break;
            case 0x4D: cpu.Idle(2); cpu.Push(s.X); break;
            case 0x5D: cpu.Idle(); s.X = s.SetNz(s.A); break;
            case 0x6D: cpu.Idle(2); cpu.Push(s.Y); break;
            case 0x7D: cpu.Idle(); s.A = s.SetNz(s.X); break;
            case 0x8D: s.Y = s.SetNz(cpu.Fetch()); break;
            case 0x9D: cpu.Idle(); s.X = s.SetNz(s.Sp); break;
            case 0xAD: Spc700Alu.Compare(ref s, s.Y, cpu.Fetch()); break;
            case 0xBD: cpu.Idle(); s.Sp = s.X; break;
            case 0xCD: s.X = s.SetNz(cpu.Fetch()); break;
            case 0xDD: cpu.Idle(); s.A = s.SetNz(s.Y); break;
            case 0xED: cpu.Idle(2); s.SetFlag(Spc700State.FlagC, !s.Flag(Spc700State.FlagC)); break;
            default: cpu.Idle(); s.Y = s.SetNz(s.A); break;
        }
    }

    private static void ExecColE(Spc700 cpu, ref Spc700State s, byte op)
    {
        switch (op)
        {
            case 0x0E:
                ushort a0 = cpu.FetchWord();
                byte v0 = cpu.Read(a0);
                cpu.Read(a0);
                s.SetNz((byte)(s.A - v0));
                cpu.Write(a0, (byte)(v0 | s.A));
                break;
            case 0x1E: Spc700Alu.Compare(ref s, s.X, cpu.Read(cpu.FetchWord())); break;
            case 0x2E: byte v2 = cpu.Read(cpu.Dp(cpu.Fetch())); cpu.Idle(); cpu.Branch(s.A != v2); break;
            case 0x3E: Spc700Alu.Compare(ref s, s.X, cpu.Read(cpu.Dp(cpu.Fetch()))); break;
            case 0x4E:
                ushort a4 = cpu.FetchWord();
                byte v4 = cpu.Read(a4);
                cpu.Read(a4);
                s.SetNz((byte)(s.A - v4));
                cpu.Write(a4, (byte)(v4 & ~s.A));
                break;
            case 0x5E: Spc700Alu.Compare(ref s, s.Y, cpu.Read(cpu.FetchWord())); break;
            case 0x6E:
                ushort d6 = cpu.Dp(cpu.Fetch());
                byte v6 = (byte)(cpu.Read(d6) - 1);
                cpu.Write(d6, v6);
                cpu.Branch(v6 != 0);
                break;
            case 0x7E: Spc700Alu.Compare(ref s, s.Y, cpu.Read(cpu.Dp(cpu.Fetch()))); break;
            case 0x8E: cpu.Idle(2); s.Psw = cpu.Pull(); break;
            case 0x9E: cpu.Idle(11); Spc700Alu.Div(ref s); break;
            case 0xAE: cpu.Idle(2); s.A = cpu.Pull(); break;
            case 0xBE: cpu.Idle(2); Spc700Alu.Das(ref s); break;
            case 0xCE: cpu.Idle(2); s.X = cpu.Pull(); break;
            case 0xDE:
                byte d = cpu.Fetch();
                cpu.Idle();
                byte vd = cpu.Read(cpu.Dp((byte)(d + s.X)));
                cpu.Idle();
                cpu.Branch(s.A != vd);
                break;
            case 0xEE: cpu.Idle(2); s.Y = cpu.Pull(); break;
            default: cpu.Idle(2); s.Y--; cpu.Branch(s.Y != 0); break;
        }
    }

    private static void ExecColF(Spc700 cpu, ref Spc700State s, byte op)
    {
        switch (op)
        {
            case 0x0F:
                cpu.Idle();
                cpu.PushWord(s.Pc);
                cpu.Push(s.Psw);
                cpu.Idle();
                s.SetFlag(Spc700State.FlagB, true);
                s.SetFlag(Spc700State.FlagI, false);
                s.Pc = cpu.ReadWord(0xFFDE);
                break;
            case 0x1F: ushort j1 = cpu.FetchWord(); cpu.Idle(); s.Pc = cpu.ReadWord((ushort)(j1 + s.X)); break;
            case 0x2F: cpu.Branch(true); break;
            case 0x3F: ushort ct = cpu.FetchWord(); cpu.Idle(); cpu.PushWord(s.Pc); cpu.Idle(2); s.Pc = ct; break;
            case 0x4F: byte po = cpu.Fetch(); cpu.Idle(); cpu.PushWord(s.Pc); cpu.Idle(); s.Pc = (ushort)(0xFF00 | po); break;
            case 0x5F: s.Pc = cpu.FetchWord(); break;
            case 0x6F: cpu.Idle(2); s.Pc = cpu.PullWord(); break;
            case 0x7F: cpu.Idle(2); s.Psw = cpu.Pull(); s.Pc = cpu.PullWord(); break;
            case 0x8F: byte imm = cpu.Fetch(); Spc700MemOps.WriteWithDummyRead(cpu, cpu.Dp(cpu.Fetch()), imm); break;
            case 0x9F: cpu.Idle(4); s.A = s.SetNz((byte)((s.A << 4) | (s.A >> 4))); break;
            case 0xAF: cpu.Idle(2); cpu.Write(cpu.Dp(s.X++), s.A); break;
            case 0xBF: cpu.Idle(); s.A = s.SetNz(cpu.Read(cpu.Dp(s.X++))); cpu.Idle(); break;
            case 0xCF: cpu.Idle(8); Spc700Alu.Mul(ref s); break;
            case 0xDF: cpu.Idle(2); Spc700Alu.Daa(ref s); break;
            default: cpu.Idle(2); s.Halted = true; break;
        }
    }
}
