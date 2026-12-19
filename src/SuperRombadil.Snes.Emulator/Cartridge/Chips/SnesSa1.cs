namespace SuperRombadil;

public class SnesSa1 : ISnesCoprocessor
{
    private readonly SnesSa1State state;
    private readonly CpuEmulatorState sa1CpuState;
    private readonly SnesSa1Bus sa1Bus;
    private readonly CpuEmulator65C816 sa1Cpu;
    private int cycleBudget;
    private bool prevSa1NmiLine;

    public bool IrqPending => ((state.Irq.Sfr & state.Irq.Sie) & 0xA0) != 0;
    public bool NmiPending => false;

    public SnesSa1(SnesCartridge cartridge)
    {
        state = new SnesSa1State(cartridge);
        sa1CpuState = new CpuEmulatorState();
        sa1Bus = new SnesSa1Bus(state, SyncSa1Interrupts);
        sa1Cpu = new CpuEmulator65C816(sa1CpuState, sa1Bus);
        Reset();
    }

    public void Reset()
    {
        state.Reset();
        sa1CpuState.Reg = default;
        sa1CpuState.ClearControl();
        sa1Bus.ResetCycles();
        cycleBudget = 0;
        prevSa1NmiLine = false;
    }

    public void ClearNmi()
    {
    }

    public void ObserveDmaRegister(ushort addr, byte value)
    {
    }

    public void SaveState(BinaryWriter w)
    {
        state.SaveState(w);
        sa1CpuState.SaveState(w);
        w.Write(sa1Bus.Cycles);
        w.Write(cycleBudget);
        w.Write(prevSa1NmiLine);
    }

    public void LoadState(BinaryReader r)
    {
        state.LoadState(r);
        sa1CpuState.LoadState(r);
        sa1Bus.SetCycles(r.ReadInt64());
        cycleBudget = r.ReadInt32();
        prevSa1NmiLine = r.ReadBoolean();
    }

    public void Step(int masterCycles)
    {
        StepTimer(masterCycles);

        if ((state.Irq.Ccnt & 0x60) != 0)
            return;

        cycleBudget += masterCycles;

        while (cycleBudget > 0 && (state.Irq.Ccnt & 0x60) == 0)
        {
            long before = sa1Bus.Cycles;
            sa1Cpu.Step();
            int elapsed = (int)(sa1Bus.Cycles - before);
            cycleBudget -= elapsed > 0 ? elapsed : 2;
        }
    }

    public bool TryRead(byte bank, ushort addr, byte openBus, out byte value)
    {
        if (bank == 0x00 && TryReadSnesVector(addr, out value))
            return true;

        byte lowBank = (byte)(bank & 0x7F);

        if (lowBank < 0x40)
        {
            if (addr is >= 0x2200 and <= 0x23FF)
            {
                value = ReadSnesIo(addr, openBus);
                return true;
            }

            if (addr is >= 0x3000 and <= 0x37FF)
            {
                value = state.Iram[addr & 0x7FF];
                return true;
            }

            if (addr is >= 0x6000 and <= 0x7FFF)
            {
                value = state.ReadBwRam(((state.Bw.Bmaps & 0x1F) << 13) | (addr & 0x1FFF));
                return true;
            }

            if (addr >= 0x8000)
            {
                value = state.ReadRomMapped(bank, addr);
                return true;
            }
        }
        else if (bank is >= 0x40 and <= 0x4F)
        {
            int bwOff = ((bank & 3) << 16) | addr;
            value = state.Dma.Cc1Active ? SnesSa1Dma.ReadCc1Byte(state, bwOff) : state.ReadBwRam(bwOff);
            return true;
        }
        else if (bank >= 0xC0)
        {
            value = state.ReadRomMapped(bank, addr);
            return true;
        }

        value = 0;
        return false;
    }

    public bool TryReadDma(byte bank, ushort addr, byte openBus, out byte value) =>
        TryRead(bank, addr, openBus, out value);

    public bool TryWrite(byte bank, ushort addr, byte value)
    {
        byte lowBank = (byte)(bank & 0x7F);

        if (lowBank < 0x40)
        {
            if (addr is >= 0x2200 and <= 0x23FF)
            {
                WriteSnesIo(addr, value);
                return true;
            }

            if (addr is >= 0x3000 and <= 0x37FF)
            {
                state.WriteIram(addr & 0x7FF, value, fromSnes: true);
                return true;
            }

            if (addr is >= 0x6000 and <= 0x7FFF)
            {
                state.WriteBwRam(((state.Bw.Bmaps & 0x1F) << 13) | (addr & 0x1FFF), value, checkProtection: true);
                return true;
            }

            return addr >= 0x8000;
        }

        if (bank is >= 0x40 and <= 0x4F)
        {
            state.WriteBwRam(((bank & 3) << 16) | addr, value, checkProtection: true);
            return true;
        }

        return bank >= 0xC0;
    }

    private bool TryReadSnesVector(ushort addr, out byte value)
    {
        if ((state.Irq.Scnt & 0x10) != 0)
        {
            if (addr == 0xFFEA) { value = (byte)state.Extra.Vectors.Snv; return true; }
            if (addr == 0xFFEB) { value = (byte)(state.Extra.Vectors.Snv >> 8); return true; }
        }

        if ((state.Irq.Scnt & 0x40) != 0)
        {
            if (addr == 0xFFEE) { value = (byte)state.Extra.Vectors.Siv; return true; }
            if (addr == 0xFFEF) { value = (byte)(state.Extra.Vectors.Siv >> 8); return true; }
        }

        value = 0;
        return false;
    }

    private byte ReadSnesIo(ushort addr, byte openBus) => addr switch
    {
        0x2300 => (byte)((state.Irq.Sfr & 0xA0) | (state.Irq.Scnt & 0x5F)),
        0x230E => 0x01,
        _ => openBus,
    };

    private void WriteSnesIo(ushort addr, byte value)
    {
        if (addr is >= 0x2231 and <= 0x2237)
        {
            SnesSa1Dma.WriteSharedDmaReg(state, addr, value);
            SyncSa1Interrupts();
            return;
        }

        switch (addr)
        {
            case 0x2200: WriteCcnt(value); break;
            case 0x2201: state.Irq.Sie = (byte)(value & 0xA0); break;
            case 0x2202: state.Irq.Sfr = (byte)(state.Irq.Sfr & ~(value & 0xA0)); break;
            case 0x2203: state.Extra.Vectors.Crv = (ushort)((state.Extra.Vectors.Crv & 0xFF00) | value); break;
            case 0x2204: state.Extra.Vectors.Crv = (ushort)((state.Extra.Vectors.Crv & 0x00FF) | (value << 8)); break;
            case 0x2205: state.Extra.Vectors.Cnv = (ushort)((state.Extra.Vectors.Cnv & 0xFF00) | value); break;
            case 0x2206: state.Extra.Vectors.Cnv = (ushort)((state.Extra.Vectors.Cnv & 0x00FF) | (value << 8)); break;
            case 0x2207: state.Extra.Vectors.Civ = (ushort)((state.Extra.Vectors.Civ & 0xFF00) | value); break;
            case 0x2208: state.Extra.Vectors.Civ = (ushort)((state.Extra.Vectors.Civ & 0x00FF) | (value << 8)); break;
            case 0x2220: state.Mmc[0] = (byte)(value & 0x87); break;
            case 0x2221: state.Mmc[1] = (byte)(value & 0x87); break;
            case 0x2222: state.Mmc[2] = (byte)(value & 0x87); break;
            case 0x2223: state.Mmc[3] = (byte)(value & 0x87); break;
            case 0x2224: state.Bw.Bmaps = (byte)(value & 0x1F); break;
            case 0x2226: state.Bw.Sbwe = (byte)(value & 0x80); break;
            case 0x2228: state.Bw.Bwpa = (byte)(value & 0x0F); break;
            case 0x2229: state.Irq.Siwp = value; break;
        }
    }

    private void WriteCcnt(byte value)
    {
        bool wasReset = (state.Irq.Ccnt & 0x20) != 0;
        bool nowReset = (value & 0x20) != 0;
        state.Irq.Ccnt = value;

        if ((value & 0x10) != 0)
            state.Irq.Cfr |= 0x10;

        if ((value & 0x80) != 0)
            state.Irq.Cfr |= 0x80;

        if (wasReset && !nowReset)
        {
            sa1Cpu.Reset();
            cycleBudget = 0;
            prevSa1NmiLine = false;
        }

        SyncSa1Interrupts();
    }

    private void SyncSa1Interrupts()
    {
        bool nmiLine = (state.Irq.Cfr & state.Irq.Cie & 0x10) != 0;

        if (nmiLine && !prevSa1NmiLine)
            sa1Cpu.TriggerNmi();

        prevSa1NmiLine = nmiLine;
        sa1Cpu.SetIrq((state.Irq.Cfr & state.Irq.Cie & 0xE0) != 0);
    }

    private void StepTimer(int masterCycles)
    {
        ref var t = ref state.Extra.Timer;
        int total = t.DotAccum + masterCycles;
        int dots = total >> 2;
        t.DotAccum = (byte)(total & 3);

        if (dots == 0)
            return;

        if ((t.Tmc & 3) == 0)
        {
            if ((t.Tmc & 0x80) != 0)
            {
                int counter = (((t.Vpos << 9) | t.Hpos) + dots) & 0x3FFFF;
                t.Hpos = (ushort)(counter & 0x1FF);
                t.Vpos = (ushort)(counter >> 9);
            }
            else
            {
                int h = t.Hpos + dots;

                if (h < 341)
                    t.Hpos = (ushort)h;
                else
                {
                    int v = t.Vpos + (h / 341);
                    t.Hpos = (ushort)(h % 341);
                    t.Vpos = (ushort)(v >= 262 ? v % 262 : v);
                }
            }

            return;
        }

        for (int i = 0; i < dots; i++)
            StepOneDot();
    }

    private void StepOneDot()
    {
        ref var t = ref state.Extra.Timer;

        if ((t.Tmc & 0x80) != 0)
        {
            int counter = (((t.Vpos << 9) | t.Hpos) + 1) & 0x3FFFF;
            t.Hpos = (ushort)(counter & 0x1FF);
            t.Vpos = (ushort)(counter >> 9);
            int target = (t.Vcnt << 9) | t.Hcnt;

            if ((t.Tmc & 3) != 0 && counter == target)
                TriggerTimerIrq();

            return;
        }

        t.Hpos++;

        if (t.Hpos >= 341)
        {
            t.Hpos = 0;
            t.Vpos++;

            if (t.Vpos >= 262)
                t.Vpos = 0;
        }

        bool fire = (t.Tmc & 3) switch
        {
            1 => t.Hpos == t.Hcnt,
            2 => t.Vpos == t.Vcnt && t.Hpos == 0,
            3 => t.Hpos == t.Hcnt && t.Vpos == t.Vcnt,
            _ => false,
        };

        if (fire)
            TriggerTimerIrq();
    }

    private void TriggerTimerIrq()
    {
        state.Irq.Cfr |= 0x40;
        SyncSa1Interrupts();
    }
}
