namespace SuperRombadil.Cpu;

public static class CpuAddressingModeSize
{
    public static int Get(CpuAddressingMode mode) => mode switch
    {
        CpuAddressingMode.Long or
        CpuAddressingMode.LongX => 4,

        CpuAddressingMode.Absolute or
        CpuAddressingMode.AbsoluteJump or
        CpuAddressingMode.AbsoluteX or
        CpuAddressingMode.AbsoluteY or
        CpuAddressingMode.AbsoluteIndirect or
        CpuAddressingMode.AbsoluteIndirectLong or
        CpuAddressingMode.AbsoluteIndirectX or
        CpuAddressingMode.Immediate or
        CpuAddressingMode.Relative16 or
        CpuAddressingMode.SourceDestination => 3,

        CpuAddressingMode.Direct or
        CpuAddressingMode.DirectX or
        CpuAddressingMode.DirectY or
        CpuAddressingMode.DirectIndirect or
        CpuAddressingMode.DirectIndirectLong or
        CpuAddressingMode.DirectIndirectX or
        CpuAddressingMode.DirectIndirectY or
        CpuAddressingMode.DirectIndirectLongY or
        CpuAddressingMode.Relative8 or
        CpuAddressingMode.StackRelative or
        CpuAddressingMode.StackRelativeIndirectY or
        CpuAddressingMode.Immediate8 => 2,

        CpuAddressingMode.Accumulator or
        CpuAddressingMode.Implied => 1,

        _ => throw new NotImplementedException(),
    };
}
