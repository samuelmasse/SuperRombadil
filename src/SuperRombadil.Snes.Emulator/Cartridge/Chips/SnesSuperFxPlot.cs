namespace SuperRombadil;

public static class SnesSuperFxPlot
{
    public static void WriteColor(SnesSuperFxState s, byte src)
    {
        byte val = (s.Draw.Por & 0x04) != 0 ? (byte)((src & 0xF0) | (src >> 4)) : src;

        if ((s.Draw.Por & 0x08) != 0)
            s.Draw.Colr = (byte)((s.Draw.Colr & 0xF0) | (val & 0x0F));
        else
            s.Draw.Colr = val;
    }

    public static void Plot(SnesSuperFxState s)
    {
        byte x = (byte)s.R[1];
        byte y = (byte)s.R[2];
        s.R[1]++;

        int bpp = GetBpp(s.Draw.Scmr);
        byte color = s.Draw.Colr;

        if ((s.Draw.Por & 0x02) != 0 && bpp != 8 && ((x ^ y) & 1) != 0)
            color = (byte)(color >> 4);

        if ((s.Draw.Por & 0x01) == 0 && IsTransparent(color, bpp, (s.Draw.Por & 0x08) != 0))
            return;

        byte tileX = (byte)(x & 0xF8);

        if (s.Cache.PixelValid != 0 && (s.Cache.PixelX != tileX || s.Cache.PixelY != y))
            Flush(s);

        s.Cache.PixelX = tileX;
        s.Cache.PixelY = y;
        int bitIndex = x & 7;
        s.PixelData[bitIndex] = color;
        s.Cache.PixelValid |= (byte)(1 << bitIndex);

        if (s.Cache.PixelValid == 0xFF)
            Flush(s);
    }

    public static byte ReadPixel(SnesSuperFxState s)
    {
        Flush(s);
        byte x = (byte)s.R[1];
        byte y = (byte)s.R[2];
        int bpp = GetBpp(s.Draw.Scmr);
        int rowAddr = ComputeRowAddr(s, x, y, bpp);
        byte mask = (byte)(0x80 >> (x & 7));
        byte result = 0;

        for (int p = 0; p < bpp; p += 2)
        {
            int pairOffset = (p >> 1) * 16;
            byte plane0 = s.ReadGsuRam(s.Bus.Rambr, (ushort)(rowAddr + pairOffset));
            byte plane1 = s.ReadGsuRam(s.Bus.Rambr, (ushort)(rowAddr + pairOffset + 1));

            if ((plane0 & mask) != 0)
                result |= (byte)(1 << p);

            if ((plane1 & mask) != 0)
                result |= (byte)(1 << (p + 1));
        }

        s.CycleBudget -= 20;
        return result;
    }

    public static void Flush(SnesSuperFxState s)
    {
        if (s.Cache.PixelValid == 0)
            return;

        int bpp = GetBpp(s.Draw.Scmr);
        int rowAddr = ComputeRowAddr(s, s.Cache.PixelX, s.Cache.PixelY, bpp);
        byte valid = s.Cache.PixelValid;

        for (int p = 0; p < bpp; p += 2)
        {
            int pairOffset = (p >> 1) * 16;
            ushort addr0 = (ushort)(rowAddr + pairOffset);
            ushort addr1 = (ushort)(rowAddr + pairOffset + 1);
            byte plane0 = valid == 0xFF ? (byte)0 : s.ReadGsuRam(s.Bus.Rambr, addr0);
            byte plane1 = valid == 0xFF ? (byte)0 : s.ReadGsuRam(s.Bus.Rambr, addr1);
            ApplyPlanePair(s.PixelData, valid, p, ref plane0, ref plane1);
            s.WriteGsuRam(s.Bus.Rambr, addr0, plane0);
            s.WriteGsuRam(s.Bus.Rambr, addr1, plane1);
        }

        s.Cache.PixelValid = 0;
        s.CycleBudget -= bpp * 2;
    }

    private static void ApplyPlanePair(byte[] pixels, byte valid, int plane, ref byte p0, ref byte p1)
    {
        for (int i = 0; i < 8; i++)
        {
            if ((valid & (1 << i)) == 0)
                continue;

            byte bit = (byte)(0x80 >> i);
            byte c = pixels[i];
            p0 = ((c >> plane) & 1) != 0 ? (byte)(p0 | bit) : (byte)(p0 & ~bit);
            p1 = ((c >> (plane + 1)) & 1) != 0 ? (byte)(p1 | bit) : (byte)(p1 & ~bit);
        }
    }

    private static int ComputeRowAddr(SnesSuperFxState s, byte x, byte y, int bpp)
    {
        int ht = ((s.Draw.Scmr >> 2) & 1) | ((s.Draw.Scmr >> 4) & 2);

        if ((s.Draw.Por & 0x10) != 0)
            ht = 3;

        int tileNo = ht switch
        {
            0 => ((x >> 3) * 0x10) + (y >> 3),
            1 => ((x >> 3) * 0x14) + (y >> 3),
            2 => ((x >> 3) * 0x18) + (y >> 3),
            _ => ((y & 0x80) << 2) | ((x & 0x80) << 1) | ((y & 0x78) << 1) | ((x & 0x78) >> 3),
        };

        return (s.Draw.Scbr << 10) + (tileNo * bpp * 8) + ((y & 7) << 1);
    }

    private static int GetBpp(byte scmr) => (scmr & 3) switch
    {
        0 => 2,
        3 => 8,
        _ => 4,
    };

    private static bool IsTransparent(byte color, int bpp, bool freezeHigh)
    {
        byte mask = bpp == 2 ? (byte)0x03 : (bpp == 4 || freezeHigh ? (byte)0x0F : (byte)0xFF);
        return (color & mask) == 0;
    }
}
