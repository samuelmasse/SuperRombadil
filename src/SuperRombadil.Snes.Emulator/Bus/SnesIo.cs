namespace SuperRombadil;

public class SnesIo(CpuEmulatorState cpuState, SnesController controller1, SnesController controller2)
{
    private IoRegisters regs;
    private TimingState timing;

    public bool FastRom => regs.FastRom;
    public byte HdmaEnable => regs.HdmaEnable;
    public int Scanline => timing.Scanline;
    public int HClock => timing.HClock;
    public int Dot => timing.HClock >> 2;
    public bool OddFrame => timing.OddFrame;
    public bool InVBlank => timing.InVBlank;
    public bool InHBlank => timing.HClock < 88 || timing.HClock >= 1096;

    public void Reset()
    {
        regs = default;
        regs.WrIo = 0xFF;
        regs.WrMpyA = 0xFF;
        regs.WrDiv = 0xFFFF;
        regs.HTime = 0x1FF;
        regs.VTime = 0x1FF;
        timing = default;
        controller1.Reset();
        controller2.Reset();
    }

    public byte ReadRegister(ushort addr, byte openBus)
    {
        return addr switch
        {
            0x4016 => (byte)((openBus & 0b1111_1100) | controller1.ReadSerial()),
            0x4017 => (byte)((openBus & 0b1110_0000) | 0b0001_1100 | controller2.ReadSerial()),
            0x4210 => ReadRdnmi(openBus),
            0x4211 => ReadTimeup(openBus),
            0x4212 => ReadHvbjoy(openBus),
            0x4213 => regs.WrIo,
            0x4214 => (byte)regs.RdDiv,
            0x4215 => (byte)(regs.RdDiv >> 8),
            0x4216 => (byte)regs.RdMpy,
            0x4217 => (byte)(regs.RdMpy >> 8),
            0x4218 => (byte)regs.Joy1,
            0x4219 => (byte)(regs.Joy1 >> 8),
            0x421A => (byte)regs.Joy2,
            0x421B => (byte)(regs.Joy2 >> 8),
            0x421C or 0x421D or 0x421E or 0x421F => 0,
            _ => openBus,
        };
    }

    public byte WriteRegister(ushort addr, byte value, SnesPpu ppu)
    {
        switch (addr)
        {
            case 0x4016:
                bool strobe = (value & 1) != 0;
                controller1.WriteStrobe(strobe);
                controller2.WriteStrobe(strobe);
                return 0;
            case 0x4200:
                WriteNmitimen(value);
                return 0;
            case 0x4201:
                if ((regs.WrIo & 0b1000_0000) != 0 && (value & 0b1000_0000) == 0)
                    ppu.LatchCounters(Dot, timing.Scanline);

                regs.WrIo = value;
                return 0;
            case 0x4202: regs.WrMpyA = value; return 0;
            case 0x4203: regs.RdMpy = (ushort)(regs.WrMpyA * value); return 0;
            case 0x4204: regs.WrDiv = (ushort)((regs.WrDiv & 0xFF00) | value); return 0;
            case 0x4205: regs.WrDiv = (ushort)((regs.WrDiv & 0x00FF) | (value << 8)); return 0;
            case 0x4206: Divide(value); return 0;
            case 0x4207: regs.HTime = (ushort)((regs.HTime & 0x100) | value); return 0;
            case 0x4208: regs.HTime = (ushort)((regs.HTime & 0x0FF) | ((value & 1) << 8)); return 0;
            case 0x4209: regs.VTime = (ushort)((regs.VTime & 0x100) | value); return 0;
            case 0x420A: regs.VTime = (ushort)((regs.VTime & 0x0FF) | ((value & 1) << 8)); return 0;
            case 0x420B: return value;
            case 0x420C: regs.HdmaEnable = value; return 0;
            case 0x420D: regs.FastRom = (value & 1) != 0; return 0;
            default: return 0;
        }
    }

    public int Advance(int clocks, SnesBus bus, SnesPpu ppu, SnesDma dma)
    {
        int extraCycles = 0;
        int prevDot = timing.HClock >> 2;
        int prevClock = timing.HClock;
        timing.HClock += clocks;

        if (timing.AutoJoypadRemaining > 0)
            timing.AutoJoypadRemaining = Math.Max(0, timing.AutoJoypadRemaining - clocks);

        if (!timing.DramRefreshed && prevClock < SnesTiming.DramRefreshClock && timing.HClock >= SnesTiming.DramRefreshClock)
        {
            timing.DramRefreshed = true;
            timing.HClock += SnesTiming.DramRefreshCycles;
            extraCycles += SnesTiming.DramRefreshCycles;
        }

        int newDot = timing.HClock >> 2;
        CheckIrqRange(prevDot, newDot);

        int vBlankStart = ppu.Overscan ? 240 : 225;

        if (!timing.LineRendered && timing.Scanline >= 1 && timing.Scanline < vBlankStart && timing.HClock >= 1024)
        {
            timing.LineRendered = true;
            ppu.RenderScanline(timing.Scanline);
        }

        if (!timing.HdmaRan && timing.Scanline < vBlankStart - 1 && timing.HClock >= SnesTiming.HdmaStartClock)
        {
            timing.HdmaRan = true;
            dma.RunHdmaScanline(regs.HdmaEnable, bus);
        }

        int lineLength = GetLineLength(ppu);

        while (timing.HClock >= lineLength)
        {
            if (!timing.LineRendered && timing.Scanline >= 1 && timing.Scanline < vBlankStart)
            {
                timing.LineRendered = true;
                ppu.RenderScanline(timing.Scanline);
            }

            timing.HClock -= lineLength;
            AdvanceScanline(bus, ppu, dma);
            CheckIrqRange(0, timing.HClock >> 2);
            lineLength = GetLineLength(ppu);
        }

        return extraCycles;
    }

    private void AdvanceScanline(SnesBus bus, SnesPpu ppu, SnesDma dma)
    {
        int vBlankStart = ppu.Overscan ? 240 : 225;

        timing.Scanline++;
        timing.DramRefreshed = false;
        timing.HdmaRan = false;
        timing.LineRendered = false;

        if (timing.Scanline >= SnesTiming.ScanlinesPerFrame)
        {
            timing.Scanline = 0;
            timing.OddFrame = !timing.OddFrame;
            timing.InVBlank = false;
            regs.NmiFlag = false;
            ppu.BeginFrame(timing.OddFrame);
            dma.InitHdma(regs.HdmaEnable, bus);
        }
        else if (timing.Scanline == vBlankStart)
        {
            timing.InVBlank = true;
            SetNmiFlag();
            ppu.EnterVBlank();

            if (regs.AutoJoypad)
            {
                regs.Joy1 = controller1.CurrentMask;
                regs.Joy2 = controller2.CurrentMask;
                timing.AutoJoypadRemaining = SnesTiming.AutoJoypadCycles;
            }
        }

        CheckScanlineStartIrq();
    }

    private int GetLineLength(SnesPpu ppu) =>
        timing.Scanline == 240 && timing.OddFrame && !ppu.Interlace
            ? SnesTiming.ShortScanlineMasterCycles
            : SnesTiming.MasterCyclesPerScanline;

    private void CheckScanlineStartIrq()
    {
        if (regs.IrqMode == 2 && timing.Scanline == regs.VTime)
            TriggerIrq();
        else if (regs.IrqMode == 1 && regs.HTime == 0)
            TriggerIrq();
        else if (regs.IrqMode == 3 && timing.Scanline == regs.VTime && regs.HTime == 0)
            TriggerIrq();
    }

    private void CheckIrqRange(int prevDot, int newDot)
    {
        if (regs.IrqMode is not (1 or 3))
            return;

        if (regs.IrqMode == 3 && timing.Scanline != regs.VTime)
            return;

        if (regs.HTime > prevDot && regs.HTime <= newDot)
            TriggerIrq();
    }

    private void TriggerIrq()
    {
        regs.IrqFlag = true;
        cpuState.IrqPending = true;
    }

    private void SetNmiFlag()
    {
        bool prevOut = regs.NmiEnabled && regs.NmiFlag;
        regs.NmiFlag = true;

        if (!prevOut && regs.NmiEnabled)
            cpuState.NmiPending = true;
    }

    private void WriteNmitimen(byte value)
    {
        bool prevOut = regs.NmiEnabled && regs.NmiFlag;
        regs.NmiEnabled = (value & 0b1000_0000) != 0;
        regs.IrqMode = (byte)((value >> 4) & 0b11);
        regs.AutoJoypad = (value & 0b0000_0001) != 0;

        if (!prevOut && regs.NmiEnabled && regs.NmiFlag)
            cpuState.NmiPending = true;

        if (regs.IrqMode == 0)
        {
            regs.IrqFlag = false;
            cpuState.IrqPending = false;
        }
    }

    private void Divide(byte divisor)
    {
        if (divisor == 0)
        {
            regs.RdDiv = 0xFFFF;
            regs.RdMpy = regs.WrDiv;
            return;
        }

        regs.RdDiv = (ushort)(regs.WrDiv / divisor);
        regs.RdMpy = (ushort)(regs.WrDiv % divisor);
    }

    private byte ReadRdnmi(byte openBus)
    {
        byte result = (byte)((regs.NmiFlag ? 0b1000_0000 : 0) | (openBus & 0b0111_0000) | 0x02);
        regs.NmiFlag = false;
        return result;
    }

    private byte ReadTimeup(byte openBus)
    {
        byte result = (byte)((regs.IrqFlag ? 0b1000_0000 : 0) | (openBus & 0b0111_1111));
        regs.IrqFlag = false;
        cpuState.IrqPending = false;
        return result;
    }

    private byte ReadHvbjoy(byte openBus)
    {
        byte value = (byte)(openBus & 0b0011_1110);

        if (timing.InVBlank)
            value |= 0b1000_0000;

        if (InHBlank)
            value |= 0b0100_0000;

        if (timing.AutoJoypadRemaining > 0)
            value |= 0b0000_0001;

        return value;
    }

    private struct IoRegisters
    {
        public bool NmiEnabled;
        public bool NmiFlag;
        public bool IrqFlag;
        public byte IrqMode;
        public bool AutoJoypad;
        public bool FastRom;
        public byte WrIo;
        public byte WrMpyA;
        public ushort WrDiv;
        public ushort RdDiv;
        public ushort RdMpy;
        public ushort HTime;
        public ushort VTime;
        public byte HdmaEnable;
        public ushort Joy1;
        public ushort Joy2;
    }

    private struct TimingState
    {
        public int Scanline;
        public int HClock;
        public bool OddFrame;
        public bool InVBlank;
        public bool DramRefreshed;
        public bool HdmaRan;
        public bool LineRendered;
        public int AutoJoypadRemaining;
    }
}
