namespace SuperRombadil;

public static class SnesCx4Ops
{
    private static readonly uint[] constants =
    [
        0x000000, 0xFFFFFF, 0x00FF00, 0xFF0000, 0x00FFFF, 0xFFFF00, 0x800000, 0x7FFFFF,
        0x008000, 0x007FFF, 0xFF7FFF, 0xFFFF7F, 0x010000, 0xFEFFFF, 0x000100, 0x00FEFF,
    ];

    public static void Execute(SnesCx4 cx4, ref Cx4State s, ushort op)
    {
        int grp = (op >> 10) & 0x3F;
        int mod = (op >> 8) & 0x03;
        byte low = (byte)op;

        if (grp < 0x10)
            ExecFlow(cx4, ref s, grp, mod, low);
        else if (grp < 0x20)
            ExecLoadOrCmp(cx4, ref s, grp, mod, low);
        else if (grp < 0x30)
            ExecAlu(cx4, ref s, grp, mod, low);
        else ExecShiftOrStore(cx4, ref s, grp, mod, low);
    }

    private static void ExecFlow(SnesCx4 cx4, ref Cx4State s, int grp, int mod, byte low)
    {
        switch (grp)
        {
            case 0x02: Jump(ref s, mod, low, true); break;
            case 0x03: Jump(ref s, mod, low, s.Zero); break;
            case 0x04: Jump(ref s, mod, low, s.Carry); break;
            case 0x05: Jump(ref s, mod, low, s.Negative); break;
            case 0x06: Jump(ref s, mod, low, s.Overflow); break;
            case 0x09: ExecSkip(ref s, mod, low); break;
            case 0x0A: Call(cx4, ref s, mod, low, true); break;
            case 0x0B: Call(cx4, ref s, mod, low, s.Zero); break;
            case 0x0C: Call(cx4, ref s, mod, low, s.Carry); break;
            case 0x0D: Call(cx4, ref s, mod, low, s.Negative); break;
            case 0x0E: Call(cx4, ref s, mod, low, s.Overflow); break;
            case 0x0F: cx4.PopCall(); break;
        }
    }

    private static void ExecLoadOrCmp(SnesCx4 cx4, ref Cx4State s, int grp, int mod, byte low)
    {
        switch (grp)
        {
            case 0x10: s.ExtPtr = (s.ExtPtr + 1) & 0xFFFFFF; break;
            case 0x12: Compare(ref s, ReadSrc(cx4, in s, low), ShiftA(s.A, mod)); break;
            case 0x13: Compare(ref s, low, ShiftA(s.A, mod)); break;
            case 0x14: Compare(ref s, ShiftA(s.A, mod), ReadSrc(cx4, in s, low)); break;
            case 0x15: Compare(ref s, ShiftA(s.A, mod), low); break;
            case 0x16: ExecSignExtend(ref s, mod); break;
            case 0x18: ExecMoveDest(cx4, ref s, mod, ReadSrc(cx4, in s, (byte)(low & 0x7F)), low, isReg: true); break;
            case 0x19: ExecMoveDest(cx4, ref s, mod, low, low, isReg: false); break;
            case 0x1A: LoadRamByte(cx4, ref s, mod, (int)(s.A & 0x0FFF)); break;
            case 0x1B: LoadRamByte(cx4, ref s, mod, (int)((s.RamPtr + low) & 0x0FFF)); break;
            case 0x1C: s.RomData = cx4.DataRom[s.A & 0x3FF]; break;
            case 0x1D: s.RomData = cx4.DataRom[((mod << 8) | low) & 0x3FF]; break;
            case 0x1E: SetProgramPage(ref s, mod, ReadSrc(cx4, in s, (byte)(low & 0x7F))); break;
            case 0x1F: SetProgramPage(ref s, mod, low); break;
        }
    }

    private static void ExecAlu(SnesCx4 cx4, ref Cx4State s, int grp, int mod, byte low)
    {
        uint src = (grp & 1) == 0 ? ReadSrc(cx4, in s, low) : low;
        uint shiftedA = ShiftA(s.A, mod);

        switch (grp >> 1)
        {
            case 0x10: s.A = Add(ref s, shiftedA, src); break;
            case 0x11: s.A = Sub(ref s, src, shiftedA); break;
            case 0x12: s.A = Sub(ref s, shiftedA, src); break;
            case 0x13:
                long prod = (long)SignExtend24(s.A) * SignExtend24(src);
                s.MulLow = (uint)(prod & 0xFFFFFF);
                s.MulHigh = (uint)((prod >> 24) & 0xFFFFFF);
                break;
            case 0x14: s.A = SetNz(ref s, ~(shiftedA ^ src)); break;
            case 0x15: s.A = SetNz(ref s, shiftedA ^ src); break;
            case 0x16: s.A = SetNz(ref s, shiftedA & src); break;
            case 0x17: s.A = SetNz(ref s, shiftedA | src); break;
        }
    }

    private static void ExecShiftOrStore(SnesCx4 cx4, ref Cx4State s, int grp, int mod, byte low)
    {
        switch (grp)
        {
            case 0x30: case 0x31:
                int shr = (int)(((grp & 1) == 0 ? ReadSrc(cx4, in s, low) : low) & 0x1F);
                s.A = SetNz(ref s, (s.A & 0xFFFFFF) >> shr);
                break;
            case 0x32: case 0x33:
                int sar = (int)(((grp & 1) == 0 ? ReadSrc(cx4, in s, low) : low) & 0x1F);
                s.A = SetNz(ref s, (uint)(SignExtend24(s.A) >> sar));
                break;
            case 0x34: case 0x35:
                int ror = (int)(((grp & 1) == 0 ? ReadSrc(cx4, in s, low) : low) & 0x1F) % 24;
                uint v = s.A & 0xFFFFFF;
                s.A = SetNz(ref s, ror == 0 ? v : (v >> ror) | (v << (24 - ror)));
                break;
            case 0x36: case 0x37:
                int shl = (int)(((grp & 1) == 0 ? ReadSrc(cx4, in s, low) : low) & 0x1F);
                s.A = SetNz(ref s, (s.A & 0xFFFFFF) << shl);
                break;
            case 0x38:
                if (mod == 0)
                    WriteDest(cx4, ref s, (byte)(low & 0x7F), s.A);
                else if (mod == 1)
                    WriteDest(cx4, ref s, (byte)(low & 0x7F), s.ExtData);
                break;
            case 0x3A: StoreRamByte(cx4, in s, mod, (int)(s.A & 0x0FFF)); break;
            case 0x3B: StoreRamByte(cx4, in s, mod, (int)((s.RamPtr + low) & 0x0FFF)); break;
            case 0x3C:
                int rIdx = low & 0x0F;
                uint prev = cx4.Regs[rIdx] & 0xFFFFFF;
                cx4.Regs[rIdx] = s.A & 0xFFFFFF;
                s.A = prev;
                break;
            case 0x3E: s.A = 0; s.Zero = true; s.Negative = false; break;
            case 0x3F: s.Running = false; break;
        }
    }

    private static void Jump(ref Cx4State s, int mod, byte low, bool cond)
    {
        if (!cond)
            return;

        if ((mod & 2) != 0)
            s.CurrentPage = s.ProgramPage;

        s.Pc = low;
    }

    private static void Call(SnesCx4 cx4, ref Cx4State s, int mod, byte low, bool cond)
    {
        if (!cond)
            return;

        cx4.PushCall();
        Jump(ref s, mod, low, true);
    }

    private static void ExecSkip(ref Cx4State s, int mod, byte low)
    {
        bool flag = mod switch
        {
            0 => s.Overflow,
            1 => s.Carry,
            2 => s.Zero,
            _ => s.Negative,
        };

        if (flag == ((low & 1) != 0))
            s.Pc++;
    }

    private static void ExecSignExtend(ref Cx4State s, int mod)
    {
        if (mod == 1)
            s.A = (s.A & 0x80) != 0 ? (s.A | 0xFFFF00) : (s.A & 0xFF);
        else if (mod == 2)
            s.A = (s.A & 0x8000) != 0 ? (s.A | 0xFF0000) : (s.A & 0xFFFF);

        s.A = SetNz(ref s, s.A);
    }

    private static void ExecMoveDest(SnesCx4 cx4, ref Cx4State s, int mod, uint val, byte low, bool isReg)
    {
        switch (mod)
        {
            case 0: s.A = val & 0xFFFFFF; break;
            case 1: s.ExtData = val & 0xFFFFFF; break;
            case 2: s.ExtPtr = val & 0xFFFFFF; break;
            case 3: s.ProgramPage = (ushort)((isReg ? cx4.Regs[low & 0x0F] : val) & 0x7FFF); break;
        }
    }

    private static void SetProgramPage(ref Cx4State s, int mod, uint val)
    {
        if ((mod & 1) == 0)
            s.ProgramPage = (ushort)((s.ProgramPage & 0x7F00u) | (val & 0xFFu));
        else s.ProgramPage = (ushort)((s.ProgramPage & 0x00FFu) | ((val & 0x7Fu) << 8));
    }

    private static void LoadRamByte(SnesCx4 cx4, ref Cx4State s, int mod, int addr)
    {
        byte val = (uint)addr < 0xC00u ? cx4.Ram[addr] : (byte)0;
        int shift = mod * 8;

        if (mod < 3)
            s.RamData = (s.RamData & ~(0xFFu << shift)) | ((uint)val << shift);
    }

    private static void StoreRamByte(SnesCx4 cx4, in Cx4State s, int mod, int addr)
    {
        if ((uint)addr >= 0xC00u || mod >= 3)
            return;

        cx4.Ram[addr] = (byte)(s.RamData >> (mod * 8));
    }

    private static uint ReadSrc(SnesCx4 cx4, in Cx4State s, byte low)
    {
        low &= 0x7F;

        if (low is >= 0x50 and <= 0x5F)
            return constants[low - 0x50];

        if (low is >= 0x60 and <= 0x6F)
            return cx4.Regs[low - 0x60] & 0xFFFFFF;

        return low switch
        {
            0x00 => s.A,
            0x01 => s.MulHigh,
            0x02 => s.MulLow,
            0x03 => s.ExtData,
            0x08 => s.RomData,
            0x0C => s.RamData,
            0x13 => s.ExtPtr,
            0x1C => s.RamPtr,
            0x2E => cx4.ReadLoRomByte(s.ExtPtr),
            _ => 0,
        };
    }

    private static void WriteDest(SnesCx4 cx4, ref Cx4State s, byte low, uint val)
    {
        val &= 0xFFFFFF;

        if (low is >= 0x60 and <= 0x6F)
        {
            cx4.Regs[low - 0x60] = val;
            return;
        }

        switch (low)
        {
            case 0x00: s.A = val; break;
            case 0x01: s.MulHigh = val; break;
            case 0x02: s.MulLow = val; break;
            case 0x03: s.ExtData = val; break;
            case 0x08: s.RomData = val; break;
            case 0x0C: s.RamData = val; break;
            case 0x13: s.ExtPtr = val; break;
            case 0x1C: s.RamPtr = val; break;
        }
    }

    private static uint ShiftA(uint a, int mod) => mod switch
    {
        1 => (a << 1) & 0xFFFFFF,
        2 => (a << 8) & 0xFFFFFF,
        3 => (a << 16) & 0xFFFFFF,
        _ => a & 0xFFFFFF,
    };

    private static uint Add(ref Cx4State s, uint a, uint b)
    {
        uint sum = (a & 0xFFFFFF) + (b & 0xFFFFFF);
        uint res = sum & 0xFFFFFF;
        s.Carry = sum > 0xFFFFFF;
        s.Overflow = ((~(a ^ b) & (a ^ res)) & 0x800000) != 0;
        return SetNz(ref s, res);
    }

    private static uint Sub(ref Cx4State s, uint a, uint b)
    {
        int diff = (int)(a & 0xFFFFFF) - (int)(b & 0xFFFFFF);
        uint res = (uint)diff & 0xFFFFFF;
        s.Carry = diff >= 0;
        s.Overflow = (((a ^ b) & (a ^ res)) & 0x800000) != 0;
        return SetNz(ref s, res);
    }

    private static void Compare(ref Cx4State s, uint a, uint b) => Sub(ref s, a, b);

    private static uint SetNz(ref Cx4State s, uint value)
    {
        uint v = value & 0xFFFFFF;
        s.Zero = v == 0;
        s.Negative = (v & 0x800000) != 0;
        return v;
    }

    private static int SignExtend24(uint v) => (v & 0x800000) != 0 ? (int)(v | 0xFF000000u) : (int)(v & 0xFFFFFF);
}
