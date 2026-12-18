namespace SuperRombadil;

internal readonly struct CpuEmulatorAddresser(
    CpuEmulatorState s,
    CpuEmulatorBus bus,
    CpuTriple op,
    byte rr,
    bool e,
    bool old,
    bool writeOrRmw)
{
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

    internal CpuEmulatorAddr Absolute() => (rr, HHLL);

    internal CpuEmulatorAddr AbsoluteJump() => (K, HHLL);

    internal CpuEmulatorAddr AbsoluteX()
    {
        CpuTriple baseAddr = (rr, HHLL);
        CpuTriple eff = baseAddr + X;

        if (writeOrRmw || !s.IndexWidth || baseAddr.Middle != eff.Middle)
            bus.Idle();

        return eff;
    }

    internal CpuEmulatorAddr AbsoluteY()
    {
        CpuTriple baseAddr = (rr, HHLL);
        CpuTriple eff = baseAddr + Y;

        if (writeOrRmw || !s.IndexWidth || baseAddr.Middle != eff.Middle)
            bus.Idle();

        return eff;
    }

    internal CpuEmulatorAddr AbsoluteIndirect()
    {
        byte ll = bus[(0, HHLL)];
        byte hh = bus[(0, (ushort)(HHLL + 1))];
        return (K, hh, ll);
    }

    internal CpuEmulatorAddr AbsoluteIndirectLong()
    {
        byte ll = bus[(0, HHLL)];
        byte mm = bus[(0, (ushort)(HHLL + 1))];
        byte hh = bus[(0, (ushort)(HHLL + 2))];
        return (hh, mm, ll);
    }

    internal CpuEmulatorAddr AbsoluteIndirectX()
    {
        bus.Idle();
        byte ll = bus[(K, (ushort)(HHLL + X))];
        byte hh = bus[(K, (ushort)(HHLL + X + 1))];
        return (K, hh, ll);
    }

    internal CpuEmulatorAddr Direct()
    {
        if (DL != 0)
            bus.Idle();

        if (e && DL == 0 && old)
            return new((0, DH, LL), null);

        return new((0, (ushort)(D + LL)), (0, (ushort)(D + LL + 1)));
    }

    internal CpuEmulatorAddr DirectX()
    {
        if (DL != 0)
            bus.Idle();

        bus.Idle();

        if (e && DL == 0)
            return new((0, DH, (byte)(LL + X)), null);

        return new((0, (ushort)(D + LL + X)), (0, (ushort)(D + LL + X + 1)));
    }

    internal CpuEmulatorAddr DirectY()
    {
        if (DL != 0)
            bus.Idle();

        bus.Idle();

        if (e && DL == 0)
            return new((0, DH, (byte)(LL + Y)), null);

        return new((0, (ushort)(D + LL + Y)), (0, (ushort)(D + LL + Y + 1)));
    }

    internal CpuEmulatorAddr DirectIndirect()
    {
        if (DL != 0)
            bus.Idle();

        if (e && DL == 0)
        {
            byte ll = bus[(0, DH, LL)];
            byte hh = bus[(0, DH, (byte)(LL + 1))];
            return new((rr, hh, ll), null);
        }

        byte low = bus[(0, (ushort)(D + LL))];
        byte high = bus[(0, (ushort)(D + LL + 1))];
        return (rr, high, low);
    }

    internal CpuEmulatorAddr DirectIndirectLong()
    {
        if (DL != 0)
            bus.Idle();

        byte ll = bus[(0, (ushort)(D + LL))];
        byte mm = bus[(0, (ushort)(D + LL + 1))];
        byte hh = bus[(0, (ushort)(D + LL + 2))];
        return (hh, mm, ll);
    }

    internal CpuEmulatorAddr DirectIndirectX()
    {
        if (DL != 0)
            bus.Idle();

        bus.Idle();

        if (e && DL == 0)
        {
            byte ptr = (byte)(LL + X);
            byte ll = bus[(0, DH, ptr)];
            byte hh = bus[(0, DH, (byte)(ptr + 1))];
            return new((rr, hh, ll), null);
        }

        CpuWord addr = (ushort)(D + LL + X);
        byte low = bus[(0, addr)];
        byte high = e ? bus[(0, addr.High, (byte)(addr.Low + 1))] : bus[(0, (ushort)(addr + 1))];
        return (rr, high, low);
    }

    internal CpuEmulatorAddr DirectIndirectY()
    {
        if (DL != 0)
            bus.Idle();

        byte ll;
        byte hh;

        if (e && DL == 0)
        {
            ll = bus[(0, DH, LL)];
            hh = bus[(0, DH, (byte)(LL + 1))];
        }
        else
        {
            ll = bus[(0, (ushort)(D + LL))];
            hh = bus[(0, (ushort)(D + LL + 1))];
        }

        CpuTriple baseAddr = (rr, hh, ll);
        CpuTriple eff = baseAddr + Y;

        if (writeOrRmw || !s.IndexWidth || baseAddr.Middle != eff.Middle)
            bus.Idle();

        return eff;
    }

    internal CpuEmulatorAddr DirectIndirectLongY()
    {
        if (DL != 0)
            bus.Idle();

        byte ll = bus[(0, (ushort)(D + LL))];
        byte mm = bus[(0, (ushort)(D + LL + 1))];
        byte hh = bus[(0, (ushort)(D + LL + 2))];
        return (CpuTriple)(hh, mm, ll) + Y;
    }

    internal CpuEmulatorAddr Immediate() => (K, (ushort)(PC + 1));

    internal CpuEmulatorAddr Long() => HHMMLL;

    internal CpuEmulatorAddr LongX() => HHMMLL + X;

    internal CpuEmulatorAddr Relative8() => (K, (ushort)(PC + 2 + (sbyte)LL));

    internal CpuEmulatorAddr Relative16()
    {
        bus.Idle();
        return (K, (ushort)(PC + 3 + (short)HHLL));
    }

    internal CpuEmulatorAddr SourceDestination() => new((HH, X), (LL, Y));

    internal CpuEmulatorAddr StackRelative()
    {
        bus.Idle();
        return new((0, (ushort)(LL + S)), (0, (ushort)(LL + S + 1)));
    }

    internal CpuEmulatorAddr StackRelativeIndirectY()
    {
        bus.Idle();
        byte ll = bus[(0, (ushort)(LL + S))];
        byte hh = bus[(0, (ushort)(LL + S + 1))];
        bus.Idle();
        return (CpuTriple)(rr, hh, ll) + Y;
    }
}
