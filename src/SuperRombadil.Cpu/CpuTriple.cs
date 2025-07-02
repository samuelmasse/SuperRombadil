namespace SuperRombadil.Cpu;

public struct CpuTriple
{
    public static implicit operator uint(CpuTriple t) => t.Value;
    public static implicit operator CpuTriple(uint value) => new(value & 0xFFFFFF);
    public static implicit operator CpuTriple((byte, ushort) t) => new(t.Item1, t.Item2);
    public static implicit operator CpuTriple((byte, byte, byte) t) => new(t.Item1, t.Item2, t.Item3);

    public uint Value;

    public CpuTriple(uint value)
    {
        Value = value & 0xFFFFFF;
    }

    public CpuTriple(byte high, byte middle, byte low)
    {
        High = high;
        Middle = middle;
        Low = low;
    }

    public CpuTriple(byte high, CpuWord word)
    {
        High = high;
        Middle = word.High;
        Low = word.Low;
    }

    public byte Low
    {
        readonly get => (byte)(Value & 0xFF);
        set => Value = (Value & 0xFFFF00) | value;
    }

    public byte Middle
    {
        readonly get => (byte)((Value >> 8) & 0xFF);
        set => Value = (Value & 0xFF00FF) | ((uint)value << 8);
    }

    public byte High
    {
        readonly get => (byte)((Value >> 16) & 0xFF);
        set => Value = (Value & 0x00FFFF) | ((uint)value << 16);
    }

    public CpuWord Word
    {
        readonly get => (CpuWord)(Middle, Low);
        set
        {
            Middle = value.High;
            Low = value.Low;
        }
    }

    public readonly override string ToString() => Value.ToString();
}
