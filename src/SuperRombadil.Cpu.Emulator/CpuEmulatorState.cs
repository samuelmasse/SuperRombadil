namespace SuperRombadil.Cpu.Emulator;

public class CpuEmulatorState
{
    private CpuEmulatorRegisters reg;
    private long cycles;

    public ref CpuEmulatorRegisters Reg => ref reg;
    public ref long Cycles => ref cycles;

    public ushort AC
    {
        get
        {
            if (AccumulatorWidth)
                return reg.AC.Low;
            else return reg.AC.Value;
        }
        set
        {
            if (AccumulatorWidth)
                reg.AC.Low = (byte)value;
            else reg.AC.Value = value;
        }
    }

    public byte ACL
    {
        get => reg.AC.Low;
        set => reg.AC.Low = value;
    }

    public byte ACH
    {
        get
        {
            if (reg.Emulation)
                return 0;
            else return reg.AC.High;
        }
        set
        {
            if (!reg.Emulation)
                reg.AC.High = value;
        }
    }

    public ref byte DBR => ref reg.DBR;

    public ushort D
    {
        get
        {
            if (reg.Emulation)
                return reg.D.Low;
            else return reg.D.Value;
        }
        set
        {
            if (reg.Emulation)
                reg.D.Low = (byte)value;
            else reg.D.Value = value;
        }
    }

    public byte DL
    {
        get
        {
            if (reg.Emulation)
                return 0;
            else return reg.D.Low;
        }
        set
        {
            if (!reg.Emulation)
                reg.D.Low = value;
        }
    }

    public byte DH
    {
        get
        {
            if (reg.Emulation)
                return 0;
            else return reg.D.High;
        }
        set
        {
            if (!reg.Emulation)
                reg.D.High = value;
        }
    }

    public ref byte K => ref reg.K;

    public ref ushort PC => ref reg.PC.Value;

    public ushort S
    {
        get
        {
            if (reg.Emulation)
                return (CpuWord)(0x01, reg.S.Low);
            else return reg.S.Value;
        }
        set
        {
            if (reg.Emulation)
                reg.S.Low = (byte)value;
            else reg.S.Value = value;
        }
    }

    public byte SL
    {
        get => reg.S.Low;
        set => reg.S.Low = value;
    }

    public byte SH
    {
        get => reg.Emulation ? (byte)0x01 : reg.S.High;
        set
        {
            if (!reg.Emulation)
                reg.S.High = value;
        }
    }

    public ushort X
    {
        get
        {
            if (IndexWidth)
                return reg.X.Low;
            else return reg.X.Value;
        }
        set
        {
            if (IndexWidth)
                reg.X.Low = (byte)value;
            else reg.X.Value = value;
        }
    }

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

    public ushort Y
    {
        get
        {
            if (IndexWidth)
                return reg.Y.Low;
            else return reg.Y.Value;
        }
        set
        {
            if (IndexWidth)
                reg.Y.Low = (byte)value;
            else reg.Y.Value = value;
        }
    }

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

    public byte P
    {
        get
        {
            byte value = 0;

            if (Negative) value |= 0b1000_0000;
            if (Overflow) value |= 0b0100_0000;
            if (Decimal) value |= 0b0000_1000;
            if (Interrupt) value |= 0b0000_0100;
            if (Zero) value |= 0b0000_0010;
            if (Carry) value |= 0b0000_0001;

            if (Emulation)
                value |= 0b0010_0000;
            else
            {
                if (AccumulatorWidth) value |= 0b0010_0000;
                if (IndexWidth) value |= 0b0001_0000;
            }

            return value;
        }
        set
        {
            Negative = (value & 0b1000_0000) != 0;
            Overflow = (value & 0b0100_0000) != 0;
            Decimal = (value & 0b0000_1000) != 0;
            Interrupt = (value & 0b0000_0100) != 0;
            Zero = (value & 0b0000_0010) != 0;
            Carry = (value & 0b0000_0001) != 0;

            if (!Emulation)
            {
                AccumulatorWidth = (value & 0b0010_0000) != 0;
                IndexWidth = (value & 0b0001_0000) != 0;
            }
        }
    }
}
