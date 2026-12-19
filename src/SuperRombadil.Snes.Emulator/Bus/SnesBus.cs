namespace SuperRombadil;

public partial class SnesBus(SnesCartridge cartridge, SnesPpu ppu, SnesApu apu, SnesIo io, SnesDma dma) : CpuEmulatorBus
{
    private readonly byte[] wram = new byte[0x20000];
    private BusState busState;

    public byte[] Wram => wram;
    public long MasterCycles => Cycles;
    public int LastCpuCycleSpeed => busState.LastCpuCycleSpeed;

    public void Reset()
    {
        wram.AsSpan().Clear();
        busState = default;
        busState.LastCpuCycleSpeed = SnesTiming.CpuSlowCycles;
        ResetCycles();
        cartridge.Reset();
        io.Reset();
        dma.Reset();
        ppu.Reset();
        apu.Reset();
    }

    public override byte Peek(CpuTriple addr) => ReadMemory(addr.High, addr.Word, sideEffects: false);

    public void StepDmaOverhead(int masterCycles)
    {
        TickMasterClock(masterCycles);
        io.ProcessCycleBoundary(this, ppu, dma);
    }

    public byte DmaReadA(byte bank, ushort addr)
    {
        if (IsForbiddenDmaA(bank, addr))
            return busState.OpenBus;

        byte value = ReadMemoryDma(bank, addr);
        busState.OpenBus = value;
        return value;
    }

    public void DmaWriteA(byte bank, ushort addr, byte value)
    {
        busState.OpenBus = value;

        if (IsForbiddenDmaA(bank, addr))
            return;

        WriteMemory(bank, addr, value);
    }

    public byte DmaReadB(byte reg, byte aBank, ushort aAddr)
    {
        if (reg == 0x80 && IsWramAddress(aBank, aAddr))
            return busState.OpenBus;

        byte value = ReadBBus(reg, sideEffects: true);
        busState.OpenBus = value;
        return value;
    }

    public void DmaWriteB(byte reg, byte aBank, ushort aAddr, byte value)
    {
        busState.OpenBus = value;

        if (reg == 0x80 && IsWramAddress(aBank, aAddr))
            return;

        WriteBBus(reg, value);
    }

    protected override byte ReadCore(CpuTriple addr)
    {
        byte bank = addr.High;
        ushort offset = addr.Word;
        int speed = GetAccessSpeed(bank, offset);
        busState.LastCpuCycleSpeed = speed;
        TickMasterClock(speed - 4);
        byte value = ReadMemory(bank, offset, sideEffects: true);
        busState.OpenBus = value;
        io.StepAlu();
        TickMasterClock(4);
        io.ProcessCycleBoundary(this, ppu, dma);
        return value;
    }

    protected override void WriteCore(CpuTriple addr, byte value)
    {
        byte bank = addr.High;
        ushort offset = addr.Word;
        int speed = GetAccessSpeed(bank, offset);
        busState.LastCpuCycleSpeed = speed;
        TickMasterClock(speed - 4);
        busState.OpenBus = value;
        io.StepAlu();
        WriteMemory(bank, offset, value);
        TickMasterClock(4);
        io.ProcessCycleBoundary(this, ppu, dma);

        if (busState.PendingDmaMask != 0)
        {
            byte mask = busState.PendingDmaMask;
            busState.PendingDmaMask = 0;
            dma.RunGeneralDma(mask, this);
            io.SetIrqLock();
        }
    }

    protected override void IdleCore()
    {
        busState.LastCpuCycleSpeed = SnesTiming.CpuFastCycles;
        io.StepAlu();
        TickMasterClock(SnesTiming.CpuFastCycles);
        io.ProcessCycleBoundary(this, ppu, dma);
    }

    private void TickMasterClock(int clocks)
    {
        AdvanceCycles(clocks);
        busState.PendingApuMasterCycles += clocks;
        cartridge.StepCoprocessor(clocks);
        io.SyncCartridgeInterrupts(cartridge);
        io.Advance(clocks, ppu);
    }

    public void CatchUpApu()
    {
        if (busState.PendingApuMasterCycles <= 0)
            return;

        long delta = busState.PendingApuMasterCycles;
        busState.PendingApuMasterCycles = 0;
        apu.StepMasterCycles(delta);
    }

    private byte ReadMemory(byte bank, ushort addr, bool sideEffects)
    {
        if (bank is 0x7E or 0x7F)
            return wram[((bank & 1) << 16) | addr];

        if ((bank & 0x7F) < 0x40)
        {
            if (addr < 0x2000)
                return wram[addr];

            if (addr is >= 0x2100 and <= 0x21FF)
                return ReadBBus((byte)addr, sideEffects);

            if (addr is >= 0x4000 and <= 0x42FF)
                return sideEffects ? io.ReadRegister(addr, busState.OpenBus, ppu) : busState.OpenBus;

            if (addr is >= 0x4300 and <= 0x437F)
                return dma.ReadRegister(addr, busState.OpenBus);
        }

        return cartridge.Read(bank, addr, busState.OpenBus);
    }

    private byte ReadMemoryDma(byte bank, ushort addr)
    {
        if (bank is 0x7E or 0x7F)
            return wram[((bank & 1) << 16) | addr];

        if ((bank & 0x7F) < 0x40)
        {
            if (addr < 0x2000)
                return wram[addr];

            if (addr is >= 0x4000 and <= 0x42FF)
                return io.ReadRegister(addr, busState.OpenBus, ppu);
        }

        return cartridge.ReadDma(bank, addr, busState.OpenBus);
    }

    private void WriteMemory(byte bank, ushort addr, byte value)
    {
        if (bank is 0x7E or 0x7F)
        {
            wram[((bank & 1) << 16) | addr] = value;
            return;
        }

        if ((bank & 0x7F) < 0x40)
        {
            if (addr < 0x2000)
            {
                wram[addr] = value;
                return;
            }

            if (addr is >= 0x2100 and <= 0x21FF)
            {
                WriteBBus((byte)addr, value);
                return;
            }

            if (addr is >= 0x4000 and <= 0x42FF)
            {
                byte dmaMask = io.WriteRegister(addr, value, ppu);

                if (dmaMask != 0)
                    busState.PendingDmaMask = dmaMask;

                return;
            }

            if (addr is >= 0x4300 and <= 0x437F)
            {
                dma.WriteRegister(addr, value);
                cartridge.ObserveDmaRegister(addr, value);
                return;
            }
        }

        cartridge.Write(bank, addr, value);
    }

    private byte ReadBBus(byte reg, bool sideEffects)
    {
        if (reg is >= 0x40 and <= 0x7F)
        {
            if (sideEffects)
                CatchUpApu();

            return apu.ReadCpuPort(reg & 3);
        }

        if (reg == 0x80)
        {
            byte value = wram[busState.WramAddr];

            if (sideEffects)
                busState.WramAddr = (busState.WramAddr + 1) & 0x1FFFF;

            return value;
        }

        if (reg is >= 0x34 and <= 0x3F)
            return sideEffects ? ppu.ReadRegister(reg, busState.OpenBus, io.Dot, io.Scanline) : busState.OpenBus;

        return busState.OpenBus;
    }

    private void WriteBBus(byte reg, byte value)
    {
        if (reg is >= 0x40 and <= 0x7F)
        {
            CatchUpApu();
            apu.WriteCpuPort(reg & 3, value);
            return;
        }

        if (reg == 0x80)
        {
            wram[busState.WramAddr] = value;
            busState.WramAddr = (busState.WramAddr + 1) & 0x1FFFF;
            return;
        }

        if (reg == 0x81)
        {
            busState.WramAddr = (busState.WramAddr & 0x1FF00) | value;
            return;
        }

        if (reg == 0x82)
        {
            busState.WramAddr = (busState.WramAddr & 0x100FF) | (value << 8);
            return;
        }

        if (reg == 0x83)
        {
            busState.WramAddr = (busState.WramAddr & 0x0FFFF) | ((value & 1) << 16);
            return;
        }

        if (reg <= 0x33)
        {
            ppu.CatchUpScanline(io.Scanline, io.Dot);
            ppu.WriteRegister(reg, value);
        }
    }

    private int GetAccessSpeed(byte bank, ushort addr)
    {
        if (bank is 0x7E or 0x7F)
            return SnesTiming.CpuSlowCycles;

        if ((bank & 0x7F) >= 0x40)
            return bank >= 0xC0 && io.FastRom ? SnesTiming.CpuFastCycles : SnesTiming.CpuSlowCycles;

        if (addr < 0x2000)
            return SnesTiming.CpuSlowCycles;

        if (addr < 0x4000)
            return SnesTiming.CpuFastCycles;

        if (addr < 0x4200)
            return SnesTiming.CpuXSlowCycles;

        if (addr < 0x6000)
            return SnesTiming.CpuFastCycles;

        if (addr < 0x8000)
            return SnesTiming.CpuSlowCycles;

        return bank >= 0x80 && io.FastRom ? SnesTiming.CpuFastCycles : SnesTiming.CpuSlowCycles;
    }

    private static bool IsForbiddenDmaA(byte bank, ushort addr)
    {
        if ((bank & 0x7F) >= 0x40)
            return false;

        return (addr is >= 0x2100 and <= 0x21FF) || (addr is >= 0x4300 and <= 0x437F) || addr is 0x420B or 0x420C;
    }

    private static bool IsWramAddress(byte bank, ushort addr) =>
        bank is 0x7E or 0x7F || ((bank & 0x7F) < 0x40 && addr < 0x2000);

    private struct BusState
    {
        public byte OpenBus;
        public int WramAddr;
        public long PendingApuMasterCycles;
        public byte PendingDmaMask;
        public int LastCpuCycleSpeed;
    }
}
