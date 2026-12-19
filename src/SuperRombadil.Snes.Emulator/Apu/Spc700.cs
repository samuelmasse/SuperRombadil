namespace SuperRombadil;

public class Spc700(SnesApu apu)
{
    private Spc700State state;

    public ref Spc700State State => ref state;

    public void Reset()
    {
        state = new() { Sp = 0xEF };
        byte low = apu.SpcPeek(0xFFFE);
        byte high = apu.SpcPeek(0xFFFF);
        state.Pc = (ushort)(low | (high << 8));
    }

    public void SaveState(BinaryWriter w) => state.SaveState(w);

    public void LoadState(BinaryReader r) => state.LoadState(r);

    public void Step()
    {
        if (state.Halted)
        {
            Idle();
            Idle();
            return;
        }

        byte op = Fetch();
        Spc700Ops.Execute(this, ref state, op);
    }

    public void Idle() => apu.SpcIdle();

    public void Idle(int count)
    {
        for (int i = 0; i < count; i++)
            apu.SpcIdle();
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

    public ushort ReadDpWordIdle(byte dp)
    {
        ushort page = state.DirectPage;
        byte low = Read((ushort)(page | dp));
        Idle();
        byte high = Read((ushort)(page | (byte)(dp + 1)));
        return (ushort)(low | (high << 8));
    }

    public void WriteDpWord(byte dp, ushort value)
    {
        ushort page = state.DirectPage;
        Read((ushort)(page | dp));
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

    public void Branch(bool condition)
    {
        sbyte rel = (sbyte)Fetch();

        if (!condition)
            return;

        Idle(2);
        state.Pc = (ushort)(state.Pc + rel);
    }
}
