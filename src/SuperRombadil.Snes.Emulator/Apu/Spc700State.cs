namespace SuperRombadil;

public struct Spc700State
{
    public const byte FlagC = 0b0000_0001;
    public const byte FlagZ = 0b0000_0010;
    public const byte FlagI = 0b0000_0100;
    public const byte FlagH = 0b0000_1000;
    public const byte FlagB = 0b0001_0000;
    public const byte FlagP = 0b0010_0000;
    public const byte FlagV = 0b0100_0000;
    public const byte FlagN = 0b1000_0000;

    public byte A;
    public byte X;
    public byte Y;
    public byte Sp;
    public byte Psw;
    public ushort Pc;
    public bool Halted;

    public readonly ushort DirectPage => (Psw & FlagP) != 0 ? (ushort)0x0100 : (ushort)0x0000;

    public ushort Ya
    {
        readonly get => (ushort)(A | (Y << 8));
        set
        {
            A = (byte)value;
            Y = (byte)(value >> 8);
        }
    }

    public readonly bool Flag(byte mask) => (Psw & mask) != 0;

    public void SetFlag(byte mask, bool value)
    {
        if (value)
            Psw |= mask;
        else Psw &= (byte)~mask;
    }

    public byte SetNz(byte value)
    {
        SetFlag(FlagZ, value == 0);
        SetFlag(FlagN, (value & 0x80) != 0);
        return value;
    }

    public ushort SetNz16(ushort value)
    {
        SetFlag(FlagZ, value == 0);
        SetFlag(FlagN, (value & 0x8000) != 0);
        return value;
    }

    public readonly void SaveState(BinaryWriter w)
    {
        w.Write(A);
        w.Write(X);
        w.Write(Y);
        w.Write(Sp);
        w.Write(Psw);
        w.Write(Pc);
        w.Write(Halted);
    }

    public void LoadState(BinaryReader r)
    {
        A = r.ReadByte();
        X = r.ReadByte();
        Y = r.ReadByte();
        Sp = r.ReadByte();
        Psw = r.ReadByte();
        Pc = r.ReadUInt16();
        Halted = r.ReadBoolean();
    }
}
