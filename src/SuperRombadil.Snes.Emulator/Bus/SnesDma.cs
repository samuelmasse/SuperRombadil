namespace SuperRombadil;

public class SnesDma
{
    private readonly SnesDmaChannel[] channels = new SnesDmaChannel[8];
    private byte activeGeneralMask;

    public void Reset()
    {
        activeGeneralMask = 0;

        for (int i = 0; i < channels.Length; i++)
            channels[i].Reset();
    }

    public void SaveState(BinaryWriter w)
    {
        w.Write(activeGeneralMask);

        for (int i = 0; i < channels.Length; i++)
            channels[i].SaveState(w);
    }

    public void LoadState(BinaryReader r)
    {
        activeGeneralMask = r.ReadByte();

        for (int i = 0; i < channels.Length; i++)
            channels[i].LoadState(r);
    }

    public byte ReadRegister(ushort addr, byte openBus)
    {
        int ch = (addr >> 4) & 0x07;
        ref SnesDmaChannel c = ref channels[ch];

        return (addr & 0x0F) switch
        {
            0x0 => c.Control,
            0x1 => c.DestReg,
            0x2 => (byte)c.SrcAddr,
            0x3 => (byte)(c.SrcAddr >> 8),
            0x4 => c.SrcBank,
            0x5 => (byte)c.SizeOrIndirectAddr,
            0x6 => (byte)(c.SizeOrIndirectAddr >> 8),
            0x7 => c.IndirectBank,
            0x8 => (byte)c.HdmaTableAddr,
            0x9 => (byte)(c.HdmaTableAddr >> 8),
            0xA => c.LineCounter,
            0xB or 0xF => c.Unused,
            _ => openBus,
        };
    }

    public void WriteRegister(ushort addr, byte value)
    {
        int ch = (addr >> 4) & 0x07;
        ref SnesDmaChannel c = ref channels[ch];

        switch (addr & 0x0F)
        {
            case 0x0: c.Control = value; break;
            case 0x1: c.DestReg = value; break;
            case 0x2: c.SrcAddr = (ushort)((c.SrcAddr & 0xFF00) | value); break;
            case 0x3: c.SrcAddr = (ushort)((c.SrcAddr & 0x00FF) | (value << 8)); break;
            case 0x4: c.SrcBank = value; break;
            case 0x5: c.SizeOrIndirectAddr = (ushort)((c.SizeOrIndirectAddr & 0xFF00) | value); break;
            case 0x6: c.SizeOrIndirectAddr = (ushort)((c.SizeOrIndirectAddr & 0x00FF) | (value << 8)); break;
            case 0x7: c.IndirectBank = value; break;
            case 0x8: c.HdmaTableAddr = (ushort)((c.HdmaTableAddr & 0xFF00) | value); break;
            case 0x9: c.HdmaTableAddr = (ushort)((c.HdmaTableAddr & 0x00FF) | (value << 8)); break;
            case 0xA: c.LineCounter = value; break;
            case 0xB:
            case 0xF: c.Unused = value; break;
        }
    }

    public void RunGeneralDma(byte mask, SnesBus bus)
    {
        if (mask == 0)
            return;

        long start = bus.MasterCycles;
        activeGeneralMask = mask;
        SyncDmaStart(bus);
        bus.StepDmaOverhead(8);

        for (int ch = 0; ch < 8; ch++)
        {
            if ((activeGeneralMask & (1 << ch)) == 0)
                continue;

            RunGeneralChannel(ch, ref channels[ch], bus);
            activeGeneralMask &= (byte)~(1 << ch);
        }

        activeGeneralMask = 0;
        SyncDmaEnd(bus, start);
    }

    public bool InitHdma(byte mask, SnesBus bus)
    {
        for (int ch = 0; ch < 8; ch++)
        {
            channels[ch].HdmaCompleted = false;
            channels[ch].HdmaDoTransfer = false;
        }

        if (mask == 0)
            return false;

        long start = bus.MasterCycles;
        activeGeneralMask &= (byte)~mask;
        SyncDmaStart(bus);
        bus.StepDmaOverhead(8);

        for (int ch = 0; ch < 8; ch++)
        {
            if ((mask & (1 << ch)) == 0)
                continue;

            InitHdmaChannel(ref channels[ch], mask, ch, bus);
        }

        SyncDmaEnd(bus, start);
        return true;
    }

    public bool RunHdmaScanline(byte mask, SnesBus bus)
    {
        if (!HasActiveHdma(mask))
            return false;

        long start = bus.MasterCycles;

        for (int ch = 0; ch < 8; ch++)
        {
            if ((mask & (1 << ch)) != 0 && !channels[ch].HdmaCompleted)
                activeGeneralMask &= (byte)~(1 << ch);
        }

        SyncDmaStart(bus);
        bus.StepDmaOverhead(8);

        for (int ch = 0; ch < 8; ch++)
        {
            if ((mask & (1 << ch)) == 0 || channels[ch].HdmaCompleted)
                continue;

            TransferHdmaChannel(ref channels[ch], bus);
        }

        for (int ch = 0; ch < 8; ch++)
        {
            if ((mask & (1 << ch)) == 0 || channels[ch].HdmaCompleted)
                continue;

            AdvanceHdmaChannel(ref channels[ch], mask, ch, bus);
        }

        SyncDmaEnd(bus, start);
        return true;
    }

    private static void SyncDmaStart(SnesBus bus)
    {
        int align = 8 - (int)(bus.MasterCycles & 7);
        bus.StepDmaOverhead(align);
    }

    private static void SyncDmaEnd(SnesBus bus, long start)
    {
        int speed = bus.LastCpuCycleSpeed;
        int rem = (int)((bus.MasterCycles - start) % speed);
        bus.StepDmaOverhead(speed - rem);
    }

    private void RunGeneralChannel(int ch, ref SnesDmaChannel c, SnesBus bus)
    {
        bus.StepDmaOverhead(8);
        int count = c.SizeOrIndirectAddr == 0 ? 0x10000 : c.SizeOrIndirectAddr;
        int mode = c.TransferMode;
        int step = c.FixedAddress ? 0 : (c.DecrementAddress ? -1 : 1);

        for (int i = 0; i < count; i++)
        {
            if ((activeGeneralMask & (1 << ch)) == 0)
                return;

            byte bReg = (byte)(c.DestReg + GetBOffset(mode, i & 3));
            TransferByte(c.DirectionBToA, c.SrcBank, c.SrcAddr, bReg, bus);
            c.SrcAddr = (ushort)(c.SrcAddr + step);
            c.SizeOrIndirectAddr--;
            bus.StepDmaOverhead(SnesTiming.DmaByteCycles);
        }
    }

    private void InitHdmaChannel(ref SnesDmaChannel c, byte mask, int ch, SnesBus bus)
    {
        c.HdmaTableAddr = c.SrcAddr;
        c.LineCounter = bus.DmaReadA(c.SrcBank, c.HdmaTableAddr++);
        bus.StepDmaOverhead(8);
        c.HdmaDoTransfer = true;

        if (c.HdmaIndirect)
        {
            if (c.LineCounter == 0 && !HasActiveHdmaAfter(mask, ch))
            {
                byte high = bus.DmaReadA(c.SrcBank, c.HdmaTableAddr++);
                c.SizeOrIndirectAddr = (ushort)(high << 8);
                bus.StepDmaOverhead(8);
            }
            else
            {
                byte low = bus.DmaReadA(c.SrcBank, c.HdmaTableAddr++);
                byte high = bus.DmaReadA(c.SrcBank, c.HdmaTableAddr++);
                c.SizeOrIndirectAddr = (ushort)(low | (high << 8));
                bus.StepDmaOverhead(16);
            }
        }

        if (c.LineCounter == 0)
            c.HdmaCompleted = true;
    }

    private static void TransferHdmaChannel(ref SnesDmaChannel c, SnesBus bus)
    {
        if (!c.HdmaDoTransfer)
            return;

        int mode = c.TransferMode;
        int length = GetHdmaTransferLength(mode);

        for (int i = 0; i < length; i++)
        {
            byte bReg = (byte)(c.DestReg + GetBOffset(mode, i));

            if (c.HdmaIndirect)
                TransferByte(c.DirectionBToA, c.IndirectBank, c.SizeOrIndirectAddr++, bReg, bus);
            else TransferByte(c.DirectionBToA, c.SrcBank, c.HdmaTableAddr++, bReg, bus);

            bus.StepDmaOverhead(SnesTiming.DmaByteCycles);
        }
    }

    private void AdvanceHdmaChannel(ref SnesDmaChannel c, byte mask, int ch, SnesBus bus)
    {
        c.LineCounter--;
        c.HdmaDoTransfer = (c.LineCounter & 0b1000_0000) != 0;
        bus.StepDmaOverhead(8);

        if ((c.LineCounter & 0b0111_1111) != 0)
            return;

        c.LineCounter = bus.DmaReadA(c.SrcBank, c.HdmaTableAddr++);

        if (c.HdmaIndirect)
        {
            if (c.LineCounter == 0 && !HasActiveHdmaAfter(mask, ch))
            {
                byte high = bus.DmaReadA(c.SrcBank, c.HdmaTableAddr++);
                c.SizeOrIndirectAddr = (ushort)(high << 8);
                bus.StepDmaOverhead(8);
            }
            else
            {
                byte low = bus.DmaReadA(c.SrcBank, c.HdmaTableAddr++);
                byte high = bus.DmaReadA(c.SrcBank, c.HdmaTableAddr++);
                c.SizeOrIndirectAddr = (ushort)(low | (high << 8));
                bus.StepDmaOverhead(16);
            }
        }

        if (c.LineCounter == 0)
            c.HdmaCompleted = true;

        c.HdmaDoTransfer = true;
    }

    private bool HasActiveHdma(byte mask)
    {
        for (int ch = 0; ch < 8; ch++)
        {
            if ((mask & (1 << ch)) != 0 && !channels[ch].HdmaCompleted)
                return true;
        }

        return false;
    }

    private bool HasActiveHdmaAfter(byte mask, int current)
    {
        for (int ch = current + 1; ch < 8; ch++)
        {
            if ((mask & (1 << ch)) != 0 && !channels[ch].HdmaCompleted)
                return true;
        }

        return false;
    }

    private static void TransferByte(bool bToA, byte aBank, ushort aAddr, byte bReg, SnesBus bus)
    {
        if (bToA)
        {
            byte value = bus.DmaReadB(bReg, aBank, aAddr);
            bus.DmaWriteA(aBank, aAddr, value);
        }
        else
        {
            byte value = bus.DmaReadA(aBank, aAddr);
            bus.DmaWriteB(bReg, aBank, aAddr, value);
        }
    }

    private static int GetHdmaTransferLength(int mode) => mode switch
    {
        0 => 1,
        1 or 2 or 5 or 6 => 2,
        _ => 4,
    };

    private static int GetBOffset(int mode, int index) => mode switch
    {
        0 => 0,
        1 => index & 1,
        2 or 6 => 0,
        3 or 7 => (index >> 1) & 1,
        4 => index & 3,
        5 => index & 1,
        _ => 0,
    };
}
