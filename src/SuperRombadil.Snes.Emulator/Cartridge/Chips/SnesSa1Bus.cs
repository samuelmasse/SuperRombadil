namespace SuperRombadil;

public class SnesSa1Bus(SnesSa1State state, Action syncInterrupts) : CpuEmulatorBus
{
    public override byte Peek(CpuTriple addr) => ReadSa1(addr.High, addr.Word, sideEffects: false);

    protected override byte ReadCore(CpuTriple addr)
    {
        AdvanceCycles(2);
        return ReadSa1(addr.High, addr.Word, sideEffects: true);
    }

    protected override void WriteCore(CpuTriple addr, byte value)
    {
        AdvanceCycles(2);
        WriteSa1(addr.High, addr.Word, value);
    }

    protected override void IdleCore() => AdvanceCycles(2);

    private byte ReadSa1(byte bank, ushort addr, bool sideEffects)
    {
        if (bank >= 0xC0)
            return state.ReadRomMapped(bank, addr);

        if (addr >= 0x8000 && (bank & 0x7F) < 0x40)
        {
            if (bank == 0x00 && addr >= 0xFFEA && TryReadSa1Vector(addr, out byte vec))
                return vec;

            return state.ReadRomMapped(bank, addr);
        }

        byte lowBank = (byte)(bank & 0x7F);

        if (lowBank < 0x40)
        {
            if (addr < 0x0800)
                return state.Iram[addr];

            if (addr is >= 0x2200 and <= 0x23FF)
                return ReadSa1Io(addr, sideEffects);

            if (addr is >= 0x3000 and <= 0x37FF)
                return state.Iram[addr & 0x7FF];

            if (addr is >= 0x6000 and <= 0x7FFF)
                return ReadMappedBwRam(addr);

            return 0;
        }

        if (bank is >= 0x40 and <= 0x4F)
            return state.ReadBwRam(((bank & 3) << 16) | addr);

        if (bank is >= 0x60 and <= 0x6F)
            return state.ReadBwBitmap(((bank & 0x0F) << 16) | addr);

        return 0;
    }

    private void WriteSa1(byte bank, ushort addr, byte value)
    {
        byte lowBank = (byte)(bank & 0x7F);

        if (lowBank < 0x40)
        {
            if (addr < 0x0800)
            {
                state.WriteIram(addr, value, fromSnes: false);
                return;
            }

            if (addr is >= 0x2200 and <= 0x23FF)
            {
                WriteSa1Io(addr, value);
                return;
            }

            if (addr is >= 0x3000 and <= 0x37FF)
            {
                state.WriteIram(addr & 0x7FF, value, fromSnes: false);
                return;
            }

            if (addr is >= 0x6000 and <= 0x7FFF)
                WriteMappedBwRam(addr, value);

            return;
        }

        if (bank is >= 0x40 and <= 0x4F)
        {
            state.WriteBwRam(((bank & 3) << 16) | addr, value, checkProtection: true);
            return;
        }

        if (bank is >= 0x60 and <= 0x6F)
            state.WriteBwBitmap(((bank & 0x0F) << 16) | addr, value);
    }

    private bool TryReadSa1Vector(ushort addr, out byte value)
    {
        switch (addr)
        {
            case 0xFFEA or 0xFFFA: value = (byte)state.Extra.Vectors.Cnv; return true;
            case 0xFFEB or 0xFFFB: value = (byte)(state.Extra.Vectors.Cnv >> 8); return true;
            case 0xFFFC: value = (byte)state.Extra.Vectors.Crv; return true;
            case 0xFFFD: value = (byte)(state.Extra.Vectors.Crv >> 8); return true;
            case 0xFFEE or 0xFFFE: value = (byte)state.Extra.Vectors.Civ; return true;
            case 0xFFEF or 0xFFFF: value = (byte)(state.Extra.Vectors.Civ >> 8); return true;
            default: value = 0; return false;
        }
    }

    private byte ReadMappedBwRam(ushort addr)
    {
        if ((state.Bw.Bmap & 0x80) != 0)
            return state.ReadBwBitmap(((state.Bw.Bmap & 0x7F) << 13) | (addr & 0x1FFF));

        return state.ReadBwRam(((state.Bw.Bmap & 0x1F) << 13) | (addr & 0x1FFF));
    }

    private void WriteMappedBwRam(ushort addr, byte value)
    {
        if ((state.Bw.Bmap & 0x80) != 0)
        {
            state.WriteBwBitmap(((state.Bw.Bmap & 0x7F) << 13) | (addr & 0x1FFF), value);
            return;
        }

        state.WriteBwRam(((state.Bw.Bmap & 0x1F) << 13) | (addr & 0x1FFF), value, checkProtection: true);
    }

    private byte ReadSa1Io(ushort addr, bool sideEffects)
    {
        switch (addr)
        {
            case 0x2301:
                return (byte)((state.Irq.Cfr & 0xF0) | (state.Irq.Ccnt & 0x0F));
            case 0x2302:
                if (sideEffects)
                {
                    state.Extra.Timer.LatchedH = state.Extra.Timer.Hpos;
                    state.Extra.Timer.LatchedV = state.Extra.Timer.Vpos;
                }
                return (byte)state.Extra.Timer.LatchedH;
            case 0x2303: return (byte)(state.Extra.Timer.LatchedH >> 8);
            case 0x2304: return (byte)state.Extra.Timer.LatchedV;
            case 0x2305: return (byte)(state.Extra.Timer.LatchedV >> 8);
            case 0x2306: return (byte)state.Math.Mr;
            case 0x2307: return (byte)(state.Math.Mr >> 8);
            case 0x2308: return (byte)(state.Math.Mr >> 16);
            case 0x2309: return (byte)(state.Math.Mr >> 24);
            case 0x230A: return (byte)(state.Math.Mr >> 32);
            case 0x230B: return state.Math.Overflow;
            case 0x230C: return sideEffects ? SnesSa1Dma.ReadVdp(state, high: false) : (byte)0;
            case 0x230D: return sideEffects ? SnesSa1Dma.ReadVdp(state, high: true) : (byte)0;
            default: return 0;
        }
    }

    private void WriteSa1Io(ushort addr, byte value)
    {
        if (addr is >= 0x2209 and <= 0x2215)
        {
            WriteSa1ControlOrTimer(addr, value);
            return;
        }

        if (addr is >= 0x2231 and <= 0x2237)
        {
            SnesSa1Dma.WriteSharedDmaReg(state, addr, value);
            syncInterrupts();
            return;
        }

        if (addr is >= 0x2240 and <= 0x224F)
        {
            SnesSa1Dma.WriteBrf(state, addr & 0x0F, value);
            return;
        }

        if (addr is >= 0x2250 and <= 0x2254)
        {
            SnesSa1Dma.WriteMathReg(state, addr, value);
            return;
        }

        if (addr is >= 0x2258 and <= 0x225B)
        {
            SnesSa1Dma.WriteVbpReg(state, addr, value);
            return;
        }

        WriteSa1MemOrDmaReg(addr, value);
    }

    private void WriteSa1ControlOrTimer(ushort addr, byte value)
    {
        switch (addr)
        {
            case 0x2209:
                state.Irq.Scnt = value;
                if ((value & 0x80) != 0)
                    state.Irq.Sfr |= 0x80;
                break;
            case 0x220A:
                state.Irq.Cie = (byte)(value & 0xF0);
                syncInterrupts();
                break;
            case 0x220B:
                state.Irq.Cfr = (byte)(state.Irq.Cfr & ~(value & 0xF0));
                syncInterrupts();
                break;
            case 0x220C: state.Extra.Vectors.Snv = (ushort)((state.Extra.Vectors.Snv & 0xFF00) | value); break;
            case 0x220D: state.Extra.Vectors.Snv = (ushort)((state.Extra.Vectors.Snv & 0x00FF) | (value << 8)); break;
            case 0x220E: state.Extra.Vectors.Siv = (ushort)((state.Extra.Vectors.Siv & 0xFF00) | value); break;
            case 0x220F: state.Extra.Vectors.Siv = (ushort)((state.Extra.Vectors.Siv & 0x00FF) | (value << 8)); break;
            case 0x2210: state.Extra.Timer.Tmc = (byte)(value & 0x83); break;
            case 0x2211:
                state.Extra.Timer.Hpos = 0;
                state.Extra.Timer.Vpos = 0;
                break;
            case 0x2212: state.Extra.Timer.Hcnt = (ushort)((state.Extra.Timer.Hcnt & 0x0100) | value); break;
            case 0x2213: state.Extra.Timer.Hcnt = (ushort)((state.Extra.Timer.Hcnt & 0x00FF) | ((value & 1) << 8)); break;
            case 0x2214: state.Extra.Timer.Vcnt = (ushort)((state.Extra.Timer.Vcnt & 0x0100) | value); break;
            case 0x2215: state.Extra.Timer.Vcnt = (ushort)((state.Extra.Timer.Vcnt & 0x00FF) | ((value & 1) << 8)); break;
        }
    }

    private void WriteSa1MemOrDmaReg(ushort addr, byte value)
    {
        switch (addr)
        {
            case 0x2225: state.Bw.Bmap = value; break;
            case 0x2227: state.Bw.Cbwe = (byte)(value & 0x80); break;
            case 0x222A: state.Irq.Ciwp = value; break;
            case 0x2230:
                state.Dma.Dcnt = value;
                if ((value & 0x80) == 0)
                    state.Dma.Cc1Active = false;
                break;
            case 0x2238: state.Dma.Dtc = (ushort)((state.Dma.Dtc & 0xFF00) | value); break;
            case 0x2239: state.Dma.Dtc = (ushort)((state.Dma.Dtc & 0x00FF) | (value << 8)); break;
            case 0x223F: state.Dma.Bbf = (byte)(value & 0x80); break;
        }
    }
}
