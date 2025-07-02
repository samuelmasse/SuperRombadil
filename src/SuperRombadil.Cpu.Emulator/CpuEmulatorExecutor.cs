namespace SuperRombadil.Cpu.Emulator;

internal readonly struct CpuEmulatorExecutor(CpuEmulatorState s, CpuEmulatorBus b, CpuEmulatorProcessor p, CpuEmulatorOperand op)
{
    internal void Adc() => p.AC = p.AddWithCarry(op.V);
    internal void Sbc() => p.AC = p.SubWithBorrow(op.V);
    internal void Cmp() => p.Compare(p.AC, op.V);
    internal void Cpx() => p.Compare(s.X, op.V);
    internal void Cpy() => p.Compare(s.Y, op.V);
    internal void Inc() => p.SetZN(++op.V);
    internal void Dec() => p.SetZN(--op.V);
    internal void Inx() => p.X++;
    internal void Iny() => p.Y++;
    internal void Dex() => p.X--;
    internal void Dey() => p.Y--;
    internal void And() => p.AC &= op.V;
    internal void Eor() => p.AC ^= op.V;
    internal void Ora() => p.AC |= op.V;

    internal void Bit()
    {
        var v = op.V;
        s.Zero = (p.AC & v) == 0;
        s.Negative = p.HighBitSet(v);
        s.Overflow = p.HighBitSet(v << 1);
    }

    internal void Trb()
    {
        var v = op.V;
        s.Zero = (p.AC & v) == 0;
        op.V = (ushort)(v & ~p.AC);
    }

    internal void Tsb()
    {
        var v = op.V;
        s.Zero = (p.AC & v) == 0;
        op.V = (ushort)(v | p.AC);
    }

    internal void Asl() => op.V = p.ShiftLeft(op.V);
    internal void Lsr() => op.V = p.ShiftRight(op.V);
    internal void Rol() => op.V = p.RotateLeft(op.V);
    internal void Ror() => op.V = p.RotateRight(op.V);

    internal void Bra() => p.Branch(true);
    internal void Bcc() => p.Branch(!s.Carry);
    internal void Bcs() => p.Branch(s.Carry);
    internal void Beq() => p.Branch(s.Zero);
    internal void Bne() => p.Branch(!s.Zero);
    internal void Bmi() => p.Branch(s.Negative);
    internal void Bpl() => p.Branch(!s.Negative);
    internal void Bvc() => p.Branch(!s.Overflow);
    internal void Bvs() => p.Branch(s.Overflow);

    internal void Brl()
    {
        short offset = (short)op.V.Value;
        s.PC = (ushort)(s.PC + 3 + offset);
    }

    internal void Jmp()
    {
        s.PC = op.Addr.Low.Word;
        s.DBR = op.Addr.Low.High;
    }

    internal void Jsl()
    {
        p.Push(s.K);
        p.PushWord((ushort)(s.PC + 3));
        s.PC = op.Addr.Low.Word;
        s.K = op.Addr.Low.High;
    }

    internal void Jsr()
    {
        ushort returnAddr = (ushort)(s.PC + 2);
        p.PushWord(returnAddr);
        s.PC = op.Addr.Low.Word;
    }

    internal void Rts() => s.PC = (ushort)(p.PullWord() + 1);

    internal void Rtl()
    {
        s.PC = (ushort)(p.PullWord() + 1);
        s.K = p.Pull();
    }

    internal void Brk()
    {
        ushort returnAddr = (ushort)(s.PC + 2);

        if (s.Emulation)
        {
            p.PushWord(returnAddr);
            p.Push((byte)(s.P | 0b0001_0000));
            s.Interrupt = true;
            s.Decimal = false;
            s.PC = b.Word(0xFFFE);
            s.K = 0x00;
        }
        else
        {
            p.Push(s.K);
            p.PushWord(returnAddr);
            p.Push(s.P);
            s.Interrupt = true;
            s.Decimal = false;
            s.PC = b.Word(0xFFE6);
            s.K = 0x00;
        }
    }

    internal void Cop()
    {
        ushort returnAddr = (ushort)(s.PC + 2);

        if (s.Emulation)
        {
            p.PushWord(returnAddr);
            p.Push(s.P);
            s.Interrupt = true;
            s.Decimal = false;
            s.PC = b.Word(0xFFF4);
            s.K = 0x00;
        }
        else
        {
            p.Push(s.K);
            p.PushWord(returnAddr);
            p.Push(s.P);
            s.Interrupt = true;
            s.Decimal = false;
            s.PC = b.Word(0xFFE4);
            s.K = 0x00;
        }
    }
}
