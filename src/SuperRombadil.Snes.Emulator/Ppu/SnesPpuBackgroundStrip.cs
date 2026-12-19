namespace SuperRombadil;

internal static class SnesPpuBackgroundStrip
{
    public static void Render(
        ushort[] vram,
        ushort[] cgram,
        in SnesPpuBgConfig cfg,
        int mode,
        int bg,
        int bpp,
        bool directColor,
        int mapY,
        int tileSize,
        int tileShift,
        int wordsPerTile,
        int xStart,
        int xEnd,
        Span<ushort> colorBuf,
        Span<byte> prioBuf)
    {
        int txMask = (cfg.MapSize & 1) != 0 ? 63 : 31;
        int tyMask = (cfg.MapSize & 2) != 0 ? 63 : 31;
        int ty = (mapY >> tileShift) & tyMask;
        int yScreenOff = ty >= 32 ? ((cfg.MapSize & 1) != 0 ? 0x800 : 0x400) : 0;
        int mapRowBase = cfg.TilemapBase + yScreenOff + ((ty & 31) << 5);
        int fyBase = mapY & (tileSize - 1);
        int fyFlip = tileSize - 1 - fyBase;
        int charBase = cfg.CharBase;
        int hofs = cfg.Hofs;
        int mode0BgBase = mode == 0 ? (bg << 5) : 0;
        int x = xStart;

        while (x < xEnd)
        {
            int mapX = x + hofs;
            int tx = (mapX >> tileShift) & txMask;
            ushort entry = vram[(mapRowBase + (tx >= 32 ? 0x400 : 0) + (tx & 31)) & 0x7FFF];
            int fx = mapX & (tileSize - 1);
            int subFx = fx & 7;
            int count = Math.Min(8 - subFx, xEnd - x);
            bool hFlip = (entry & 0x4000) != 0;
            bool vFlip = (entry & 0x8000) != 0;
            int fy = vFlip ? fyFlip : fyBase;
            int subTileX = tileSize == 16 && ((hFlip ? 15 - fx : fx) >= 8) ? 1 : 0;
            int tile = ((entry & 0x3FF) + subTileX + (fy >= 8 ? 16 : 0)) & 0x3FF;
            int rowBase = (charBase + tile * wordsPerTile + (fy & 7)) & 0x7FFF;
            byte prio = (byte)(((entry >> 13) & 1) + 1);
            int pal = (entry >> 10) & 7;
            int shift = hFlip ? subFx : 7 - subFx;
            int step = hFlip ? 1 : -1;

            if (bpp == 4)
                Decode4Bpp(vram, cgram, rowBase, pal << 4, prio, shift, step, x, count, colorBuf, prioBuf);
            else if (bpp == 2)
                Decode2Bpp(vram, cgram, rowBase, mode0BgBase | (pal << 2), prio, shift, step, x, count, colorBuf, prioBuf);
            else
                Decode8Bpp(vram, cgram, rowBase, pal, directColor, prio, shift, step, x, count, colorBuf, prioBuf);

            x += count;
        }
    }

    private static void Decode4Bpp(
        ushort[] vram,
        ushort[] cgram,
        int rowBase,
        int cgramBase,
        byte prio,
        int shift,
        int step,
        int x,
        int count,
        Span<ushort> colorBuf,
        Span<byte> prioBuf)
    {
        ushort w0 = vram[rowBase];
        ushort w1 = vram[(rowBase + 8) & 0x7FFF];

        if ((w0 | w1) == 0)
        {
            prioBuf.Slice(x, count).Clear();
            return;
        }

        for (int k = 0; k < count; k++, shift += step)
        {
            int c = ((w0 >> shift) & 1)
                | (((w0 >> (shift + 8)) & 1) << 1)
                | (((w1 >> shift) & 1) << 2)
                | (((w1 >> (shift + 8)) & 1) << 3);

            if (c == 0)
                prioBuf[x + k] = 0;
            else
            {
                colorBuf[x + k] = cgram[cgramBase | c];
                prioBuf[x + k] = prio;
            }
        }
    }

    private static void Decode2Bpp(
        ushort[] vram,
        ushort[] cgram,
        int rowBase,
        int cgramBase,
        byte prio,
        int shift,
        int step,
        int x,
        int count,
        Span<ushort> colorBuf,
        Span<byte> prioBuf)
    {
        ushort w0 = vram[rowBase];

        if (w0 == 0)
        {
            prioBuf.Slice(x, count).Clear();
            return;
        }

        for (int k = 0; k < count; k++, shift += step)
        {
            int c = ((w0 >> shift) & 1) | (((w0 >> (shift + 8)) & 1) << 1);

            if (c == 0)
                prioBuf[x + k] = 0;
            else
            {
                colorBuf[x + k] = cgram[cgramBase | c];
                prioBuf[x + k] = prio;
            }
        }
    }

    private static void Decode8Bpp(
        ushort[] vram,
        ushort[] cgram,
        int rowBase,
        int pal,
        bool directColor,
        byte prio,
        int shift,
        int step,
        int x,
        int count,
        Span<ushort> colorBuf,
        Span<byte> prioBuf)
    {
        ushort w0 = vram[rowBase];
        ushort w1 = vram[(rowBase + 8) & 0x7FFF];
        ushort w2 = vram[(rowBase + 16) & 0x7FFF];
        ushort w3 = vram[(rowBase + 24) & 0x7FFF];

        if ((w0 | w1 | w2 | w3) == 0)
        {
            prioBuf.Slice(x, count).Clear();
            return;
        }

        for (int k = 0; k < count; k++, shift += step)
        {
            int c = ((w0 >> shift) & 1)
                | (((w0 >> (shift + 8)) & 1) << 1)
                | (((w1 >> shift) & 1) << 2)
                | (((w1 >> (shift + 8)) & 1) << 3)
                | (((w2 >> shift) & 1) << 4)
                | (((w2 >> (shift + 8)) & 1) << 5)
                | (((w3 >> shift) & 1) << 6)
                | (((w3 >> (shift + 8)) & 1) << 7);

            if (c == 0)
                prioBuf[x + k] = 0;
            else
            {
                colorBuf[x + k] = directColor ? SnesPpuBackground.DirectColor(c, pal) : cgram[c];
                prioBuf[x + k] = prio;
            }
        }
    }
}
