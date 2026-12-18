namespace SuperRombadil;

internal readonly struct CpuEmulatorExecutor(
    CpuEmulatorState s,
    CpuEmulatorBus b,
    CpuEmulatorProcessor p,
    CpuEmulatorOperand op)
{
    internal void Adc() => p.AC = s.Decimal ? p.AddWithCarryDecimal(op.V) : p.AddWithCarry(op.V);
    internal void Sbc() => p.AC = s.Decimal ? p.SubWithBorrowDecimal(op.V) : p.SubWithBorrow(op.V);
    internal void Cmp() => p.Compare(p.AC, op.V, s.AccumulatorWidth);
    internal void Cpx() => p.Compare(s.X, op.V, s.IndexWidth);
    internal void Cpy() => p.Compare(s.Y, op.V, s.IndexWidth);

    internal void Inc()
    {
        CpuWord value = op.V;
        b.Idle();
        value = (ushort)(value + 1);
        op.V = value;
        p.SetZN(value);
    }

    internal void Dec()
    {
        CpuWord value = op.V;
        b.Idle();
        value = (ushort)(value - 1);
        op.V = value;
        p.SetZN(value);
    }

    internal void Inx() { b.Idle(); p.X++; }
    internal void Iny() { b.Idle(); p.Y++; }
    internal void Dex() { b.Idle(); p.X--; }
    internal void Dey() { b.Idle(); p.Y--; }
    internal void And() => p.AC &= op.V;
    internal void Eor() => p.AC ^= op.V;
    internal void Ora() => p.AC |= op.V;

    internal void Bit()
    {
        CpuWord v = op.V;
        s.Zero = (p.AC & v) == 0;

        if (op.Mode != CpuAddressingMode.Immediate)
        {
            s.Negative = p.HighBitSet(v);
            s.Overflow = p.HighBitSet(v << 1);
        }
    }

    internal void Trb()
    {
        CpuWord v = op.V;
        b.Idle();
        s.Zero = (p.AC & v) == 0;
        op.V = (ushort)(v & ~p.AC);
    }

    internal void Tsb()
    {
        CpuWord v = op.V;
        b.Idle();
        s.Zero = (p.AC & v) == 0;
        op.V = (ushort)(v | p.AC);
    }

    internal void Asl() { CpuWord v = op.V; b.Idle(); op.V = p.ShiftLeft(v); }
    internal void Lsr() { CpuWord v = op.V; b.Idle(); op.V = p.ShiftRight(v); }
    internal void Rol() { CpuWord v = op.V; b.Idle(); op.V = p.RotateLeft(v); }
    internal void Ror() { CpuWord v = op.V; b.Idle(); op.V = p.RotateRight(v); }

    internal void Bra() => p.Branch(true, op.Addr.Low.Word);
    internal void Bcc() => p.Branch(!s.Carry, op.Addr.Low.Word);
    internal void Bcs() => p.Branch(s.Carry, op.Addr.Low.Word);
    internal void Beq() => p.Branch(s.Zero, op.Addr.Low.Word);
    internal void Bne() => p.Branch(!s.Zero, op.Addr.Low.Word);
    internal void Bmi() => p.Branch(s.Negative, op.Addr.Low.Word);
    internal void Bpl() => p.Branch(!s.Negative, op.Addr.Low.Word);
    internal void Bvc() => p.Branch(!s.Overflow, op.Addr.Low.Word);
    internal void Bvs() => p.Branch(s.Overflow, op.Addr.Low.Word);
    internal void Brl() => s.PC = op.Addr.Low.Word;

    internal void Jmp()
    {
        s.PC = op.Addr.Low.Word;
        s.K = op.Addr.Low.High;
    }

    internal void Jsl()
    {
        b.Idle();
        p.PushTriple((s.K, (ushort)(s.PC - 1)), op.Old);
        s.PC = op.Addr.Low.Word;
        s.K = op.Addr.Low.High;
    }

    internal void Jsr()
    {
        if (op.Mode != CpuAddressingMode.AbsoluteIndirectX)
            b.Idle();

        p.PushWord((ushort)(s.PC - 1), op.Old);
        s.PC = op.Addr.Low.Word;
    }

    internal void Rts()
    {
        b.Idle();
        b.Idle();
        s.PC = (ushort)(p.PullWord(op.Old) + 1);
        b.Idle();
    }

    internal void Rtl()
    {
        b.Idle();
        b.Idle();
        CpuTriple t = p.PullTriple(op.Old);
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
            s.PC = b.WordBank(0, 0xFFFE);
            s.K = 0x00;
            return;
        }

        p.PushTriple((s.K, s.PC), op.Old);
        p.PushByte(s.P, op.Old);
        s.Interrupt = true;
        s.Decimal = false;
        s.PC = b.WordBank(0, 0xFFE6);
        s.K = 0x00;
    }

    internal void Cop()
    {
        if (s.Emulation)
        {
            p.PushWord(s.PC, op.Old);
            p.PushByte(s.P, op.Old);
            s.Interrupt = true;
            s.Decimal = false;
            s.PC = b.WordBank(0, 0xFFF4);
            s.K = 0x00;
            return;
        }

        p.PushTriple((s.K, s.PC), op.Old);
        p.PushByte(s.P, op.Old);
        s.Interrupt = true;
        s.Decimal = false;
        s.PC = b.WordBank(0, 0xFFE4);
        s.K = 0x00;
    }

    internal void Rti()
    {
        b.Idle();
        b.Idle();
        s.P = p.Pull(op.Old);

        if (s.Emulation)
            s.PC = p.PullWord(op.Old);
        else
        {
            CpuTriple addr = p.PullTriple(op.Old);
            s.PC = addr.Word;
            s.K = addr.High;
        }
    }

    internal void Clc() { b.Idle(); s.Carry = false; }
    internal void Cld() { b.Idle(); s.Decimal = false; }
    internal void Clv() { b.Idle(); s.Overflow = false; }
    internal void Sec() { b.Idle(); s.Carry = true; }
    internal void Sed() { b.Idle(); s.Decimal = true; }
    internal void Sei() { b.Idle(); s.Interrupt = true; }

    internal void Cli()
    {
        b.Idle();

        if (s.Interrupt)
            s.DelayIrq = true;

        s.Interrupt = false;
    }

    internal void Rep()
    {
        b.Idle();
        bool wasDisabled = s.Interrupt;
        s.P = (byte)(s.P & ~op.V.Low);

        if (wasDisabled && !s.Interrupt)
            s.DelayIrq = true;
    }

    internal void Sep() { b.Idle(); s.P = (byte)(s.P | op.V.Low); }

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
        b.Idle();
        b.Idle();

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
        b.Idle();
        b.Idle();

        if (s.Reg.AC != 0xFFFF)
            s.PC = (ushort)(s.PC - 3);
    }

    internal void Nop() => b.Idle();
    internal void Wdm() { }

    internal void Pha() { b.Idle(); if (s.AccumulatorWidth) p.PushByte(s.ACL, op.Old); else p.PushWord(s.AC, op.Old); }
    internal void Phx() { b.Idle(); if (s.IndexWidth) p.PushByte(s.XL, op.Old); else p.PushWord(s.X, op.Old); }
    internal void Phy() { b.Idle(); if (s.IndexWidth) p.PushByte(s.YL, op.Old); else p.PushWord(s.Y, op.Old); }
    internal void Pla() { b.Idle(); b.Idle(); p.AC = s.AccumulatorWidth ? p.Pull(op.Old) : p.PullWord(op.Old); }
    internal void Plx() { b.Idle(); b.Idle(); p.X = s.IndexWidth ? p.Pull(op.Old) : p.PullWord(op.Old); }
    internal void Ply() { b.Idle(); b.Idle(); p.Y = s.IndexWidth ? p.Pull(op.Old) : p.PullWord(op.Old); }

    internal void Pea() => p.PushWord(op.V, op.Old);
    internal void Pei() => p.PushWord(op.V, op.Old);
    internal void Per() { b.Idle(); p.PushWord((ushort)(s.PC + op.V), op.Old); }

    internal void Phb() { b.Idle(); p.PushByte(s.DBR, op.Old); }
    internal void Phd() { b.Idle(); p.PushWord(s.D, op.Old); }
    internal void Phk() { b.Idle(); p.PushByte(s.K, op.Old); }
    internal void Php() { b.Idle(); p.PushByte(s.P, op.Old); }

    internal void Plb() { b.Idle(); b.Idle(); s.DBR = p.Pull(op.Old); p.SetZN(s.DBR, true); }
    internal void Pld() { b.Idle(); b.Idle(); s.D = p.PullWord(op.Old); p.SetZN(s.D, false); }

    internal void Plp()
    {
        b.Idle();
        b.Idle();
        bool wasDisabled = s.Interrupt;
        s.P = p.Pull(op.Old);

        if (wasDisabled && !s.Interrupt)
            s.DelayIrq = true;
    }

    internal void Stp() { b.Idle(); b.Idle(); s.Stopped = true; }
    internal void Wai() { b.Idle(); b.Idle(); s.Waiting = true; }

    internal void Tax() { b.Idle(); p.X = s.Reg.AC; }
    internal void Tay() { b.Idle(); p.Y = s.Reg.AC; }
    internal void Tsx() { b.Idle(); p.X = s.Reg.S; }
    internal void Txa() { b.Idle(); p.AC = s.Reg.X; }
    internal void Txs() { b.Idle(); s.S = s.Reg.X; }
    internal void Txy() { b.Idle(); p.Y = s.Reg.X; }
    internal void Tya() { b.Idle(); p.AC = s.Reg.Y; }
    internal void Tyx() { b.Idle(); p.X = s.Reg.Y; }

    internal void Tcd() { b.Idle(); s.D = s.Reg.AC; p.SetZN(s.D, false); }
    internal void Tcs() { b.Idle(); s.S = s.Reg.AC; }
    internal void Tdc() { b.Idle(); s.Reg.AC = s.Reg.D; p.SetZN(s.Reg.AC, false); }
    internal void Tsc() { b.Idle(); s.Reg.AC = s.Reg.S; p.SetZN(s.Reg.AC, false); }

    internal void Xba()
    {
        b.Idle();
        b.Idle();
        s.Reg.AC = (s.Reg.AC.Low, s.Reg.AC.High);
        p.SetZN(s.Reg.AC, true);
    }

    internal void Xce() { b.Idle(); (s.Emulation, s.Carry) = (s.Carry, s.Emulation); }
}
