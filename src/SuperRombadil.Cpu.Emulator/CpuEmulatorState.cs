namespace SuperRombadil.Cpu.Emulator;

public class CpuEmulatorState
{
    private CpuEmulatorRegisters reg;
    private long cycles;

    public ref CpuEmulatorRegisters Reg => ref reg;
    public ref long Cycles => ref cycles;

    public byte A
    {
        get => reg.AC.Low;
        set => reg.AC.Low = value;
    }

    public byte B
    {
        get => reg.AC.High;
        set => reg.AC.High = value;
    }

    public ref ushort C => ref reg.AC.Value;

    public ref byte DBR => ref reg.DBR;

    public ref ushort D => ref reg.D.Value;

    public byte DL
    {
        get => reg.D.Low;
        set => reg.D.Low = value;
    }

    public byte DH
    {
        get => reg.D.High;
        set => reg.D.High = value;
    }

    public ref byte K => ref reg.K;

    public ref ushort PC => ref reg.PC.Value;

    public byte PCL
    {
        get => reg.PC.Low;
        set => reg.PC.Low = value;
    }

    public byte PCH
    {
        get => reg.PC.High;
        set => reg.PC.High = value;
    }

    public ref CpuStatus P => ref reg.P;

    public ref ushort S => ref reg.S.Value;

    public byte SL
    {
        get => reg.S.Low;
        set => reg.S.Low = value;
    }

    public byte SH
    {
        get => reg.S.High;
        set => reg.S.High = value;
    }

    public ref ushort X => ref reg.X.Value;

    public byte XL
    {
        get => reg.X.Low;
        set => reg.X.Low = value;
    }

    public byte XH
    {
        get => reg.X.High;
        set => reg.X.High = value;
    }

    public ref ushort Y => ref reg.Y.Value;

    public byte YL
    {
        get => reg.Y.Low;
        set => reg.Y.Low = value;
    }

    public byte YH
    {
        get => reg.Y.High;
        set => reg.Y.High = value;
    }

    public bool Carry
    {
        get => HasFlag(CpuStatus.Carry);
        set => SetFlag(CpuStatus.Carry, value);
    }

    public bool Zero
    {
        get => HasFlag(CpuStatus.Zero);
        set => SetFlag(CpuStatus.Zero, value);
    }

    public bool Interrupt
    {
        get => HasFlag(CpuStatus.Interrupt);
        set => SetFlag(CpuStatus.Interrupt, value);
    }

    public bool Decimal
    {
        get => HasFlag(CpuStatus.Decimal);
        set => SetFlag(CpuStatus.Decimal, value);
    }

    public bool Break
    {
        get => HasFlag(CpuStatus.IndexWidthOrBreak);
        set => SetFlag(CpuStatus.IndexWidthOrBreak, value);
    }

    public bool IndexWidth
    {
        get => HasFlag(CpuStatus.IndexWidthOrBreak);
        set => SetFlag(CpuStatus.IndexWidthOrBreak, value);
    }

    public bool AccumulatorWidth
    {
        get => HasFlag(CpuStatus.AccumulatorWidth);
        set => SetFlag(CpuStatus.AccumulatorWidth, value);
    }

    public bool Overflow
    {
        get => HasFlag(CpuStatus.Overflow);
        set => SetFlag(CpuStatus.Overflow, value);
    }

    public bool Negative
    {
        get => HasFlag(CpuStatus.Negative);
        set => SetFlag(CpuStatus.Negative, value);
    }

    private void SetFlag(CpuStatus flag, bool on) => reg.P = on ? reg.P | flag : reg.P & ~flag;
    private bool HasFlag(CpuStatus flag) => (reg.P & flag) != 0;
}
