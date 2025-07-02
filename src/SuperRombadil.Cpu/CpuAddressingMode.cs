namespace SuperRombadil.Cpu;

public enum CpuAddressingMode : byte
{
    /// <summary>
    /// ABSOLUTE — LDA $1234
    /// </summary>
    Absolute,

    /// <summary>
    /// ABSOLUTE - JMP $1234
    /// </summary>
    AbsoluteJump,

    /// <summary>
    /// ABSOLUTE,X - LDA $1234,X
    /// </summary>
    AbsoluteX,

    /// <summary>
    /// ABSOLUTE,Y — LDA $1234,Y
    /// </summary>
    AbsoluteY,

    /// <summary>
    /// (ABSOLUTE) — JMP ($1234)
    /// </summary>
    AbsoluteIndirect,

    /// <summary>
    /// [ABSOLUTE] — JMP [$1234]
    /// </summary>
    AbsoluteIndirectLong,

    /// <summary>
    /// (ABSOLUTE,X) — JMP ($1234,X)
    /// </summary>
    AbsoluteIndirectX,

    /// <summary>
    /// ACCUMULATOR — ASL A
    /// </summary>
    Accumulator,

    /// <summary>
    /// DIRECT — LDA $12
    /// </summary>
    Direct,

    /// <summary>
    /// DIRECT,X — LDA $12,X
    /// </summary>
    DirectX,

    /// <summary>
    /// DIRECT,Y — LDA $12,Y
    /// </summary>
    DirectY,

    /// <summary>
    /// (DIRECT) — LDA ($12)
    /// </summary>
    DirectIndirect,

    /// <summary>
    /// [DIRECT] — LDA [$12]
    /// </summary>
    DirectIndirectLong,

    /// <summary>
    /// (DIRECT,X) — LDA ($12,X)
    /// </summary>
    DirectIndirectX,

    /// <summary>
    /// (DIRECT),Y — LDA ($12),Y
    /// </summary>
    DirectIndirectY,

    /// <summary>
    /// [DIRECT],Y — LDA [$12],Y
    /// </summary>
    DirectIndirectLongY,

    /// <summary>
    /// IMMEDIATE — LDA #$1234 or LDA #$12
    /// </summary>
    Immediate,

    /// <summary>
    /// IMMEDIATE — COP #$12
    /// </summary>
    Immediate8,

    /// <summary>
    /// IMPLIED — CLC
    /// </summary>
    Implied,

    /// <summary>
    /// LONG — LDA $123456
    /// </summary>
    Long,

    /// <summary>
    /// LONG,X — LDA $123456,X
    /// </summary>
    LongX,

    /// <summary>
    /// RELATIVE8 — BEQ $12
    /// </summary>
    Relative8,

    /// <summary>
    /// RELATIVE16 — BRL $1234
    /// </summary>
    Relative16,

    /// <summary>
    /// SOURCE,DESTINATION — MVN $01,$02
    /// </summary>
    SourceDestination,

    /// <summary>
    /// STACK,S — LDA $12,S
    /// </summary>
    StackRelative,

    /// <summary>
    /// (STACK,S),Y — LDA ($12,S),Y
    /// </summary>
    StackRelativeIndirectY
}
