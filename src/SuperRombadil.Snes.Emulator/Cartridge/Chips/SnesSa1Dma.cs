namespace SuperRombadil;

public static class SnesSa1Dma
{
    public static void WriteSharedDmaReg(SnesSa1State s, ushort addr, byte value)
    {
        switch (addr)
        {
            case 0x2231:
                s.Dma.Cdma = value;
                if ((value & 0x80) != 0)
                    s.Dma.Cc1Active = false;
                break;
            case 0x2232: s.Dma.Sda = (s.Dma.Sda & 0xFFFF00) | value; break;
            case 0x2233: s.Dma.Sda = (s.Dma.Sda & 0xFF00FF) | (value << 8); break;
            case 0x2234: s.Dma.Sda = (s.Dma.Sda & 0x00FFFF) | (value << 16); break;
            case 0x2235: s.Dma.Dda = (s.Dma.Dda & 0xFFFF00) | value; break;
            case 0x2236:
                s.Dma.Dda = (s.Dma.Dda & 0xFF00FF) | (value << 8);
                OnWriteDdaMid(s);
                break;
            case 0x2237:
                s.Dma.Dda = (s.Dma.Dda & 0x00FFFF) | (value << 16);
                OnWriteDdaHigh(s);
                break;
        }
    }

    public static void WriteBrf(SnesSa1State s, int index, byte value)
    {
        s.Brf[index] = value;

        if ((index & 7) != 7)
            return;

        if ((s.Dma.Dcnt & 0xB0) != 0xA0)
            return;

        ConvertCc2Row(s, index & 8);
    }

    public static byte ReadCc1Byte(SnesSa1State s, int bwAddr)
    {
        int bpp = GetBpp(s.Dma.Cdma);
        int bppShift = bpp == 2 ? 4 : bpp == 4 ? 5 : 6;
        int charsPerLine = 1 << ((s.Dma.Cdma >> 2) & 7);
        int rel = (bwAddr - (s.Dma.Sda & 0x3FFFF)) & 0x3FFFF;
        int tileIdx = rel >> bppShift;
        int byteInTile = rel & ((1 << bppShift) - 1);
        int tileX = tileIdx & (charsPerLine - 1);
        int tileY = tileIdx / charsPerLine;
        int rowY = (byteInTile >> 1) & 7;
        int plane = ((byteInTile >> 4) * 2) + (byteInTile & 1);
        int bitmapBase = (s.Dma.Sda & 0x3FFFF) + ((((tileY * 8) + rowY) * charsPerLine) + tileX) * bpp;

        byte result = 0;

        for (int px = 0; px < 8; px++)
        {
            int bitPos = px * bpp;
            byte packed = s.ReadBwRam(bitmapBase + (bitPos >> 3));
            byte color = (byte)(packed >> (bitPos & 7));

            if (((color >> plane) & 1) != 0)
                result |= (byte)(0x80 >> px);
        }

        return result;
    }

    public static void WriteMathReg(SnesSa1State s, ushort addr, byte value)
    {
        switch (addr)
        {
            case 0x2250:
                s.Math.Mcnt = (byte)(value & 3);
                if ((value & 2) != 0)
                {
                    s.Math.Mr = 0;
                    s.Math.Overflow = 0;
                }
                break;
            case 0x2251: s.Math.Ma = (ushort)((s.Math.Ma & 0xFF00) | value); break;
            case 0x2252: s.Math.Ma = (ushort)((s.Math.Ma & 0x00FF) | (value << 8)); break;
            case 0x2253: s.Math.Mb = (ushort)((s.Math.Mb & 0xFF00) | value); break;
            case 0x2254:
                s.Math.Mb = (ushort)((s.Math.Mb & 0x00FF) | (value << 8));
                ExecuteMath(s);
                break;
        }
    }

    public static void WriteVbpReg(SnesSa1State s, ushort addr, byte value)
    {
        switch (addr)
        {
            case 0x2258:
                s.Math.Vbd = value;
                if ((value & 0x80) == 0)
                    AdvanceVbp(s);
                break;
            case 0x2259: s.Math.Vda = (s.Math.Vda & 0xFFFF00) | value; break;
            case 0x225A: s.Math.Vda = (s.Math.Vda & 0xFF00FF) | (value << 8); break;
            case 0x225B:
                s.Math.Vda = (s.Math.Vda & 0x00FFFF) | (value << 16);
                s.Math.Vbit = 0;
                break;
        }
    }

    public static byte ReadVdp(SnesSa1State s, bool high)
    {
        int a = s.Math.Vda;
        uint b0 = s.ReadRomMapped((byte)(a >> 16), (ushort)a);
        uint b1 = s.ReadRomMapped((byte)((a + 1) >> 16), (ushort)(a + 1));
        uint b2 = s.ReadRomMapped((byte)((a + 2) >> 16), (ushort)(a + 2));
        ushort word = (ushort)((b0 | (b1 << 8) | (b2 << 16)) >> s.Math.Vbit);

        if (!high)
            return (byte)word;

        if ((s.Math.Vbd & 0x80) != 0)
            AdvanceVbp(s);

        return (byte)(word >> 8);
    }

    private static void AdvanceVbp(SnesSa1State s)
    {
        int len = s.Math.Vbd & 0x0F;

        if (len == 0)
            len = 16;

        int nextBit = s.Math.Vbit + len;
        s.Math.Vda = (s.Math.Vda + (nextBit >> 3)) & 0xFFFFFF;
        s.Math.Vbit = (byte)(nextBit & 7);
    }

    private static void OnWriteDdaMid(SnesSa1State s)
    {
        if ((s.Dma.Dcnt & 0x80) == 0)
            return;

        if ((s.Dma.Dcnt & 0x20) != 0)
        {
            if ((s.Dma.Dcnt & 0x10) != 0)
            {
                s.Dma.Cc1Active = true;
                s.Irq.Sfr |= 0x20;
            }
            else
            {
                s.Dma.Cc2Line = 0;
            }

            return;
        }

        if ((s.Dma.Dcnt & 0x04) == 0)
            RunNormalDma(s, destBwRam: false);
    }

    private static void OnWriteDdaHigh(SnesSa1State s)
    {
        if ((s.Dma.Dcnt & 0xA4) == 0x84)
            RunNormalDma(s, destBwRam: true);
    }

    private static void RunNormalDma(SnesSa1State s, bool destBwRam)
    {
        int srcDev = s.Dma.Dcnt & 3;
        int count = s.Dma.Dtc == 0 ? 65536 : s.Dma.Dtc;
        int src = s.Dma.Sda;
        int dst = s.Dma.Dda;

        for (int i = 0; i < count; i++)
        {
            byte data = srcDev switch
            {
                0 => s.ReadRomMapped((byte)(src >> 16), (ushort)src),
                1 => s.ReadBwRam(src),
                2 => s.Iram[src & 0x7FF],
                _ => 0,
            };

            if (destBwRam)
                s.WriteBwRam(dst, data, checkProtection: true);
            else
                s.WriteIram(dst, data, fromSnes: false);

            src = (src + 1) & 0xFFFFFF;
            dst = (dst + 1) & 0xFFFFFF;
        }

        s.Dma.Sda = src;
        s.Dma.Dda = dst;
        s.Dma.Dtc = 0;
        s.Irq.Cfr |= 0x20;
    }

    private static void ConvertCc2Row(SnesSa1State s, int brfOffset)
    {
        int bpp = GetBpp(s.Dma.Cdma);
        int bytesPerTile = bpp * 8;
        int ringMask = (bytesPerTile * 2) - 1;
        int tile = (s.Dma.Cc2Line >> 3) & 1;
        int row = s.Dma.Cc2Line & 7;
        int tileBase = (s.Dma.Dda & ~ringMask) + (tile * bytesPerTile);

        for (int p = 0; p < bpp; p++)
        {
            byte planeByte = 0;

            for (int px = 0; px < 8; px++)
            {
                if (((s.Brf[brfOffset + px] >> p) & 1) != 0)
                    planeByte |= (byte)(0x80 >> px);
            }

            int offset = ((p >> 1) * 16) + (row * 2) + (p & 1);
            s.Iram[(tileBase + offset) & 0x7FF] = planeByte;
        }

        s.Dma.Cc2Line = (byte)((s.Dma.Cc2Line + 1) & 15);
    }

    private static void ExecuteMath(SnesSa1State s)
    {
        if (s.Math.Mcnt == 0)
        {
            long prod = (short)s.Math.Ma * (long)(short)s.Math.Mb;
            s.Math.Mr = (ulong)(uint)prod;
            s.Math.Mb = 0;
            return;
        }

        if (s.Math.Mcnt == 1)
        {
            ExecuteDivide(s);
            return;
        }

        long acc = (long)(s.Math.Mr & 0xFF_FFFF_FFFFUL);

        if ((acc & 0x80_0000_0000L) != 0)
            acc -= 0x100_0000_0000L;

        long next = acc + ((short)s.Math.Ma * (long)(short)s.Math.Mb);
        s.Math.Overflow = next < -0x80_0000_0000L || next > 0x7F_FFFF_FFFFL ? (byte)0x80 : (byte)0;
        s.Math.Mr = (ulong)next & 0xFF_FFFF_FFFFUL;
        s.Math.Mb = 0;
    }

    private static void ExecuteDivide(SnesSa1State s)
    {
        int dividend = (short)s.Math.Ma;
        int divisor = s.Math.Mb;
        int q = 0;
        int r = 0;

        if (divisor != 0)
        {
            q = dividend / divisor;
            r = dividend % divisor;

            if (r < 0)
            {
                q--;
                r += divisor;
            }
        }

        s.Math.Mr = (ushort)q | ((ulong)(ushort)r << 16);
        s.Math.Ma = 0;
        s.Math.Mb = 0;
    }

    private static int GetBpp(byte cdma) => (cdma & 3) switch
    {
        0 => 8,
        1 => 4,
        _ => 2,
    };
}
