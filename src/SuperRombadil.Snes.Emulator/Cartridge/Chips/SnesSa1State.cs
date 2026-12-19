namespace SuperRombadil;

public partial class SnesSa1State(SnesCartridge cartridge)
{
    private readonly byte[] rom = cartridge.Rom;
    private readonly int romMask = cartridge.RomIsPow2 ? cartridge.RomMask : -1;
    public readonly byte[] Iram = new byte[2048];
    public readonly byte[] Brf = new byte[16];
    public readonly byte[] Mmc = new byte[4];
    public Sa1BwConfig Bw;
    public Sa1Irq Irq;
    public Sa1Dma Dma;
    public Sa1Math Math;
    public Sa1TimerAndVectors Extra;

    public void Reset()
    {
        Iram.AsSpan().Clear();
        Brf.AsSpan().Clear();
        Mmc[0] = 0x00;
        Mmc[1] = 0x01;
        Mmc[2] = 0x02;
        Mmc[3] = 0x03;
        Bw = new() { Bwpa = 0xFF };
        Irq = new() { Ccnt = 0x20 };
        Dma = default;
        Math = default;
        Extra = default;
    }

    public byte ReadRomMapped(byte bank, ushort addr)
    {
        int offset;

        if (bank >= 0xC0)
        {
            byte mmcBank = Mmc[(bank >> 4) & 3];
            offset = ((mmcBank & 7) << 20) | ((bank & 0x0F) << 16) | addr;
        }
        else
        {
            int slot = (bank >> 5) switch
            {
                0 => 0,
                1 => 1,
                4 => 2,
                _ => 3,
            };
            byte reg = Mmc[slot];
            int loBank = (reg & 0x80) != 0 ? (reg & 7) : slot;
            offset = (loBank << 20) | ((bank & 0x1F) << 15) | (addr & 0x7FFF);
        }

        return romMask >= 0 ? rom[offset & romMask] : cartridge.ReadRomMirrored(offset);
    }

    public byte ReadBwRam(int offset)
    {
        byte[] sram = cartridge.Sram;
        return sram.Length == 0 ? (byte)0 : sram[offset & (sram.Length - 1)];
    }

    public void WriteBwRam(int offset, byte value, bool checkProtection)
    {
        byte[] sram = cartridge.Sram;

        if (sram.Length == 0)
            return;

        if (checkProtection && (Bw.Sbwe & 0x80) == 0 && (Bw.Cbwe & 0x80) == 0)
        {
            int protectedSize = 0x100 << (Bw.Bwpa & 0x0F);

            if ((offset & 0x3FFFF) < protectedSize)
                return;
        }

        int index = offset & (sram.Length - 1);

        if (sram[index] == value)
            return;

        sram[index] = value;
        cartridge.MarkBatterySaveDirty();
    }

    public byte ReadBwBitmap(int pixelAddr)
    {
        if ((Dma.Bbf & 0x80) != 0)
        {
            byte b = ReadBwRam(pixelAddr >> 2);
            return (byte)((b >> ((pixelAddr & 3) * 2)) & 0x03);
        }

        byte b4 = ReadBwRam(pixelAddr >> 1);
        return (byte)((b4 >> ((pixelAddr & 1) * 4)) & 0x0F);
    }

    public void WriteBwBitmap(int pixelAddr, byte value)
    {
        if ((Dma.Bbf & 0x80) != 0)
        {
            int byteOff = pixelAddr >> 2;
            int shift = (pixelAddr & 3) * 2;
            byte cur = ReadBwRam(byteOff);
            byte updated = (byte)((cur & ~(0x03 << shift)) | ((value & 0x03) << shift));
            WriteBwRam(byteOff, updated, checkProtection: false);
            return;
        }

        int byteOff4 = pixelAddr >> 1;
        int shift4 = (pixelAddr & 1) * 4;
        byte cur4 = ReadBwRam(byteOff4);
        byte updated4 = (byte)((cur4 & ~(0x0F << shift4)) | ((value & 0x0F) << shift4));
        WriteBwRam(byteOff4, updated4, checkProtection: false);
    }

    public void WriteIram(int offset, byte value, bool fromSnes)
    {
        int idx = offset & 0x7FF;
        byte mask = (byte)(1 << (idx >> 8));
        byte wp = fromSnes ? Irq.Siwp : Irq.Ciwp;

        if ((wp & mask) == 0)
            return;

        Iram[idx] = value;
    }

    public struct Sa1BwConfig
    {
        public byte Bmaps;
        public byte Bmap;
        public byte Sbwe;
        public byte Cbwe;
        public byte Bwpa;
    }

    public struct Sa1Irq
    {
        public byte Ccnt;
        public byte Sie;
        public byte Scnt;
        public byte Cie;
        public byte Sfr;
        public byte Cfr;
        public byte Siwp;
        public byte Ciwp;
    }

    public struct Sa1Dma
    {
        public byte Dcnt;
        public byte Cdma;
        public byte Bbf;
        public int Sda;
        public int Dda;
        public ushort Dtc;
        public byte Cc2Line;
        public bool Cc1Active;
    }

    public struct Sa1Math
    {
        public byte Mcnt;
        public ushort Ma;
        public ushort Mb;
        public ulong Mr;
        public byte Overflow;
        public byte Vbd;
        public int Vda;
        public byte Vbit;
    }

    public struct Sa1Vectors
    {
        public ushort Crv;
        public ushort Cnv;
        public ushort Civ;
        public ushort Snv;
        public ushort Siv;
    }

    public struct Sa1Timer
    {
        public byte Tmc;
        public ushort Hcnt;
        public ushort Vcnt;
        public ushort Hpos;
        public ushort Vpos;
        public ushort LatchedH;
        public ushort LatchedV;
        public byte DotAccum;
    }

    public struct Sa1TimerAndVectors
    {
        public Sa1Vectors Vectors;
        public Sa1Timer Timer;
    }
}
