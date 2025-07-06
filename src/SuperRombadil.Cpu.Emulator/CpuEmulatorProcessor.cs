namespace SuperRombadil.Cpu.Emulator;

internal readonly struct CpuEmulatorProcessor(CpuEmulatorState s, CpuEmulatorBus b)
{
    internal ushort AC
    {
        get => s.AC;
        set
        {
            s.AC = value;
            SetZN(value);
        }
    }

    internal ushort X
    {
        get => s.X;
        set
        {
            s.X = value;
            SetZN(value, s.IndexWidth);
        }
    }

    internal ushort Y
    {
        get => s.Y;
        set
        {
            s.Y = value;
            SetZN(value, s.IndexWidth);
        }
    }

    internal void SetZN(ushort value, bool width)
    {
        s.Zero = Cast(value, width) == 0;
        s.Negative = HighBitSet(value, width);
    }

    internal void SetZN(ushort value) => SetZN(value, s.AccumulatorWidth);

    internal void Compare(ushort a, ushort b)
    {
        s.Carry = a >= b;
        s.Zero = a == b;
        s.Negative = HighBitSet(Cast(a - b));
    }

    internal ushort AddWithCarry(ushort value)
    {
        int carry = s.Carry ? 1 : 0;
        int sum = s.AC + value + carry;
        ushort res = Cast(sum);
        s.Carry = sum > AccMax;
        s.Overflow = HighBitSet(~(s.AC ^ value) & (s.AC ^ res));
        return res;
    }

    internal ushort SubWithBorrow(ushort value) => AddWithCarry((ushort)(value ^ AccMax));

    internal ushort ShiftLeft(ushort value)
    {
        ushort res = Cast(value << 1);
        s.Carry = HighBitSet(value);
        SetZN(res);
        return res;
    }

    internal ushort ShiftRight(ushort value)
    {
        ushort res = Cast(value >> 1);
        s.Carry = LowBitSet(value);
        SetZN(res);
        return res;
    }

    internal ushort RotateLeft(ushort value)
    {
        int carry = s.Carry ? 1 : 0;
        ushort res = Cast((value << 1) | carry);
        s.Carry = HighBitSet(value);
        SetZN(res);
        return res;
    }

    internal ushort RotateRight(ushort value)
    {
        int carry = s.Carry ? HighBit() : 0;
        ushort res = Cast((value >> 1) | carry);
        s.Carry = LowBitSet(value);
        SetZN(res);
        return res;
    }

    internal void PushByte(byte value, bool old)
    {
        b[Stack(0, old)] = value;
        s.S = Cast(s.S - 1, s.Emulation);
    }

    internal void PushWord(CpuWord value, bool old)
    {
        b[Stack(0, old)] = value.High;
        b[Stack(-1, old)] = value.Low;
        s.S = Cast(s.S - 2, s.Emulation);
    }

    internal void PushTriple(CpuTriple value, bool old)
    {
        b[Stack(0, old)] = value.High;
        b[Stack(-1, old)] = value.Middle;
        b[Stack(-2, old)] = value.Low;
        s.S = Cast(s.S - 3, s.Emulation);
    }

    internal byte Pull(bool old)
    {
        byte low = b[Stack(1, old)];
        s.S = Cast(s.S + 1, s.Emulation);
        return low;
    }

    internal CpuWord PullWord(bool old)
    {
        byte low = b[Stack(1, old)];
        byte high = b[Stack(2, old)];
        s.S = Cast(s.S + 2, s.Emulation);
        return (high, low);
    }

    internal CpuTriple PullTriple(bool old)
    {
        byte low = b[Stack(1, old)];
        byte mid = b[Stack(2, old)];
        byte high = b[Stack(3, old)];
        s.S = Cast(s.S + 3, s.Emulation);
        return (high, mid, low);
    }

    internal ushort Stack(int offset, bool old) => s.Emulation && old ? (CpuWord)(1, (byte)(s.SL + offset)) : (ushort)(s.S + offset);

    internal void Branch(bool condition)
    {
        sbyte offset = (sbyte)b[(s.K, (ushort)(s.PC - 1))];
        if (!condition)
            return;

        s.PC = (ushort)(s.PC + offset);
    }

    internal ushort Cast(int value, bool width) => width ? (byte)value : (ushort)value;
    internal ushort Cast(int value) => Cast(value, s.AccumulatorWidth);
    internal bool HighBitSet(int value, bool width) => (value & HighBit(width)) != 0;
    internal bool HighBitSet(int value) => HighBitSet(value, s.AccumulatorWidth);
    internal bool LowBitSet(int value) => (value & 1) != 0;

    internal int AccMax => s.AccumulatorWidth ? 0xFF : 0xFFFF;
    internal int HighBit(bool width) => width ? 0b1000_0000 : 0b1000_0000_0000_0000;
    internal int HighBit() => HighBit(s.AccumulatorWidth);

    internal ushort AddWithCarryDecimal(ushort value)
    {
        int c = s.Carry ? 1 : 0;
        int a = s.AC;

        int n0 = (a & 0x0F) + (value & 0x0F) + c;
        int t0 = n0 > 0x09 ? n0 + 0x06 : n0;

        int n1 = (a & 0xF0) + (value & 0xF0) + (t0 > 0x0F ? 0x10 : 0);
        int t1 = n1 + (t0 & 0x0F);

        int sum = t1;

        if (s.AccumulatorWidth)
        {
            s.Overflow = HighBitSet(~(a ^ value) & (a ^ sum));

            if (sum > 0x9F)
                sum += 0x60;
        }
        else
        {
            int t1b = t1 > 0x9F ? t1 + 0x60 : t1;

            int n2 = (a & 0xF00) + (value & 0xF00) + (t1b > 0xFF ? 0x100 : 0);
            int t2 = n2 + (t1b & 0xFF);
            int t2b = t2 > 0x9FF ? t2 + 0x600 : t2;

            int n3 = (a & 0xF000) + (value & 0xF000) + (t2b > 0xFFF ? 0x1000 : 0);
            int t3 = n3 + (t2b & 0x0FFF);

            sum = t3;

            s.Overflow = HighBitSet(~(a ^ value) & (a ^ sum));

            if (sum > 0x9FFF)
                sum += 0x6000;
        }

        s.Carry = sum > AccMax;
        return Cast(sum);
    }

    internal ushort SubWithBorrowDecimal(ushort v)
    {
        int c = s.Carry ? 1 : 0;
        int a = s.AC;
        int value = ~v;

        int n0 = (a & 0x0F) + (value & 0x0F) + c;
        int t0 = n0 <= 0x0F ? n0 - 0x06 : n0;

        int n1 = (a & 0xF0) + (value & 0xF0) + (t0 > 0x0F ? 0x10 : 0);
        int t1 = n1 + (t0 & 0x0F);

        int sum = t1;

        if (s.AccumulatorWidth)
        {
            s.Overflow = HighBitSet(~(a ^ value) & (a ^ sum));

            if (sum <= 0xFF)
                sum -= 0x60;
        }
        else
        {
            int t1b = t1 <= 0xFF ? t1 - 0x60 : t1;

            int n2 = (a & 0xF00) + (value & 0xF00) + (t1b > 0xFF ? 0x100 : 0);
            int t2 = n2 + (t1b & 0xFF);
            int t2b = t2 <= 0xFFF ? t2 - 0x600 : t2;

            int n3 = (a & 0xF000) + (value & 0xF000) + (t2b > 0xFFF ? 0x1000 : 0);
            int t3 = n3 + (t2b & 0x0FFF);

            sum = t3;

            s.Overflow = HighBitSet(~(a ^ value) & (a ^ sum));

            if (sum <= 0xFFFF)
                sum -= 0x6000;
        }

        s.Carry = sum > AccMax;
        return Cast(sum);
    }

}
