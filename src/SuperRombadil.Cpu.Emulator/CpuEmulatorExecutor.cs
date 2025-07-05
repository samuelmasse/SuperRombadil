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
        s.PC = (ushort)(s.PC + offset);
    }

    internal void Jmp()
    {
        s.PC = op.Addr.Low.Word;
        s.K = op.Addr.Low.High;
    }

    internal void Jsl()
    {
        p.Push(s.K);
        p.PushWord((ushort)(s.PC - 1));
        s.PC = op.Addr.Low.Word;
        s.K = op.Addr.Low.High;
    }

    internal void Jsr()
    {
        p.PushWord((ushort)(s.PC - 1));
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

    internal void Rti()
    {
        s.P = p.Pull();

        if (s.Emulation)
            s.PC = p.PullWord();
        else
        {
            s.PC = p.PullWord();
            s.K = p.Pull();
        }
    }

    internal void Clc() => s.Carry = false;
    internal void Cld() => s.Decimal = false;
    internal void Cli() => s.Interrupt = false;
    internal void Clv() => s.Overflow = false;

    internal void Sec() => s.Carry = true;
    internal void Sed() => s.Decimal = true;
    internal void Sei() => s.Interrupt = true;

    internal void Rep() => s.P = (byte)(s.P & ~op.V.Low);
    internal void Sep() => s.P = (byte)(s.P | op.V.Low);

    internal void Lda() => p.AC = op.V;
    internal void Ldx() => p.X = op.V;
    internal void Ldy() => p.Y = op.V;

    internal void Sta()
    {
        if (s.AccumulatorWidth)
            b.Write(op.Addr.Low, s.ACL);
        else
        {
            b.Write(op.Addr.Low, s.ACL);
            b.Write(op.Addr.High!.Value, s.ACH);
        }
    }

    internal void Stx()
    {
        if (s.IndexWidth)
            b.Write(op.Addr.Low, s.XL);
        else
        {
            b.Write(op.Addr.Low, s.XL);
            b.Write(op.Addr.High!.Value, s.XH);
        }
    }

    internal void Sty()
    {
        if (s.IndexWidth)
            b.Write(op.Addr.Low, s.YL);
        else
        {
            b.Write(op.Addr.Low, s.YL);
            b.Write(op.Addr.High!.Value, s.YH);
        }
    }

    internal void Stz()
    {
        if (s.AccumulatorWidth)
            b.Write(op.Addr.Low, 0);
        else
        {
            b.Write(op.Addr.Low, 0);
            b.Write(op.Addr.High!.Value, 0);
        }
    }

    internal void Mvn()
    {
        byte value = b[op.Addr.Low];
        b[op.Addr.High!.Value] = value;

        s.AC--;

        s.X = (ushort)(s.X + 1);
        s.Y = (ushort)(s.Y + 1);

        s.DBR = op.Addr.High!.Value.High;

        if (s.AC != 0xFFFF)
            s.PC = (ushort)(s.PC - 3);
    }

    internal void Mvp()
    {
        byte value = b[op.Addr.Low];
        b[op.Addr.High!.Value] = value;

        s.AC--;

        s.X = (ushort)(s.X - 1);
        s.Y = (ushort)(s.Y - 1);

        s.DBR = op.Addr.High!.Value.High;

        if (s.AC != 0xFFFF)
            s.PC = (ushort)(s.PC - 3);
    }

    internal void Nop() { }
    internal void Wdm() { }

    internal void Pha()
    {
        if (s.AccumulatorWidth)
            p.Push(s.ACL);
        else p.PushWord(s.AC);
    }

    internal void Phx()
    {
        if (s.IndexWidth)
            p.Push(s.XL);
        else p.PushWord(s.X);
    }

    internal void Phy()
    {
        if (s.IndexWidth)
            p.Push(s.YL);
        else p.PushWord(s.Y);
    }

    internal void Pla()
    {
        if (s.AccumulatorWidth)
            p.AC = p.Pull();
        else p.AC = p.PullWord();
    }

    internal void Plx()
    {
        if (s.IndexWidth)
            p.X = p.Pull();
        else p.X = p.PullWord();
    }

    internal void Ply()
    {
        if (s.IndexWidth)
            p.Y = p.Pull();
        else p.Y = p.PullWord();
    }

    internal void Pea() => p.PushWord(op.V);
    internal void Pei() => p.PushWord(b.Word(op.Addr.Low));
    internal void Per() => p.PushWord((ushort)(s.PC + op.V));

    internal void Phb() => p.Push(s.DBR);
    internal void Phd() => p.PushWord(s.D);
    internal void Phk() => p.Push(s.K);
    internal void Php() => p.Push(s.P);

    internal void Plb()
    {
        s.DBR = p.Pull();
        p.SetZN(s.DBR, true);
    }

    internal void Pld()
    {
        s.D = p.PullWord();
        p.SetZN(s.D, false);
    }

    internal void Plp() => s.P = p.Pull();

    internal void Stp()
    {
        // TODO
    }

    internal void Wai()
    {
        // TODO
    }

    internal void Tax() => p.X = p.AC;
    internal void Tay() => p.Y = p.AC;
    internal void Tsx() => p.X = s.S;
    internal void Txa() => p.AC = p.X;
    internal void Txs() => s.S = p.X;
    internal void Txy() => p.Y = p.X;
    internal void Tya() => p.AC = p.Y;
    internal void Tyx() => p.X = p.Y;

    internal void Tcd()
    {
        s.D = s.AC;
        p.SetZN(s.D, false);
    }

    internal void Tcs() => s.S = s.AC;
    internal void Tdc() => p.AC = s.D;
    internal void Tsc() => p.AC = s.S;

    internal void Xba()
    {
        (s.ACL, s.ACH) = (s.ACH, s.ACL);
        p.SetZN(s.ACL, true);
    }

    internal void Xce() => (s.Emulation, s.Carry) = (s.Carry, s.Emulation);
}
