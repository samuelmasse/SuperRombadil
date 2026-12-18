namespace SuperRombadil;

public class SnesDma
{
    private readonly SnesDmaChannel[] channels = new SnesDmaChannel[8];

    public void Reset()
    {
        for (int i = 0; i < channels.Length; i++)
            channels[i].Reset();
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

        bus.StepDmaOverhead(8);

        for (int ch = 0; ch < 8; ch++)
        {
            if ((mask & (1 << ch)) == 0)
                continue;

            RunGeneralChannel(ref channels[ch], bus);
        }
    }

    public void InitHdma(byte mask, SnesBus bus)
    {
        for (int ch = 0; ch < 8; ch++)
        {
            ref SnesDmaChannel c = ref channels[ch];
            c.HdmaCompleted = false;
            c.HdmaDoTransfer = false;

            if ((mask & (1 << ch)) == 0)
                continue;

            c.HdmaTableAddr = c.SrcAddr;
            c.LineCounter = bus.DmaReadA(c.SrcBank, c.HdmaTableAddr++);
            bus.StepDmaOverhead(8);

            if (c.LineCounter == 0)
            {
                c.HdmaCompleted = true;
                continue;
            }

            if (c.HdmaIndirect)
            {
                byte low = bus.DmaReadA(c.SrcBank, c.HdmaTableAddr++);
                byte high = bus.DmaReadA(c.SrcBank, c.HdmaTableAddr++);
                c.SizeOrIndirectAddr = (ushort)(low | (high << 8));
                bus.StepDmaOverhead(16);
            }

            c.HdmaDoTransfer = true;
        }
    }

    public void RunHdmaScanline(byte mask, SnesBus bus)
    {
        if (mask == 0)
            return;

        for (int ch = 0; ch < 8; ch++)
        {
            if ((mask & (1 << ch)) == 0)
                continue;

            ref SnesDmaChannel c = ref channels[ch];

            if (c.HdmaCompleted)
                continue;

            RunHdmaChannel(ref c, bus);
        }
    }

    private static void RunGeneralChannel(ref SnesDmaChannel c, SnesBus bus)
    {
        bus.StepDmaOverhead(8);
        int count = c.SizeOrIndirectAddr == 0 ? 0x10000 : c.SizeOrIndirectAddr;
        int mode = c.TransferMode;
        int step = c.FixedAddress ? 0 : (c.DecrementAddress ? -1 : 1);

        for (int i = 0; i < count; i++)
        {
            byte bReg = (byte)(c.DestReg + GetBOffset(mode, i & 3));
            TransferByte(c.DirectionBToA, c.SrcBank, c.SrcAddr, bReg, bus);
            c.SrcAddr = (ushort)(c.SrcAddr + step);
            c.SizeOrIndirectAddr--;
            bus.StepDmaOverhead(SnesTiming.DmaByteCycles);
        }
    }

    private static void RunHdmaChannel(ref SnesDmaChannel c, SnesBus bus)
    {
        if (c.HdmaDoTransfer)
        {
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

        c.LineCounter--;
        c.HdmaDoTransfer = (c.LineCounter & 0b1000_0000) != 0;

        if ((c.LineCounter & 0b0111_1111) != 0)
            return;

        c.LineCounter = bus.DmaReadA(c.SrcBank, c.HdmaTableAddr++);
        bus.StepDmaOverhead(8);

        if (c.LineCounter == 0)
        {
            c.HdmaCompleted = true;
            return;
        }

        if (c.HdmaIndirect)
        {
            byte low = bus.DmaReadA(c.SrcBank, c.HdmaTableAddr++);
            byte high = bus.DmaReadA(c.SrcBank, c.HdmaTableAddr++);
            c.SizeOrIndirectAddr = (ushort)(low | (high << 8));
            bus.StepDmaOverhead(16);
        }

        c.HdmaDoTransfer = true;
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
