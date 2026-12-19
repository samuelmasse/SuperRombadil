namespace SuperRombadil;

public partial class SnesBus(SnesCartridge cartridge, SnesPpu ppu, SnesApu apu, SnesIo io, SnesDma dma) : CpuEmulatorBus
{
    private readonly byte[] wram = new byte[0x20000];
    private readonly FastRomInfo fastRom = FastRomInfo.Create(cartridge);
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

        if (!fastRom.HasCoprocessor)
        {
            if (offset >= 0x8000 && (bank & 0xFE) != 0x7E)
            {
                int romSpeed = bank >= 0x80 && io.FastRom ? SnesTiming.CpuFastCycles : SnesTiming.CpuSlowCycles;

                if (io.TryFastAdvanceFullCycle(romSpeed))
                {
                    busState.LastCpuCycleSpeed = romSpeed;
                    AdvanceCycles(romSpeed);
                    busState.PendingApuMasterCycles += romSpeed;
                    byte romVal = ReadFastRom(bank, offset);
                    busState.OpenBus = romVal;
                    return romVal;
                }
            }
            else if (bank is 0x7E or 0x7F || ((bank & 0x7F) < 0x40 && offset < 0x2000))
            {
                if (io.TryFastAdvanceFullCycle(SnesTiming.CpuSlowCycles))
                {
                    busState.LastCpuCycleSpeed = SnesTiming.CpuSlowCycles;
                    AdvanceCycles(SnesTiming.CpuSlowCycles);
                    busState.PendingApuMasterCycles += SnesTiming.CpuSlowCycles;
                    byte ramVal = wram[(bank & 0xFE) == 0x7E ? (((bank & 1) << 16) | offset) : offset];
                    busState.OpenBus = ramVal;
                    return ramVal;
                }
            }
        }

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

        if (!fastRom.HasCoprocessor
            && (bank is 0x7E or 0x7F || ((bank & 0x7F) < 0x40 && offset < 0x2000))
            && io.TryFastAdvanceFullCycle(SnesTiming.CpuSlowCycles))
        {
            busState.LastCpuCycleSpeed = SnesTiming.CpuSlowCycles;
            busState.OpenBus = value;
            wram[(bank & 0xFE) == 0x7E ? (((bank & 1) << 16) | offset) : offset] = value;
            AdvanceCycles(SnesTiming.CpuSlowCycles);
            busState.PendingApuMasterCycles += SnesTiming.CpuSlowCycles;
            return;
        }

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

        if (!fastRom.HasCoprocessor && io.TryFastAdvanceFullCycle(SnesTiming.CpuFastCycles))
        {
            AdvanceCycles(SnesTiming.CpuFastCycles);
            busState.PendingApuMasterCycles += SnesTiming.CpuFastCycles;
            return;
        }

        io.StepAlu();
        TickMasterClock(SnesTiming.CpuFastCycles);
        io.ProcessCycleBoundary(this, ppu, dma);
    }

    private byte ReadFastRom(byte bank, ushort offset)
    {
        if (fastRom.Mode == 1)
            return fastRom.Rom[(((bank & 0x7F) << 15) | (offset & 0x7FFF)) & fastRom.RomMask];

        if (fastRom.Mode == 2)
            return fastRom.Rom[(((bank & 0x3F) << 16) | offset) & fastRom.RomMask];

        return cartridge.Read(bank, offset, busState.OpenBus);
    }

    private void TickMasterClock(int clocks)
    {
        AdvanceCycles(clocks);
        busState.PendingApuMasterCycles += clocks;

        if (fastRom.HasCoprocessor)
        {
            cartridge.StepCoprocessor(clocks);
            io.SyncCartridgeInterrupts(cartridge);
        }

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

    private readonly struct FastRomInfo(bool hasCoprocessor, byte mode, byte[] rom, int romMask)
    {
        public readonly bool HasCoprocessor = hasCoprocessor;
        public readonly byte Mode = mode;
        public readonly byte[] Rom = rom;
        public readonly int RomMask = romMask;

        public static FastRomInfo Create(SnesCartridge cart)
        {
            byte mode = 0;

            if (!cart.HasCoprocessor && cart.RomIsPow2)
            {
                mode = cart.Header.MappingMode switch
                {
                    SnesMappingMode.LoRom => 1,
                    SnesMappingMode.HiRom => 2,
                    _ => 0,
                };
            }

            return new(cart.HasCoprocessor, mode, cart.Rom, cart.RomMask);
        }
    }

    private struct BusState
    {
        public byte OpenBus;
        public int WramAddr;
        public long PendingApuMasterCycles;
        public byte PendingDmaMask;
        public int LastCpuCycleSpeed;
    }
}
