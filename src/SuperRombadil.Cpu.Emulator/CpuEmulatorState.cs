namespace SuperRombadil;

public class CpuEmulatorState
{
    private CpuEmulatorRegisters reg;
    private long cycles;
    private ControlState control;

    public ref CpuEmulatorRegisters Reg => ref reg;
    public ref long Cycles => ref cycles;
    public ref byte DBR => ref reg.DBR;
    public ref byte K => ref reg.K;
    public ref ushort PC => ref reg.PC.Value;
    public ref bool Carry => ref reg.Carry;
    public ref bool Zero => ref reg.Zero;
    public ref bool Interrupt => ref reg.Interrupt;
    public ref bool Decimal => ref reg.Decimal;
    public ref bool Overflow => ref reg.Overflow;
    public ref bool Negative => ref reg.Negative;
    public ref bool NmiPending => ref control.NmiPending;
    public ref bool IrqPending => ref control.IrqPending;
    public ref bool CartIrqPending => ref control.CartIrqPending;
    public ref bool LatchedNmi => ref control.LatchedNmi;
    public ref bool LatchedIrq => ref control.LatchedIrq;
    public ref bool IrqLock => ref control.IrqLock;
    public ref bool Waiting => ref control.Waiting;
    public ref bool Stopped => ref control.Stopped;

    public ushort AC
    {
        get => AccumulatorWidth ? reg.AC.Low : reg.AC.Value;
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
        get => reg.AC.High;
        set => reg.AC.High = value;
    }

    public ushort D
    {
        get => reg.D.Value;
        set => reg.D.Value = value;
    }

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

    public ushort S
    {
        get => reg.S;
        set
        {
            if (reg.Emulation)
            {
                reg.S.Low = (byte)value;
                reg.S.High = 1;
            }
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
        get => IndexWidth ? reg.X.Low : reg.X.Value;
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
        get => IndexWidth ? reg.Y.Low : reg.Y.Value;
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

    public bool IndexWidth
    {
        get => reg.IndexWidth || reg.Emulation;
        set
        {
            if (value)
            {
                XH = 0;
                YH = 0;
            }

            reg.IndexWidth = value;
        }
    }

    public bool AccumulatorWidth
    {
        get => reg.AccumulatorWidth || reg.Emulation;
        set => reg.AccumulatorWidth = value;
    }

    public bool Emulation
    {
        get => reg.Emulation;
        set
        {
            if (value)
            {
                XH = 0;
                YH = 0;
                reg.S.High = 1;
                reg.AccumulatorWidth = true;
                reg.IndexWidth = true;
            }

            reg.Emulation = value;
        }
    }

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
            if (AccumulatorWidth) value |= 0b0010_0000;
            if (IndexWidth) value |= 0b0001_0000;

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
            AccumulatorWidth = (value & 0b0010_0000) != 0;
            IndexWidth = (value & 0b0001_0000) != 0;
        }
    }

    public void ClearControl() => control = default;

    public void SaveState(BinaryWriter w)
    {
        w.Write(reg.AC.Value);
        w.Write(reg.DBR);
        w.Write(reg.D.Value);
        w.Write(reg.K);
        w.Write(reg.PC.Value);
        w.Write(reg.S.Value);
        w.Write(reg.X.Value);
        w.Write(reg.Y.Value);
        w.Write(PackRegFlags());
        w.Write(cycles);
        w.Write(PackControlFlags());
    }

    public void LoadState(BinaryReader r)
    {
        reg.AC.Value = r.ReadUInt16();
        reg.DBR = r.ReadByte();
        reg.D.Value = r.ReadUInt16();
        reg.K = r.ReadByte();
        reg.PC.Value = r.ReadUInt16();
        reg.S.Value = r.ReadUInt16();
        reg.X.Value = r.ReadUInt16();
        reg.Y.Value = r.ReadUInt16();
        UnpackRegFlags(r.ReadUInt16());
        cycles = r.ReadInt64();
        UnpackControlFlags(r.ReadByte());
    }

    private ushort PackRegFlags() => (ushort)(
        (reg.Carry ? 0x001 : 0) | (reg.Decimal ? 0x002 : 0) | (reg.Emulation ? 0x004 : 0) |
        (reg.Interrupt ? 0x008 : 0) | (reg.AccumulatorWidth ? 0x010 : 0) | (reg.Negative ? 0x020 : 0) |
        (reg.Overflow ? 0x040 : 0) | (reg.IndexWidth ? 0x080 : 0) | (reg.Zero ? 0x100 : 0));

    private void UnpackRegFlags(ushort flags)
    {
        reg.Carry = (flags & 0x001) != 0;
        reg.Decimal = (flags & 0x002) != 0;
        reg.Emulation = (flags & 0x004) != 0;
        reg.Interrupt = (flags & 0x008) != 0;
        reg.AccumulatorWidth = (flags & 0x010) != 0;
        reg.Negative = (flags & 0x020) != 0;
        reg.Overflow = (flags & 0x040) != 0;
        reg.IndexWidth = (flags & 0x080) != 0;
        reg.Zero = (flags & 0x100) != 0;
    }

    private byte PackControlFlags() => (byte)(
        (control.NmiPending ? 0x01 : 0) | (control.IrqPending ? 0x02 : 0) | (control.CartIrqPending ? 0x04 : 0) |
        (control.LatchedNmi ? 0x08 : 0) | (control.LatchedIrq ? 0x10 : 0) | (control.IrqLock ? 0x20 : 0) |
        (control.Waiting ? 0x40 : 0) | (control.Stopped ? 0x80 : 0));

    private void UnpackControlFlags(byte flags)
    {
        control.NmiPending = (flags & 0x01) != 0;
        control.IrqPending = (flags & 0x02) != 0;
        control.CartIrqPending = (flags & 0x04) != 0;
        control.LatchedNmi = (flags & 0x08) != 0;
        control.LatchedIrq = (flags & 0x10) != 0;
        control.IrqLock = (flags & 0x20) != 0;
        control.Waiting = (flags & 0x40) != 0;
        control.Stopped = (flags & 0x80) != 0;
    }

    private struct ControlState
    {
        public bool NmiPending;
        public bool IrqPending;
        public bool CartIrqPending;
        public bool LatchedNmi;
        public bool LatchedIrq;
        public bool IrqLock;
        public bool Waiting;
        public bool Stopped;
    }
}
