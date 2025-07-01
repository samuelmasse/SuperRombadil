namespace SuperRombadil.Cpu;

public struct CpuWord
{
    public static implicit operator ushort(CpuWord w) => w.Value;
    public static implicit operator CpuWord(ushort value) => new(value);
    public static implicit operator CpuWord((byte, byte) t) => new(t.Item1, t.Item2);

    public ushort Value;

    public CpuWord(ushort value)
    {
        Value = value;
    }

    public CpuWord(byte high, byte low)
    {
        High = high;
        Low = low;
    }

    public byte Low
    {
        readonly get => (byte)(Value & 0xFF);
        set => Value = (ushort)((Value & 0xFF00) | value);
    }

    public byte High
    {
        readonly get => (byte)(Value >> 8);
        set => Value = (ushort)((Value & 0x00FF) | (value << 8));
    }

    public readonly override string ToString() => Value.ToString();
}
