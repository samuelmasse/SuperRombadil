namespace SuperRombadil.Cpu.Emulator;

internal readonly struct CpuEmulatorAddresser(CpuEmulatorState s, CpuEmulatorBus bus, CpuTriple op, byte rr, bool e, bool old)
{
    internal CpuEmulatorAddr Absolute() => (rr, HHLL);

    internal CpuEmulatorAddr AbsoluteJump() => (K, HHLL);

    internal CpuEmulatorAddr AbsoluteX() => (CpuTriple)(rr, HHLL) + X;

    internal CpuEmulatorAddr AbsoluteY() => (CpuTriple)(rr, HHLL) + Y;

    internal CpuEmulatorAddr AbsoluteIndirect()
    {
        var ll = bus[(0, HHLL)];
        var hh = bus[(0, (ushort)(HHLL + 1))];
        return (K, hh, ll);
    }

    internal CpuEmulatorAddr AbsoluteIndirectLong()
    {
        var ll = bus[(0, HHLL)];
        var mm = bus[(0, (ushort)(HHLL + 1))];
        var hh = bus[(0, (ushort)(HHLL + 2))];
        return (hh, mm, ll);
    }

    internal CpuEmulatorAddr AbsoluteIndirectX()
    {
        var ll = bus[(K, (ushort)(HHLL + X))];
        var hh = bus[(K, (ushort)(HHLL + X + 1))];
        return (K, hh, ll);
    }

    internal CpuEmulatorAddr Direct()
    {
        if (e && DL == 0 && old)
            return new((0, DH, LL), null);
        else
        {
            return new(
                (0, (ushort)(D + LL)),
                (0, (ushort)(D + LL + 1)));
        }
    }

    internal CpuEmulatorAddr DirectX()
    {
        if (e && DL == 0)
            return new((0, DH, (byte)(LL + X)), null);
        else
        {
            return new(
                (0, (ushort)(D + LL + X)),
                (0, (ushort)(D + LL + X + 1)));
        }
    }

    internal CpuEmulatorAddr DirectY()
    {
        if (e && DL == 0)
            return (0, DH, (byte)(LL + Y));
        else
        {
            return new(
                (0, (ushort)(D + LL + Y)),
                (0, (ushort)(D + LL + Y + 1)));
        }
    }

    internal CpuEmulatorAddr DirectIndirect()
    {
        if (e && DL == 0)
        {
            var ll = bus[(0, DH, LL)];
            var hh = bus[(0, DH, (byte)(LL + 1))];
            return new((rr, hh, ll), null);
        }
        else
        {
            var ll = bus[(0, (ushort)(D + LL))];
            var hh = bus[(0, (ushort)(D + LL + 1))];
            return (rr, hh, ll);
        }
    }

    internal CpuEmulatorAddr DirectIndirectLong()
    {
        var ll = bus[(0, (ushort)(D + LL))];
        var mm = bus[(0, (ushort)(D + LL + 1))];
        var hh = bus[(0, (ushort)(D + LL + 2))];
        return (hh, mm, ll);
    }

    internal CpuEmulatorAddr DirectIndirectX()
    {
        if (e && DL == 0)
        {
            var ll = bus[(0, DH, (byte)(LL + X))];
            var hh = bus[(0, DH, (byte)(LL + X + 1))];
            return new((rr, hh, ll), null);
        }
        else
        {
            var t = (CpuWord)(D + LL + X);
            var ll = bus[(0, t)];
            var hh = bus[(0, t.High, (byte)(t.Low + 1))];
            return (rr, hh, ll);
        }
    }

    internal CpuEmulatorAddr DirectIndirectY()
    {
        if (e && DL == 0)
        {
            var ll = bus[(0, DH, LL)];
            var hh = bus[(0, DH, (byte)(LL + 1))];
            return (CpuTriple)(rr, hh, ll) + Y;
        }
        else
        {
            var ll = bus[(0, (ushort)(D + LL))];
            var hh = bus[(0, (ushort)(D + LL + 1))];
            return (CpuTriple)(rr, hh, ll) + Y;
        }
    }

    internal CpuEmulatorAddr DirectIndirectLongY()
    {
        var ll = bus[(0, (ushort)(D + LL))];
        var mm = bus[(0, (ushort)(D + LL + 1))];
        var hh = bus[(0, (ushort)(D + LL + 2))];
        return (CpuTriple)(hh, mm, ll) + Y;
    }

    internal CpuEmulatorAddr Immediate() => (K, (ushort)(PC + 1));

    internal CpuEmulatorAddr Long() => HHMMLL;

    internal CpuEmulatorAddr LongX() => HHMMLL + X;

    internal CpuEmulatorAddr Relative8() => (K, (ushort)(PC + 2 + (sbyte)LL));

    internal CpuEmulatorAddr Relative16() => (K, (ushort)(PC + 3 + (short)HHLL));

    internal CpuEmulatorAddr SourceDestination() => new((HH, X), (LL, Y));

    internal CpuEmulatorAddr StackRelative() => new(
        (0, (ushort)(LL + S)),
        (0, (ushort)(LL + S + 1)));

    internal CpuEmulatorAddr StackRelativeIndirectY()
    {
        var ll = bus[(0, (ushort)(LL + S))];
        var hh = bus[(0, (ushort)(LL + S + 1))];
        return (CpuTriple)(rr, hh, ll) + Y;
    }

    private CpuTriple HHMMLL => op;
    private byte LL => op.Low;
    private byte HH => op.Middle;
    private ushort HHLL => (CpuWord)(op.Middle, op.Low);
    private ushort X => s.X;
    private ushort Y => s.Y;
    private ushort PC => s.PC;
    private ushort D => s.D;
    private byte DH => s.DH;
    private byte DL => s.DL;
    private byte K => s.K;
    private ushort S => s.S;
}
