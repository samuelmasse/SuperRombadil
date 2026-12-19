namespace SuperRombadil;

public partial class SnesPpuState
{
    private readonly SnesPpuBgConfig[] bgs = new SnesPpuBgConfig[4];
    private DisplayRegs display;
    private Mode7Regs mode7;
    private WindowRegs window;
    private ColorMathRegs colorMath;
    private StatusRegs status;

    public SnesPpuBgConfig[] Bgs => bgs;
    public bool ForceBlank => display.ForceBlank;
    public int Brightness => display.Brightness;
    public int BgMode => display.BgMode;
    public bool Bg3Priority => display.Bg3Priority;
    public byte Obsel => display.Obsel;
    public int MosaicSize => display.MosaicSize;
    public bool Interlace => display.Interlace;
    public bool Overscan => display.Overscan;
    public bool PseudoHires => display.PseudoHires;
    public bool ExtBg => display.ExtBg;
    public bool OddFrame => status.OddFrame;
    public byte Tm => display.Tm;
    public byte Ts => display.Ts;
    public byte Tmw => display.Tmw;
    public byte Tsw => display.Tsw;
    public byte M7Sel => mode7.Sel;
    public short M7A => mode7.A;
    public short M7B => mode7.B;
    public short M7C => mode7.C;
    public short M7D => mode7.D;
    public short M7X => mode7.X;
    public short M7Y => mode7.Y;
    public short M7Hofs => mode7.Hofs;
    public short M7Vofs => mode7.Vofs;
    public byte W12Sel => window.W12Sel;
    public byte W34Sel => window.W34Sel;
    public byte WObjSel => window.WObjSel;
    public byte Wh0 => window.Wh0;
    public byte Wh1 => window.Wh1;
    public byte Wh2 => window.Wh2;
    public byte Wh3 => window.Wh3;
    public byte WBgLog => window.WBgLog;
    public byte WObjLog => window.WObjLog;
    public byte Cgwsel => colorMath.Cgwsel;
    public byte Cgadsub => colorMath.Cgadsub;
    public ushort FixedColor => (ushort)(colorMath.FixedR | (colorMath.FixedG << 5) | (colorMath.FixedB << 10));

    public void Reset()
    {
        bgs.AsSpan().Clear();
        display = new() { ForceBlank = true, MosaicSize = 1 };
        mode7 = default;
        window = default;
        colorMath = default;
        status = default;
    }

    public void BeginFrame(bool oddFrame)
    {
        status.OddFrame = oddFrame;

        if (!display.ForceBlank)
        {
            status.RangeOver = false;
            status.TimeOver = false;
        }
    }

    public void SetSpriteOverflow(bool rangeOver, bool timeOver)
    {
        status.RangeOver |= rangeOver;
        status.TimeOver |= timeOver;
    }

    public void LatchCounters(int dot, int scanline)
    {
        status.LatchedH = (ushort)dot;
        status.LatchedV = (ushort)scanline;
        status.CountersLatched = true;
    }

    public void WriteRegister(byte reg, byte value, SnesPpuMemory mem)
    {
        if (reg <= 0x14)
            WriteBgOrDisplay(reg, value, mem);
        else if (reg <= 0x22)
            WriteVramMode7OrCgram(reg, value, mem);
        else WriteWindowOrColorMath(reg, value);
    }

    public byte ReadRegister(byte reg, byte openBus, int dot, int scanline, SnesPpuMemory mem)
    {
        switch (reg)
        {
            case 0x34: status.Ppu1OpenBus = (byte)mode7.Multiply; return status.Ppu1OpenBus;
            case 0x35: status.Ppu1OpenBus = (byte)(mode7.Multiply >> 8); return status.Ppu1OpenBus;
            case 0x36: status.Ppu1OpenBus = (byte)(mode7.Multiply >> 16); return status.Ppu1OpenBus;
            case 0x37: LatchCounters(dot, scanline); return openBus;
            case 0x38: status.Ppu1OpenBus = mem.ReadOamData(); return status.Ppu1OpenBus;
            case 0x39: status.Ppu1OpenBus = mem.ReadVramDataLow(); return status.Ppu1OpenBus;
            case 0x3A: status.Ppu1OpenBus = mem.ReadVramDataHigh(); return status.Ppu1OpenBus;
            case 0x3B: status.Ppu2OpenBus = mem.ReadCgramData(status.Ppu2OpenBus); return status.Ppu2OpenBus;
            case 0x3C: return ReadCounter(status.LatchedH, ref status.HToggle);
            case 0x3D: return ReadCounter(status.LatchedV, ref status.VToggle);
            case 0x3E:
                byte stat77 = (byte)((status.TimeOver ? 0x80 : 0) | (status.RangeOver ? 0x40 : 0));
                status.Ppu1OpenBus = (byte)(stat77 | (status.Ppu1OpenBus & 0x10) | 0x01);
                return status.Ppu1OpenBus;
            case 0x3F:
                byte stat78 = (byte)((status.OddFrame ? 0x80 : 0) | (status.CountersLatched ? 0x40 : 0));
                status.Ppu2OpenBus = (byte)(stat78 | (status.Ppu2OpenBus & 0x20) | 0x01);
                status.CountersLatched = false;
                status.HToggle = false;
                status.VToggle = false;
                return status.Ppu2OpenBus;
            default:
                return openBus;
        }
    }

    private byte ReadCounter(ushort value, ref bool toggle)
    {
        if (!toggle)
        {
            toggle = true;
            status.Ppu2OpenBus = (byte)value;
            return status.Ppu2OpenBus;
        }

        toggle = false;
        status.Ppu2OpenBus = (byte)((status.Ppu2OpenBus & 0xFE) | ((value >> 8) & 1));
        return status.Ppu2OpenBus;
    }

    private void WriteBgOrDisplay(byte reg, byte value, SnesPpuMemory mem)
    {
        switch (reg)
        {
            case 0x00:
                display.ForceBlank = (value & 0b1000_0000) != 0;
                display.Brightness = value & 0x0F;
                break;
            case 0x01: display.Obsel = value; break;
            case 0x02: mem.WriteOamAddrLow(value); break;
            case 0x03: mem.WriteOamAddrHigh(value); break;
            case 0x04: mem.WriteOamData(value); break;
            case 0x05:
                display.BgMode = value & 0b111;
                display.Bg3Priority = (value & 0b0000_1000) != 0;

                for (int i = 0; i < 4; i++)
                    bgs[i].LargeTile = (value & (0x10 << i)) != 0;
                break;
            case 0x06:
                display.MosaicSize = (value >> 4) + 1;

                for (int i = 0; i < 4; i++)
                    bgs[i].Mosaic = (value & (1 << i)) != 0;
                break;
            case 0x07: case 0x08: case 0x09: case 0x0A:
                int bgIdx = reg - 0x07;
                bgs[bgIdx].TilemapBase = (ushort)((value & 0b1111_1100) << 8);
                bgs[bgIdx].MapSize = (byte)(value & 0b11);
                break;
            case 0x0B:
                bgs[0].CharBase = (ushort)((value & 0x0F) << 12);
                bgs[1].CharBase = (ushort)((value & 0xF0) << 8);
                break;
            case 0x0C:
                bgs[2].CharBase = (ushort)((value & 0x0F) << 12);
                bgs[3].CharBase = (ushort)((value & 0xF0) << 8);
                break;
            default:
                WriteBgScroll(reg, value);
                break;
        }
    }

    private void WriteBgScroll(byte reg, byte value)
    {
        int bg = (reg - 0x0D) >> 1;
        bool isV = ((reg - 0x0D) & 1) != 0;

        if (!isV)
        {
            bgs[bg].Hofs = (ushort)((value << 8) | (display.BgLatch & ~7) | (display.BgHofsLatch & 7));
            display.BgLatch = value;
            display.BgHofsLatch = value;

            if (bg == 0)
            {
                mode7.Hofs = SignExtend13((value << 8) | mode7.Latch);
                mode7.Latch = value;
            }
        }
        else
        {
            bgs[bg].Vofs = (ushort)((value << 8) | display.BgLatch);
            display.BgLatch = value;

            if (bg == 0)
            {
                mode7.Vofs = SignExtend13((value << 8) | mode7.Latch);
                mode7.Latch = value;
            }
        }
    }

    private void WriteVramMode7OrCgram(byte reg, byte value, SnesPpuMemory mem)
    {
        switch (reg)
        {
            case 0x15: mem.WriteVramControl(value); break;
            case 0x16: mem.WriteVramAddrLow(value); break;
            case 0x17: mem.WriteVramAddrHigh(value); break;
            case 0x18: mem.WriteVramDataLow(value); break;
            case 0x19: mem.WriteVramDataHigh(value); break;
            case 0x1A: mode7.Sel = value; break;
            case 0x1B: mode7.A = WriteM7Word(value); mode7.Multiply = mode7.A * (sbyte)(mode7.B >> 8); break;
            case 0x1C: mode7.B = WriteM7Word(value); mode7.Multiply = mode7.A * (sbyte)(mode7.B >> 8); break;
            case 0x1D: mode7.C = WriteM7Word(value); break;
            case 0x1E: mode7.D = WriteM7Word(value); break;
            case 0x1F: mode7.X = SignExtend13(WriteM7Word(value)); break;
            case 0x20: mode7.Y = SignExtend13(WriteM7Word(value)); break;
            case 0x21: mem.WriteCgramAddr(value); break;
            case 0x22: mem.WriteCgramData(value); break;
        }
    }

    private void WriteWindowOrColorMath(byte reg, byte value)
    {
        switch (reg)
        {
            case 0x23: window.W12Sel = value; break;
            case 0x24: window.W34Sel = value; break;
            case 0x25: window.WObjSel = value; break;
            case 0x26: window.Wh0 = value; break;
            case 0x27: window.Wh1 = value; break;
            case 0x28: window.Wh2 = value; break;
            case 0x29: window.Wh3 = value; break;
            case 0x2A: window.WBgLog = value; break;
            case 0x2B: window.WObjLog = value; break;
            case 0x2C: display.Tm = value; break;
            case 0x2D: display.Ts = value; break;
            case 0x2E: display.Tmw = value; break;
            case 0x2F: display.Tsw = value; break;
            case 0x30: colorMath.Cgwsel = value; break;
            case 0x31: colorMath.Cgadsub = value; break;
            case 0x32:
                byte intensity = (byte)(value & 0x1F);

                if ((value & 0b0010_0000) != 0) colorMath.FixedR = intensity;
                if ((value & 0b0100_0000) != 0) colorMath.FixedG = intensity;
                if ((value & 0b1000_0000) != 0) colorMath.FixedB = intensity;
                break;
            case 0x33:
                display.Interlace = (value & 0b0000_0001) != 0;
                display.Overscan = (value & 0b0000_0100) != 0;
                display.PseudoHires = (value & 0b0000_1000) != 0;
                display.ExtBg = (value & 0b0100_0000) != 0;
                break;
        }
    }

    private short WriteM7Word(byte value)
    {
        short res = (short)((value << 8) | mode7.Latch);
        mode7.Latch = value;
        return res;
    }

    private static short SignExtend13(int value) => (short)((value & 0x1000) != 0 ? (value | ~0x1FFF) : (value & 0x1FFF));

    private struct DisplayRegs
    {
        public bool ForceBlank;
        public int Brightness;
        public int BgMode;
        public bool Bg3Priority;
        public byte Obsel;
        public int MosaicSize;
        public byte BgLatch;
        public byte BgHofsLatch;
        public byte Tm;
        public byte Ts;
        public byte Tmw;
        public byte Tsw;
        public bool Interlace;
        public bool Overscan;
        public bool PseudoHires;
        public bool ExtBg;
    }

    private struct Mode7Regs
    {
        public byte Sel;
        public byte Latch;
        public short A;
        public short B;
        public short C;
        public short D;
        public short X;
        public short Y;
        public short Hofs;
        public short Vofs;
        public int Multiply;
    }

    private struct WindowRegs
    {
        public byte W12Sel;
        public byte W34Sel;
        public byte WObjSel;
        public byte Wh0;
        public byte Wh1;
        public byte Wh2;
        public byte Wh3;
        public byte WBgLog;
        public byte WObjLog;
    }

    private struct ColorMathRegs
    {
        public byte Cgwsel;
        public byte Cgadsub;
        public byte FixedR;
        public byte FixedG;
        public byte FixedB;
    }

    private struct StatusRegs
    {
        public bool OddFrame;
        public bool RangeOver;
        public bool TimeOver;
        public bool CountersLatched;
        public ushort LatchedH;
        public ushort LatchedV;
        public bool HToggle;
        public bool VToggle;
        public byte Ppu1OpenBus;
        public byte Ppu2OpenBus;
    }
}
