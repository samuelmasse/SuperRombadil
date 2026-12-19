namespace SuperRombadil;

public class SnesSuperFx : ISnesCoprocessor
{
    private static readonly byte[] VectorOverride =
    [
        0x00, 0x01, 0x00, 0x01, 0x04, 0x01, 0x00, 0x01,
        0x00, 0x01, 0x08, 0x01, 0x00, 0x01, 0x0C, 0x01,
    ];

    private readonly SnesSuperFxState state;
    private int masterHalfToggle;

    public bool IrqPending => state.IrqPending;
    public bool NmiPending => false;

    public SnesSuperFx(SnesCartridge cartridge)
    {
        state = new SnesSuperFxState(cartridge);
        Reset();
    }

    public void Reset()
    {
        state.Reset();
        masterHalfToggle = 0;
    }

    public void ClearNmi()
    {
    }

    public void ObserveDmaRegister(ushort addr, byte value)
    {
    }

    public void SaveState(BinaryWriter w) => state.SaveState(w);

    public void LoadState(BinaryReader r) => state.LoadState(r);

    public void Step(int masterCycles)
    {
        if (!state.Go)
            return;

        int gsuCycles;

        if ((state.Bus.Clsr & 1) != 0)
        {
            gsuCycles = masterCycles;
        }
        else
        {
            int total = masterCycles + masterHalfToggle;
            gsuCycles = total >> 1;
            masterHalfToggle = total & 1;
        }

        state.CycleBudget += gsuCycles;

        while (state.Go && state.CycleBudget > 0)
            SnesSuperFxOps.StepInstruction(state);
    }

    public bool TryRead(byte bank, ushort addr, byte openBus, out byte value)
    {
        byte lowBank = (byte)(bank & 0x7F);

        if (lowBank < 0x40)
        {
            if (addr is >= 0x3000 and <= 0x34FF)
            {
                value = ReadIo(addr, openBus);
                return true;
            }

            if (addr is >= 0x6000 and <= 0x7FFF)
            {
                value = state.Go && state.Ran ? openBus : state.ReadGsuRam(0, (ushort)(addr & 0x1FFF));
                return true;
            }

            if (addr >= 0x8000)
            {
                value = ReadRomForSnes(lowBank, addr);
                return true;
            }
        }
        else if (lowBank < 0x60)
        {
            value = ReadRomForSnes(lowBank, addr);
            return true;
        }
        else if (lowBank is 0x70 or 0x71)
        {
            value = state.Go && state.Ran ? openBus : state.ReadGsuRam((byte)(lowBank & 1), addr);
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
            if (addr is >= 0x3000 and <= 0x34FF)
            {
                WriteIo(addr, value);
                return true;
            }

            if (addr is >= 0x6000 and <= 0x7FFF)
            {
                if (!(state.Go && state.Ran))
                    state.WriteGsuRam(0, (ushort)(addr & 0x1FFF), value);

                return true;
            }

            return addr >= 0x8000;
        }

        if (lowBank is 0x70 or 0x71)
        {
            if (!(state.Go && state.Ran))
                state.WriteGsuRam((byte)(lowBank & 1), addr, value);

            return true;
        }

        return lowBank >= 0x40;
    }

    private byte ReadRomForSnes(byte lowBank, ushort addr)
    {
        if (state.Go && state.Ron)
            return VectorOverride[addr & 0x0F];

        return state.ReadGsuRom(lowBank, addr);
    }

    private byte ReadIo(ushort addr, byte openBus)
    {
        if (addr is >= 0x3100 and <= 0x32FF)
            return state.Go ? openBus : state.CacheRam[addr - 0x3100];

        int reg = addr & 0x3F;

        if (reg < 0x20)
        {
            if (state.Go)
                return openBus;

            ushort r = state.R[reg >> 1];
            return (reg & 1) == 0 ? (byte)r : (byte)(r >> 8);
        }

        return ReadStatusIo(reg & 0x0F);
    }

    private byte ReadStatusIo(int reg)
    {
        switch (reg)
        {
            case 0x0: return (byte)state.Bus.Sfr;
            case 0x1:
                byte hi = (byte)(state.Bus.Sfr >> 8);
                state.SetFlag(SnesSuperFxState.SfrIrq, false);
                return hi;
            case 0x4: return state.Bus.Pbr;
            case 0x6: return state.Bus.Rombr;
            case 0xB: return state.Bus.Vcr;
            case 0xC: return state.Bus.Rambr;
            case 0xE: return (byte)(state.Bus.Cbr & 0xF0);
            case 0xF: return (byte)(state.Bus.Cbr >> 8);
            default: return 0;
        }
    }

    private void WriteIo(ushort addr, byte value)
    {
        if (addr is >= 0x3100 and <= 0x32FF)
        {
            if (state.Go)
                return;

            int i = addr - 0x3100;
            state.CacheRam[i] = value;

            if ((i & 0x0F) == 0x0F)
                state.Cache.ValidMask |= 1u << (i >> 4);

            return;
        }

        int reg = addr & 0x3F;

        if (reg < 0x20)
        {
            if (state.Go)
                return;

            if ((reg & 1) == 0)
            {
                state.Draw.RegLatch = value;
                return;
            }

            int idx = reg >> 1;
            ushort val = (ushort)(state.Draw.RegLatch | (value << 8));
            state.R[idx] = val;

            if (idx == 14)
                state.Cache.RomBuffer = state.ReadGsuRom(state.Bus.Rombr, val);
            else if (idx == 15)
                StartGsu();

            return;
        }

        WriteStatusIo(reg & 0x0F, value);
    }

    private void WriteStatusIo(int reg, byte value)
    {
        switch (reg)
        {
            case 0x0:
                bool wasGo = state.Go;
                state.Bus.Sfr = (ushort)((state.Bus.Sfr & 0xFF00) | (value & 0x3E));
                if (!state.Go)
                {
                    SnesSuperFxPlot.Flush(state);
                    state.Bus.Cbr = 0;
                    state.Cache.ValidMask = 0;
                }
                else if (!wasGo)
                {
                    StartGsu();
                }
                break;
            case 0x3: state.Draw.Bramr = (byte)(value & 1); break;
            case 0x4: state.Bus.Pbr = (byte)(value & 0x7F); break;
            case 0x7: state.Bus.Cfgr = (byte)(value & 0xA0); break;
            case 0x8: state.Draw.Scbr = value; break;
            case 0x9: state.Bus.Clsr = (byte)(value & 1); break;
            case 0xA:
                SnesSuperFxPlot.Flush(state);
                state.Draw.Scmr = (byte)(value & 0x3F);
                break;
        }
    }

    private void StartGsu()
    {
        state.SetFlag(SnesSuperFxState.SfrGo, true);
        state.Cache.Pipe = 0x01;
        state.CycleBudget = 0;
    }
}
