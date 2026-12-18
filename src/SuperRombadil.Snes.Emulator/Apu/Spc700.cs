namespace SuperRombadil;

public class Spc700(SnesApu apu)
{
    private Spc700State state;

    public ref Spc700State State => ref state;

    public void Reset()
    {
        state = new() { Sp = 0xEF };
        state.Pc = ReadWord(0xFFFE);
    }

    public int Step()
    {
        if (state.Halted)
            return 2;

        byte op = Fetch();
        return Spc700Ops.Execute(this, ref state, op);
    }

    public byte Read(ushort addr) => apu.SpcRead(addr);

    public void Write(ushort addr, byte value) => apu.SpcWrite(addr, value);

    public byte Fetch() => Read(state.Pc++);

    public ushort FetchWord()
    {
        byte low = Fetch();
        byte high = Fetch();
        return (ushort)(low | (high << 8));
    }

    public ushort ReadWord(ushort addr)
    {
        byte low = Read(addr);
        byte high = Read((ushort)(addr + 1));
        return (ushort)(low | (high << 8));
    }

    public ushort ReadDpWord(byte dp)
    {
        ushort page = state.DirectPage;
        byte low = Read((ushort)(page | dp));
        byte high = Read((ushort)(page | (byte)(dp + 1)));
        return (ushort)(low | (high << 8));
    }

    public void WriteDpWord(byte dp, ushort value)
    {
        ushort page = state.DirectPage;
        Write((ushort)(page | dp), (byte)value);
        Write((ushort)(page | (byte)(dp + 1)), (byte)(value >> 8));
    }

    public ushort Dp(byte offset) => (ushort)(state.DirectPage | offset);

    public void Push(byte value) => Write((ushort)(0x0100 | state.Sp--), value);

    public byte Pull() => Read((ushort)(0x0100 | ++state.Sp));

    public void PushWord(ushort value)
    {
        Push((byte)(value >> 8));
        Push((byte)value);
    }

    public ushort PullWord()
    {
        byte low = Pull();
        byte high = Pull();
        return (ushort)(low | (high << 8));
    }

    public int Branch(bool condition, int baseCycles)
    {
        sbyte rel = (sbyte)Fetch();

        if (!condition)
            return baseCycles;

        state.Pc = (ushort)(state.Pc + rel);
        return baseCycles + 2;
    }
}
