namespace SuperRombadil;

public static class Spc700Alu
{
    public static byte ApplyBinary(ref Spc700State s, int op, byte a, byte b) => op switch
    {
        0 => s.SetNz((byte)(a | b)),
        1 => s.SetNz((byte)(a & b)),
        2 => s.SetNz((byte)(a ^ b)),
        3 => Compare(ref s, a, b),
        4 => Adc(ref s, a, b),
        _ => Sbc(ref s, a, b),
    };

    public static byte Compare(ref Spc700State s, byte a, byte b)
    {
        int diff = a - b;
        s.SetFlag(Spc700State.FlagC, diff >= 0);
        s.SetNz((byte)diff);
        return a;
    }

    public static byte Adc(ref Spc700State s, byte a, byte b)
    {
        int c = s.Flag(Spc700State.FlagC) ? 1 : 0;
        int sum = a + b + c;
        byte res = (byte)sum;
        s.SetFlag(Spc700State.FlagC, sum > 0xFF);
        s.SetFlag(Spc700State.FlagH, ((a & 0x0F) + (b & 0x0F) + c) > 0x0F);
        s.SetFlag(Spc700State.FlagV, (~(a ^ b) & (a ^ res) & 0x80) != 0);
        return s.SetNz(res);
    }

    public static byte Sbc(ref Spc700State s, byte a, byte b)
    {
        int borrow = s.Flag(Spc700State.FlagC) ? 0 : 1;
        int diff = a - b - borrow;
        byte res = (byte)diff;
        s.SetFlag(Spc700State.FlagC, diff >= 0);
        s.SetFlag(Spc700State.FlagH, ((a & 0x0F) - (b & 0x0F) - borrow) >= 0);
        s.SetFlag(Spc700State.FlagV, ((a ^ b) & (a ^ res) & 0x80) != 0);
        return s.SetNz(res);
    }

    public static byte ApplyRmw(ref Spc700State s, int op, byte value) => op switch
    {
        0 => Asl(ref s, value),
        1 => Rol(ref s, value),
        2 => Lsr(ref s, value),
        3 => Ror(ref s, value),
        4 => s.SetNz((byte)(value - 1)),
        _ => s.SetNz((byte)(value + 1)),
    };

    public static byte Asl(ref Spc700State s, byte value)
    {
        s.SetFlag(Spc700State.FlagC, (value & 0x80) != 0);
        return s.SetNz((byte)(value << 1));
    }

    public static byte Lsr(ref Spc700State s, byte value)
    {
        s.SetFlag(Spc700State.FlagC, (value & 0x01) != 0);
        return s.SetNz((byte)(value >> 1));
    }

    public static byte Rol(ref Spc700State s, byte value)
    {
        int c = s.Flag(Spc700State.FlagC) ? 1 : 0;
        s.SetFlag(Spc700State.FlagC, (value & 0x80) != 0);
        return s.SetNz((byte)((value << 1) | c));
    }

    public static byte Ror(ref Spc700State s, byte value)
    {
        int c = s.Flag(Spc700State.FlagC) ? 0x80 : 0;
        s.SetFlag(Spc700State.FlagC, (value & 0x01) != 0);
        return s.SetNz((byte)((value >> 1) | c));
    }

    public static void AddW(ref Spc700State s, ushort operand)
    {
        ushort ya = s.Ya;
        int low = (ya & 0xFF) + (operand & 0xFF);
        int carry = low >> 8;
        int highA = ya >> 8;
        int highB = operand >> 8;
        int high = highA + highB + carry;
        ushort res = (ushort)((low & 0xFF) | ((high & 0xFF) << 8));
        s.SetFlag(Spc700State.FlagC, high > 0xFF);
        s.SetFlag(Spc700State.FlagH, ((highA & 0x0F) + (highB & 0x0F) + carry) > 0x0F);
        s.SetFlag(Spc700State.FlagV, (~(highA ^ highB) & (highA ^ (high & 0xFF)) & 0x80) != 0);
        s.Ya = s.SetNz16(res);
    }

    public static void SubW(ref Spc700State s, ushort operand)
    {
        ushort ya = s.Ya;
        int low = (ya & 0xFF) - (operand & 0xFF);
        int borrow = low < 0 ? 1 : 0;
        int highA = ya >> 8;
        int highB = operand >> 8;
        int high = highA - highB - borrow;
        ushort res = (ushort)((low & 0xFF) | ((high & 0xFF) << 8));
        s.SetFlag(Spc700State.FlagC, high >= 0);
        s.SetFlag(Spc700State.FlagH, ((highA & 0x0F) - (highB & 0x0F) - borrow) >= 0);
        s.SetFlag(Spc700State.FlagV, ((highA ^ highB) & (highA ^ (high & 0xFF)) & 0x80) != 0);
        s.Ya = s.SetNz16(res);
    }

    public static void CmpW(ref Spc700State s, ushort operand)
    {
        int diff = s.Ya - operand;
        s.SetFlag(Spc700State.FlagC, diff >= 0);
        s.SetNz16((ushort)diff);
    }

    public static void Mul(ref Spc700State s)
    {
        ushort product = (ushort)(s.Y * s.A);
        s.Ya = product;
        s.SetNz(s.Y);
    }

    public static void Div(ref Spc700State s)
    {
        s.SetFlag(Spc700State.FlagH, (s.Y & 0x0F) >= (s.X & 0x0F));
        s.SetFlag(Spc700State.FlagV, s.Y >= s.X);
        int ya = s.Ya;

        if (s.Y < (s.X << 1))
        {
            s.A = (byte)(ya / s.X);
            s.Y = (byte)(ya % s.X);
        }
        else
        {
            int denom = 256 - s.X;
            int num = ya - (s.X << 9);
            s.A = (byte)(255 - (num / denom));
            s.Y = (byte)(s.X + (num % denom));
        }

        s.SetNz(s.A);
    }

    public static void Daa(ref Spc700State s)
    {
        if (s.Flag(Spc700State.FlagC) || s.A > 0x99)
        {
            s.A += 0x60;
            s.SetFlag(Spc700State.FlagC, true);
        }

        if (s.Flag(Spc700State.FlagH) || (s.A & 0x0F) > 0x09)
            s.A += 0x06;

        s.SetNz(s.A);
    }

    public static void Das(ref Spc700State s)
    {
        if (!s.Flag(Spc700State.FlagC) || s.A > 0x99)
        {
            s.A -= 0x60;
            s.SetFlag(Spc700State.FlagC, false);
        }

        if (!s.Flag(Spc700State.FlagH) || (s.A & 0x0F) > 0x09)
            s.A -= 0x06;

        s.SetNz(s.A);
    }
}
