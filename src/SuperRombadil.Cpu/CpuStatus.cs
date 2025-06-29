namespace SuperRombadil.Cpu;

[Flags]
public enum CpuStatus
{
    Carry = 1 << 0,
    Zero = 1 << 1,
    Interrupt = 1 << 2,
    Decimal = 1 << 3,
    IndexWidthOrBreak = 1 << 4,
    AccumulatorWidth = 1 << 5,
    Overflow = 1 << 6,
    Negative = 1 << 7
}
