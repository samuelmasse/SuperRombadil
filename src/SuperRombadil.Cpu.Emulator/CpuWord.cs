namespace SuperRombadil.Cpu.Emulator;

public struct CpuWord(ushort value)
{
    public static implicit operator ushort(CpuWord w) => w.Value;
    public static implicit operator CpuWord(ushort value) => new(value);

    public ushort Value = value;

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
}
