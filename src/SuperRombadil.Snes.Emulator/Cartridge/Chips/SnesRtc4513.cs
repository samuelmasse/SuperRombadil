namespace SuperRombadil;

public partial class SnesRtc4513
{
    private const int MasterCyclesPerSecond = 21_477_272;
    private const ushort FlagBatteryFailure = 0x001;
    private const ushort FlagResync = 0x002;
    private const ushort FlagHold = 0x004;
    private const ushort FlagHoldTick = 0x008;
    private const ushort FlagCalendar = 0x010;
    private const ushort FlagPause = 0x020;
    private const ushort FlagStop = 0x040;
    private const ushort FlagHour24 = 0x080;
    private const ushort FlagTest = 0x100;

    private static readonly int[] DaysInMonth = [31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31];

    private RtcTime time;
    private RtcIo io;
    private ushort ctrlFlags;
    private byte regE;
    private int cycleAccum;

    public SnesRtc4513()
    {
        DateTime now = DateTime.Now;
        time = new()
        {
            Second = (byte)now.Second,
            Minute = (byte)now.Minute,
            Hour = (byte)now.Hour,
            Day = (byte)now.Day,
            Month = (byte)now.Month,
            Year = (byte)(now.Year % 100),
            Weekday = (byte)now.DayOfWeek,
        };
        ctrlFlags = FlagCalendar | FlagHour24;
        Reset();
    }

    public void Reset()
    {
        io = default;
        SetFlag(FlagResync | FlagPause | FlagTest, false);
        cycleAccum = 0;
    }

    public void Step(int masterCycles)
    {
        if (io.WaitCycles > 0)
        {
            io.WaitCycles -= masterCycles;

            if (io.WaitCycles <= 0)
            {
                io.WaitCycles = 0;
                io.Ready = true;
            }
        }

        cycleAccum += masterCycles;

        if (cycleAccum < MasterCyclesPerSecond)
            return;

        cycleAccum -= MasterCyclesPerSecond;

        if (HasFlag(FlagStop) || HasFlag(FlagPause))
            return;

        if (HasFlag(FlagHold))
        {
            SetFlag(FlagHoldTick, true);
            return;
        }

        SetFlag(FlagResync, true);
        TickSecond();
    }

    public byte Read(ushort addr, byte openBus)
    {
        switch (addr & 3)
        {
            case 0: return io.ChipSelect;
            case 1:
                if (io.ChipSelect != 1 || !io.Ready)
                    return 0;

                if (io.State == 2)
                    return io.Mdr;

                if (io.State != 3)
                    return 0;

                StartWait();
                byte val = ReadReg(io.Offset);
                io.Offset = (byte)((io.Offset + 1) & 0x0F);
                return val;
            case 2: return io.Ready ? (byte)0x80 : (byte)0x00;
            default: return openBus;
        }
    }

    public void Write(ushort addr, byte value)
    {
        byte nibble = (byte)(value & 0x0F);

        if ((addr & 3) == 0)
        {
            io.ChipSelect = nibble;

            if (io.ChipSelect != 1)
            {
                io.State = 0;
                io.Offset = 0;
                SetFlag(FlagResync | FlagPause | FlagTest, false);
            }

            io.Ready = true;
            io.WaitCycles = 0;
            return;
        }

        if ((addr & 3) != 1 || io.ChipSelect != 1 || !io.Ready)
            return;

        WriteDataPort(nibble);
    }

    private void WriteDataPort(byte nibble)
    {
        if (io.State == 0)
        {
            if (nibble is not (0x03 or 0x0C))
                return;

            io.State = 1;
            io.Mdr = nibble;
            StartWait();
            return;
        }

        if (io.State == 1)
        {
            io.State = io.Mdr == 0x03 ? (byte)2 : (byte)3;
            io.Offset = nibble;
            io.Mdr = nibble;
            StartWait();
            return;
        }

        if (io.State == 2)
        {
            WriteReg(io.Offset, nibble);
            io.Offset = (byte)((io.Offset + 1) & 0x0F);
            io.Mdr = nibble;
            StartWait();
        }
    }

    private void StartWait()
    {
        io.Ready = false;
        io.WaitCycles = 80;
    }

    private byte ReadReg(byte reg)
    {
        int wrap = HasFlag(FlagResync) ? 8 : 0;

        return reg switch
        {
            0 => (byte)(time.Second % 10),
            1 => (byte)((time.Second / 10) | (HasFlag(FlagBatteryFailure) ? 8 : 0)),
            2 => (byte)(time.Minute % 10),
            3 => (byte)((time.Minute / 10) | wrap),
            4 => (byte)(GetDisplayHour() % 10),
            5 => (byte)((GetDisplayHour() / 10) | (!HasFlag(FlagHour24) && time.Hour >= 12 ? 4 : 0) | wrap),
            6 => (byte)(time.Day % 10),
            7 => (byte)((time.Day / 10) | ((time.UserRam & 1) << 2) | wrap),
            8 => (byte)(time.Month % 10),
            9 => (byte)((time.Month / 10) | ((time.UserRam >> 1) << 1) | wrap),
            10 => (byte)(time.Year % 10),
            11 => (byte)(time.Year / 10),
            12 => (byte)(time.Weekday | wrap),
            13 => (byte)((HasFlag(FlagHold) ? 1 : 0) | (HasFlag(FlagCalendar) ? 2 : 0)),
            14 => regE,
            _ => (byte)((HasFlag(FlagPause) ? 1 : 0) | (HasFlag(FlagStop) ? 2 : 0)
                | (HasFlag(FlagHour24) ? 4 : 0) | (HasFlag(FlagTest) ? 8 : 0)),
        };
    }

    private void WriteReg(byte reg, byte data)
    {
        switch (reg)
        {
            case 0: time.Second = (byte)(((time.Second / 10) * 10) + Math.Min(9, (int)data)); break;
            case 1:
                time.Second = (byte)(((data & 7) * 10) + (time.Second % 10));
                SetFlag(FlagBatteryFailure, (data & 8) != 0);
                break;
            case 2: time.Minute = (byte)(((time.Minute / 10) * 10) + Math.Min(9, (int)data)); break;
            case 3: time.Minute = (byte)(((data & 7) * 10) + (time.Minute % 10)); break;
            case 4: time.Hour = (byte)(((time.Hour / 10) * 10) + Math.Min(9, (int)data)); break;
            case 5: time.Hour = (byte)(((data & 3) * 10) + (time.Hour % 10)); break;
            case 6: time.Day = (byte)(((time.Day / 10) * 10) + Math.Min(9, (int)data)); break;
            case 7:
                time.Day = (byte)(((data & 3) * 10) + (time.Day % 10));
                time.UserRam = (byte)((time.UserRam & 6) | ((data >> 2) & 1));
                break;
            case 8: time.Month = (byte)(((time.Month / 10) * 10) + Math.Min(9, (int)data)); break;
            case 9:
                time.Month = (byte)(((data & 1) * 10) + (time.Month % 10));
                time.UserRam = (byte)((time.UserRam & 1) | ((data & 6)));
                break;
            case 10: time.Year = (byte)(((time.Year / 10) * 10) + Math.Min(9, (int)data)); break;
            case 11: time.Year = (byte)((Math.Min(9, (int)data) * 10) + (time.Year % 10)); break;
            case 12: time.Weekday = (byte)(data & 7); break;
            case 13: WriteRegD(data); break;
            case 14: regE = data; break;
            case 15: WriteRegF(data); break;
        }
    }

    private void WriteRegD(byte data)
    {
        bool wasHold = HasFlag(FlagHold);
        SetFlag(FlagHold, (data & 1) != 0);
        SetFlag(FlagCalendar, (data & 2) != 0);

        if ((data & 8) != 0)
        {
            if (time.Second >= 30)
                TickMinute();

            time.Second = 0;
        }

        if (wasHold && !HasFlag(FlagHold) && HasFlag(FlagHoldTick))
        {
            SetFlag(FlagHoldTick, false);
            TickSecond();
        }
    }

    private void WriteRegF(byte data)
    {
        SetFlag(FlagPause, (data & 1) != 0);
        SetFlag(FlagStop, (data & 2) != 0);
        SetFlag(FlagHour24, (data & 4) != 0);
        SetFlag(FlagTest, (data & 8) != 0);

        if (HasFlag(FlagPause))
            time.Second = 0;
    }

    private int GetDisplayHour()
    {
        if (HasFlag(FlagHour24))
            return time.Hour;

        int h = time.Hour % 12;
        return h == 0 ? 12 : h;
    }

    private void TickSecond()
    {
        if (++time.Second < 60)
            return;

        time.Second = 0;
        TickMinute();
    }

    private void TickMinute()
    {
        if (++time.Minute < 60)
            return;

        time.Minute = 0;

        if (++time.Hour < 24)
            return;

        time.Hour = 0;

        if (!HasFlag(FlagCalendar))
            return;

        time.Weekday = (byte)((time.Weekday + 1) % 7);
        int monthIdx = Math.Clamp(time.Month - 1, 0, 11);
        int days = DaysInMonth[monthIdx];

        if (monthIdx == 1 && (time.Year & 3) == 0)
            days = 29;

        if (++time.Day <= days)
            return;

        time.Day = 1;

        if (++time.Month <= 12)
            return;

        time.Month = 1;
        time.Year = (byte)((time.Year + 1) % 100);
    }

    private bool HasFlag(ushort mask) => (ctrlFlags & mask) != 0;

    private void SetFlag(ushort mask, bool value) =>
        ctrlFlags = value ? (ushort)(ctrlFlags | mask) : (ushort)(ctrlFlags & ~mask);

    private struct RtcTime
    {
        public byte Second;
        public byte Minute;
        public byte Hour;
        public byte Day;
        public byte Month;
        public byte Year;
        public byte Weekday;
        public byte UserRam;
    }

    private struct RtcIo
    {
        public byte ChipSelect;
        public byte State;
        public byte Offset;
        public byte Mdr;
        public bool Ready;
        public int WaitCycles;
    }
}
