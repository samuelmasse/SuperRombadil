namespace SuperRombadil.Cpu;

public static class CpuOpcodeMap
{
    private static readonly Dictionary<(CpuInstruction, CpuAddressingMode), CpuOpcode> toOpcode = [];
    private static readonly (CpuInstruction, CpuAddressingMode)?[] fromOpcode =
        new (CpuInstruction, CpuAddressingMode)?[0x100];

    static CpuOpcodeMap()
    {
        Register(CpuInstruction.ADC,
            (CpuAddressingMode.Immediate, CpuOpcode.ADC_IM),
            (CpuAddressingMode.Direct, CpuOpcode.ADC_D),
            (CpuAddressingMode.DirectX, CpuOpcode.ADC_DX),
            (CpuAddressingMode.Absolute, CpuOpcode.ADC_ABS),
            (CpuAddressingMode.AbsoluteX, CpuOpcode.ADC_ABSX),
            (CpuAddressingMode.AbsoluteY, CpuOpcode.ADC_ABSY),
            (CpuAddressingMode.DirectIndirectX, CpuOpcode.ADC_DIX),
            (CpuAddressingMode.DirectIndirectY, CpuOpcode.ADC_DIY),
            (CpuAddressingMode.DirectIndirect, CpuOpcode.ADC_DI),
            (CpuAddressingMode.DirectIndirectLong, CpuOpcode.ADC_DIL),
            (CpuAddressingMode.DirectIndirectLongY, CpuOpcode.ADC_DILY),
            (CpuAddressingMode.StackRelative, CpuOpcode.ADC_STK),
            (CpuAddressingMode.StackRelativeIndirectY, CpuOpcode.ADC_STKY),
            (CpuAddressingMode.Long, CpuOpcode.ADC_LNG),
            (CpuAddressingMode.LongX, CpuOpcode.ADC_LNGX)
        );

        Register(CpuInstruction.SBC,
            (CpuAddressingMode.Immediate, CpuOpcode.SBC_IM),
            (CpuAddressingMode.Direct, CpuOpcode.SBC_D),
            (CpuAddressingMode.DirectX, CpuOpcode.SBC_DX),
            (CpuAddressingMode.Absolute, CpuOpcode.SBC_ABS),
            (CpuAddressingMode.AbsoluteX, CpuOpcode.SBC_ABSX),
            (CpuAddressingMode.AbsoluteY, CpuOpcode.SBC_ABSY),
            (CpuAddressingMode.DirectIndirectX, CpuOpcode.SBC_DIX),
            (CpuAddressingMode.DirectIndirectY, CpuOpcode.SBC_DIY),
            (CpuAddressingMode.DirectIndirect, CpuOpcode.SBC_DI),
            (CpuAddressingMode.DirectIndirectLong, CpuOpcode.SBC_DIL),
            (CpuAddressingMode.DirectIndirectLongY, CpuOpcode.SBC_DILY),
            (CpuAddressingMode.StackRelative, CpuOpcode.SBC_STK),
            (CpuAddressingMode.StackRelativeIndirectY, CpuOpcode.SBC_STKY),
            (CpuAddressingMode.Long, CpuOpcode.SBC_LNG),
            (CpuAddressingMode.LongX, CpuOpcode.SBC_LNGX)
        );
    }

    public static bool TryEncodeOpcode(CpuInstruction op, CpuAddressingMode mode, out CpuOpcode opcode) =>
        toOpcode.TryGetValue((op, mode), out opcode);

    public static bool TryDecodeOpcode(CpuOpcode opcode, out (CpuInstruction, CpuAddressingMode) decode)
    {
        var val = fromOpcode[(byte)opcode];
        decode = val.GetValueOrDefault();
        return val != null;
    }

    private static void Register(CpuInstruction instr, params (CpuAddressingMode mode, CpuOpcode opcode)[] variants)
    {
        foreach (var (mode, opcode) in variants)
            Register(instr, mode, opcode);
    }

    private static void Register(CpuInstruction instruction, CpuAddressingMode mode, CpuOpcode opcode)
    {
        toOpcode[(instruction, mode)] = opcode;
        fromOpcode[(byte)opcode] = (instruction, mode);
    }
}
