namespace SuperRombadil.Cpu;

public static class CpuAddressingModeSize
{
    public static int Get(CpuAddressingMode mode) => mode switch
    {
        CpuAddressingMode.Long or
        CpuAddressingMode.LongX => 3,

        CpuAddressingMode.Absolute or
        CpuAddressingMode.AbsoluteX or
        CpuAddressingMode.AbsoluteY or
        CpuAddressingMode.AbsoluteIndirect or
        CpuAddressingMode.AbsoluteIndirectLong or
        CpuAddressingMode.AbsoluteIndirectX or
        CpuAddressingMode.Immediate16 or
        CpuAddressingMode.Relative16 or
        CpuAddressingMode.SourceDestination => 2,

        CpuAddressingMode.Direct or
        CpuAddressingMode.DirectX or
        CpuAddressingMode.DirectY or
        CpuAddressingMode.DirectIndirect or
        CpuAddressingMode.DirectIndirectLong or
        CpuAddressingMode.DirectIndirectX or
        CpuAddressingMode.DirectIndirectY or
        CpuAddressingMode.DirectIndirectLongY or
        CpuAddressingMode.Immediate8 or
        CpuAddressingMode.Relative8 or
        CpuAddressingMode.StackRelative or
        CpuAddressingMode.StackRelativeIndirectY => 1,

        CpuAddressingMode.Accumulator or
        CpuAddressingMode.Implied => 0,

        _ => throw new NotImplementedException(),
    };
}
