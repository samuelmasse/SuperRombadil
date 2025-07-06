namespace SuperRombadil.Cpu.Emulator;

internal readonly struct CpuEmulatorExecutor(CpuEmulatorState s, CpuEmulatorBus b, CpuEmulatorProcessor p, CpuEmulatorOperand op)
{
    internal void Adc()
    {
        if (s.Decimal)
            p.AC = p.AddWithCarryDecimal(op.V);
        else p.AC = p.AddWithCarry(op.V);
    }

    internal void Sbc()
    {
        if (s.Decimal)
            p.AC = p.SubWithBorrowDecimal(op.V);
        else p.AC = p.SubWithBorrow(op.V);
    }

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

        if (op.Mode != CpuAddressingMode.Immediate)
        {
            s.Negative = p.HighBitSet(v);
            s.Overflow = p.HighBitSet(v << 1);
        }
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

    internal void Brl() => s.PC = op.Addr.Low.Word;

    internal void Jmp()
    {
        s.PC = op.Addr.Low.Word;
        s.K = op.Addr.Low.High;
    }

    internal void Jsl()
    {
        p.PushTriple((s.K, ((ushort)(s.PC - 1))), op.Old);
        s.PC = op.Addr.Low.Word;
        s.K = op.Addr.Low.High;
    }

    internal void Jsr()
    {
        p.PushWord((ushort)(s.PC - 1), op.Old);
        s.PC = op.Addr.Low.Word;
    }

    internal void Rts() => s.PC = (ushort)(p.PullWord(op.Old) + 1);

    internal void Rtl()
    {
        var t = p.PullTriple(op.Old);
        s.PC = (ushort)(t.Word + 1);
        s.K = t.High;
    }

    internal void Brk()
    {
        if (s.Emulation)
        {
            p.PushWord(s.PC, op.Old);
            p.PushByte((byte)(s.P | 0b0001_0000), op.Old);
            s.Interrupt = true;
            s.Decimal = false;
            s.PC = b.Word(0xFFFE);
            s.K = 0x00;
        }
        else
        {
            p.PushTriple((s.K, s.PC), op.Old);
            p.PushByte(s.P, op.Old);
            s.Interrupt = true;
            s.Decimal = false;
            s.PC = b.Word(0xFFE6);
            s.K = 0x00;
        }
    }

    internal void Cop()
    {
        if (s.Emulation)
        {
            p.PushWord(s.PC, op.Old);
            p.PushByte(s.P, op.Old);
            s.Interrupt = true;
            s.Decimal = false;
            s.PC = b.Word(0xFFF4);
            s.K = 0x00;
        }
        else
        {
            p.PushTriple((s.K, s.PC), op.Old);
            p.PushByte(s.P, op.Old);
            s.Interrupt = true;
            s.Decimal = false;
            s.PC = b.Word(0xFFE4);
            s.K = 0x00;
        }
    }

    internal void Rti()
    {
        s.P = p.Pull(op.Old);

        if (s.Emulation)
            s.PC = p.PullWord(op.Old);
        else
        {
            var addr = p.PullTriple(op.Old);
            s.PC = addr.Word;
            s.K = addr.High;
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

        s.Reg.AC--;

        s.X++;
        s.Y++;

        s.DBR = op.Addr.High!.Value.High;

        if (s.Reg.AC != 0xFFFF)
            s.PC = (ushort)(s.PC - 3);
    }

    internal void Mvp()
    {
        byte value = b[op.Addr.Low];
        b[op.Addr.High!.Value] = value;

        s.Reg.AC--;

        s.X--;
        s.Y--;

        s.DBR = op.Addr.High!.Value.High;

        if (s.Reg.AC != 0xFFFF)
            s.PC = (ushort)(s.PC - 3);
    }

    internal void Nop() { }
    internal void Wdm() { }

    internal void Pha()
    {
        if (s.AccumulatorWidth)
            p.PushByte(s.ACL, op.Old);
        else p.PushWord(s.AC, op.Old);
    }

    internal void Phx()
    {
        if (s.IndexWidth)
            p.PushByte(s.XL, op.Old);
        else p.PushWord(s.X, op.Old);
    }

    internal void Phy()
    {
        if (s.IndexWidth)
            p.PushByte(s.YL, op.Old);
        else p.PushWord(s.Y, op.Old);
    }

    internal void Pla()
    {
        if (s.AccumulatorWidth)
            p.AC = p.Pull(op.Old);
        else p.AC = p.PullWord(op.Old);
    }

    internal void Plx()
    {
        if (s.IndexWidth)
            p.X = p.Pull(op.Old);
        else p.X = p.PullWord(op.Old);
    }

    internal void Ply()
    {
        if (s.IndexWidth)
            p.Y = p.Pull(op.Old);
        else p.Y = p.PullWord(op.Old);
    }

    internal void Pea() => p.PushWord(op.V, op.Old);
    internal void Pei() => p.PushWord(b.Word(op.Addr.Low), op.Old);
    internal void Per() => p.PushWord((ushort)(s.PC + op.V), op.Old);

    internal void Phb() => p.PushByte(s.DBR, op.Old);
    internal void Phd() => p.PushWord(s.D, op.Old);
    internal void Phk() => p.PushByte(s.K, op.Old);
    internal void Php() => p.PushByte(s.P, op.Old);

    internal void Plb()
    {
        s.DBR = p.Pull(op.Old);
        p.SetZN(s.DBR, true);
    }

    internal void Pld()
    {
        s.D = p.PullWord(op.Old);
        p.SetZN(s.D, false);
    }

    internal void Plp() => s.P = p.Pull(op.Old);

    internal void Stp()
    {
        // TODO
    }

    internal void Wai()
    {
        // TODO
    }

    internal void Tax() => p.X = s.Reg.AC;
    internal void Tay() => p.Y = s.Reg.AC;
    internal void Tsx() => p.X = s.Reg.S;
    internal void Txa() => p.AC = s.Reg.X;
    internal void Txs() => s.S = s.Reg.X;
    internal void Txy() => p.Y = s.Reg.X;
    internal void Tya() => p.AC = s.Reg.Y;
    internal void Tyx() => p.X = s.Reg.Y;

    internal void Tcd()
    {
        s.D = s.Reg.AC;
        p.SetZN(s.D, false);
    }

    internal void Tcs() => s.S = s.Reg.AC;

    internal void Tdc()
    {
        s.Reg.AC = s.Reg.D;
        p.SetZN(s.Reg.AC, false);
    }

    internal void Tsc()
    {
        s.Reg.AC = s.Reg.S;
        p.SetZN(s.Reg.AC, false);
    }

    internal void Xba()
    {
        s.Reg.AC = (s.Reg.AC.Low, s.Reg.AC.High);
        p.SetZN(s.Reg.AC, true);
    }

    internal void Xce() => (s.Emulation, s.Carry) = (s.Carry, s.Emulation);
}
