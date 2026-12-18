namespace SuperRombadil;

public static class Spc700MemOps
{
    public static void ExecMovBlock(Spc700 cpu, ref Spc700State s, byte op)
    {
        switch (op)
        {
            case 0xC4: WriteWithDummyRead(cpu, cpu.Dp(cpu.Fetch()), s.A); break;
            case 0xC5: WriteWithDummyRead(cpu, cpu.FetchWord(), s.A); break;
            case 0xC6: cpu.Idle(); WriteWithDummyRead(cpu, cpu.Dp(s.X), s.A); break;
            case 0xC7: WriteWithDummyRead(cpu, ReadIndX(cpu, s.X), s.A); break;
            case 0xC8: Spc700Alu.Compare(ref s, s.X, cpu.Fetch()); break;
            case 0xC9: WriteWithDummyRead(cpu, cpu.FetchWord(), s.X); break;
            case 0xD4: byte d4 = cpu.Fetch(); cpu.Idle(); WriteWithDummyRead(cpu, cpu.Dp((byte)(d4 + s.X)), s.A); break;
            case 0xD5: ushort a5 = cpu.FetchWord(); cpu.Idle(); WriteWithDummyRead(cpu, (ushort)(a5 + s.X), s.A); break;
            case 0xD6: ushort a6 = cpu.FetchWord(); cpu.Idle(); WriteWithDummyRead(cpu, (ushort)(a6 + s.Y), s.A); break;
            case 0xD7: WriteWithDummyRead(cpu, ReadIndY(cpu, s.Y), s.A); break;
            case 0xD8: WriteWithDummyRead(cpu, cpu.Dp(cpu.Fetch()), s.X); break;
            case 0xD9: byte d9 = cpu.Fetch(); cpu.Idle(); WriteWithDummyRead(cpu, cpu.Dp((byte)(d9 + s.Y)), s.X); break;
            case 0xE4: s.A = s.SetNz(cpu.Read(cpu.Dp(cpu.Fetch()))); break;
            case 0xE5: s.A = s.SetNz(cpu.Read(cpu.FetchWord())); break;
            case 0xE6: cpu.Idle(); s.A = s.SetNz(cpu.Read(cpu.Dp(s.X))); break;
            case 0xE7: s.A = s.SetNz(cpu.Read(ReadIndX(cpu, s.X))); break;
            case 0xE8: s.A = s.SetNz(cpu.Fetch()); break;
            case 0xE9: s.X = s.SetNz(cpu.Read(cpu.FetchWord())); break;
            case 0xF4: byte f4 = cpu.Fetch(); cpu.Idle(); s.A = s.SetNz(cpu.Read(cpu.Dp((byte)(f4 + s.X)))); break;
            case 0xF5: ushort f5 = cpu.FetchWord(); cpu.Idle(); s.A = s.SetNz(cpu.Read((ushort)(f5 + s.X))); break;
            case 0xF6: ushort f6 = cpu.FetchWord(); cpu.Idle(); s.A = s.SetNz(cpu.Read((ushort)(f6 + s.Y))); break;
            case 0xF7: s.A = s.SetNz(cpu.Read(ReadIndY(cpu, s.Y))); break;
            case 0xF8: s.X = s.SetNz(cpu.Read(cpu.Dp(cpu.Fetch()))); break;
            default: byte f9 = cpu.Fetch(); cpu.Idle(); s.X = s.SetNz(cpu.Read(cpu.Dp((byte)(f9 + s.Y)))); break;
        }
    }

    public static void ExecIncDecW(Spc700 cpu, ref Spc700State s, int delta)
    {
        byte dp = cpu.Fetch();
        ushort loAddr = cpu.Dp(dp);
        ushort hiAddr = cpu.Dp((byte)(dp + 1));
        int lo = cpu.Read(loAddr) + delta;
        cpu.Write(loAddr, (byte)lo);
        int hi = cpu.Read(hiAddr) + (lo >> 8);
        cpu.Write(hiAddr, (byte)hi);
        s.SetNz16((ushort)((lo & 0xFF) | ((hi & 0xFF) << 8)));
    }

    public static void ExecMemBit(Spc700 cpu, ref Spc700State s, byte op)
    {
        ushort raw = cpu.FetchWord();
        ushort addr = (ushort)(raw & 0x1FFF);
        int bit = raw >> 13;
        byte val = cpu.Read(addr);
        bool bitVal = ((val >> bit) & 1) != 0;

        switch (op)
        {
            case 0x0A: cpu.Idle(); s.SetFlag(Spc700State.FlagC, s.Flag(Spc700State.FlagC) || bitVal); break;
            case 0x2A: cpu.Idle(); s.SetFlag(Spc700State.FlagC, s.Flag(Spc700State.FlagC) || !bitVal); break;
            case 0x4A: s.SetFlag(Spc700State.FlagC, s.Flag(Spc700State.FlagC) && bitVal); break;
            case 0x6A: s.SetFlag(Spc700State.FlagC, s.Flag(Spc700State.FlagC) && !bitVal); break;
            case 0x8A: cpu.Idle(); s.SetFlag(Spc700State.FlagC, s.Flag(Spc700State.FlagC) ^ bitVal); break;
            case 0xAA: s.SetFlag(Spc700State.FlagC, bitVal); break;
            case 0xCA:
                cpu.Idle();
                byte mask = (byte)(1 << bit);
                cpu.Write(addr, s.Flag(Spc700State.FlagC) ? (byte)(val | mask) : (byte)(val & ~mask));
                break;
            default:
                cpu.Write(addr, (byte)(val ^ (1 << bit)));
                break;
        }
    }

    public static ushort ReadIndX(Spc700 cpu, byte x)
    {
        byte dp = cpu.Fetch();
        cpu.Idle();
        return cpu.ReadDpWord((byte)(dp + x));
    }

    public static ushort ReadIndY(Spc700 cpu, byte y)
    {
        ushort ptr = cpu.ReadDpWord(cpu.Fetch());
        cpu.Idle();
        return (ushort)(ptr + y);
    }

    public static void WriteWithDummyRead(Spc700 cpu, ushort addr, byte value)
    {
        cpu.Read(addr);
        cpu.Write(addr, value);
    }
}
