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

    public ref bool Carry => ref reg.Carry;
    public ref bool Zero => ref reg.Zero;
    public ref bool Interrupt => ref reg.Interrupt;
    public ref bool Decimal => ref reg.Decimal;

    public bool Break
    {
        get => reg.Break && reg.Emulation;
        set
        {
            if (!reg.Emulation)
                return;

            reg.Break = value;
        }
    }

    public bool IndexWidth
    {
        get => reg.IndexWidth || reg.Emulation;
        set
        {
            if (reg.Emulation)
                return;

            reg.IndexWidth = value;
        }
    }

    public bool AccumulatorWidth
    {
        get => reg.AccumulatorWidth || reg.Emulation;
        set
        {
            if (reg.Emulation)
                return;

            reg.AccumulatorWidth = value;
        }
    }

    public ref bool Overflow => ref reg.Overflow;
    public ref bool Negative => ref reg.Negative;
    public ref bool Emulation => ref reg.Emulation;
}
