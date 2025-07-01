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

    internal void SetZN(ushort value)
    {
        s.Zero = value == 0;
        s.Negative = HighBitSet(value);
    }

    internal ushort AddWithCarry(ushort value)
    {
        int carry = s.Carry ? 1 : 0;
        int sum = s.AC + value + carry;
        ushort res = Cast(sum);
        s.Carry = sum > AccMax;
        s.Overflow = HighBitSet((~(s.AC ^ value) & (s.AC ^ res)));
        return res;
    }

    internal ushort SubWithBorrow(ushort value) => AddWithCarry((ushort)(value ^ AccMax));

    private ushort Cast(int value) => s.AccumulatorWidth ? (byte)value : (ushort)value;
    private bool HighBitSet(int value) => (value & HighBit) != 0;

    private int AccMax => s.AccumulatorWidth ? 0xFF : 0xFFFF;
    private int HighBit => s.AccumulatorWidth ? 0b1000_0000 : 0b1000_0000_0000_0000;
}
