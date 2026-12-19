namespace SuperRombadil;

public static class SnesPpuBackground
{
    public static int GetBpp(int mode, int bg) => mode switch
    {
        0 => 2,
        1 => bg < 2 ? 4 : bg == 2 ? 2 : 0,
        2 => bg < 2 ? 4 : 0,
        3 => bg == 0 ? 8 : bg == 1 ? 4 : 0,
        4 => bg == 0 ? 8 : bg == 1 ? 2 : 0,
        5 => bg == 0 ? 4 : bg == 1 ? 2 : 0,
        6 => bg == 0 ? 4 : 0,
        _ => 0,
    };

    public static void RenderLayer(
        SnesPpuState state,
        SnesPpuMemory mem,
        int bg,
        int y,
        int xStart,
        int xEnd,
        Span<ushort> colorBuf,
        Span<byte> prioBuf,
        Span<ushort> subColorBuf,
        Span<byte> subPrioBuf)
    {
        int mode = state.BgMode;
        int bpp = GetBpp(mode, bg);

        if (bpp == 0)
            return;

        ref SnesPpuBgConfig cfg = ref state.Bgs[bg];
        bool hires = mode is 5 or 6;
        bool opt = mode is 2 or 4 or 6;
        bool directColor = bpp == 8 && (state.Cgwsel & 0b0000_0001) != 0;
        int mosaic = cfg.Mosaic ? state.MosaicSize : 1;
        int sampleY = (mosaic > 1 ? y - (y % mosaic) : y) + 1;
        int mapYBase = hires && state.Interlace ? (sampleY << 1) + (state.OddFrame ? 1 : 0) : sampleY;
        int tileW = hires || cfg.LargeTile ? 16 : 8;
        int tileH = cfg.LargeTile ? 16 : 8;
        int tileShiftX = tileW == 16 ? 4 : 3;
        int tileShiftY = tileH == 16 ? 4 : 3;
        int wordsPerTile = bpp * 4;
        ushort[] vram = mem.Vram;
        ushort[] cgram = mem.Cgram;

        if (!hires && !opt && mosaic == 1)
        {
            SnesPpuBackgroundStrip.Render(
                vram, cgram, in cfg, mode, bg, bpp, directColor, mapYBase + cfg.Vofs,
                tileW, tileShiftX, wordsPerTile, xStart, xEnd, colorBuf, prioBuf);
            return;
        }

        for (int x = xStart; x < xEnd; x++)
        {
            int sx = mosaic > 1 ? x - (x % mosaic) : x;
            int hofs = cfg.Hofs;
            int vofs = cfg.Vofs;

            if (opt)
                ApplyOffsetPerTile(state, vram, mode, bg, sx, ref hofs, ref vofs);

            int mapY = mapYBase + vofs;

            if (hires)
            {
                int evenX = (sx << 1) + (hofs << 1);
                SampleAndStore(
                    vram, cgram, in cfg, mode, bg, bpp, directColor, evenX, mapY,
                    tileW, tileH, tileShiftX, tileShiftY, wordsPerTile, x, subColorBuf, subPrioBuf);
                int oddX = mosaic > 1 ? evenX : evenX + 1;
                SampleAndStore(
                    vram, cgram, in cfg, mode, bg, bpp, directColor, oddX, mapY,
                    tileW, tileH, tileShiftX, tileShiftY, wordsPerTile, x, colorBuf, prioBuf);
            }
            else
            {
                int mapX = sx + hofs;
                SampleAndStore(
                    vram, cgram, in cfg, mode, bg, bpp, directColor, mapX, mapY,
                    tileW, tileH, tileShiftX, tileShiftY, wordsPerTile, x, colorBuf, prioBuf);
            }
        }
    }

    private static void SampleAndStore(
        ushort[] vram,
        ushort[] cgram,
        in SnesPpuBgConfig cfg,
        int mode,
        int bg,
        int bpp,
        bool directColor,
        int mapX,
        int mapY,
        int tileW,
        int tileH,
        int tileShiftX,
        int tileShiftY,
        int wordsPerTile,
        int x,
        Span<ushort> colorBuf,
        Span<byte> prioBuf)
    {
        ushort tileEntry = FetchTilemapEntry(vram, in cfg, mapX, mapY, tileShiftX, tileShiftY);
        int color = SampleTilePixel(vram, cfg.CharBase, wordsPerTile, bpp, tileEntry, mapX, mapY, tileW, tileH);

        if (color == 0)
        {
            prioBuf[x] = 0;
            return;
        }

        int pal = (tileEntry >> 10) & 7;
        colorBuf[x] = directColor ? DirectColor(color, pal) : cgram[GetCgramIndex(mode, bg, bpp, pal, color)];
        prioBuf[x] = (byte)(((tileEntry >> 13) & 1) + 1);
    }

    private static void ApplyOffsetPerTile(
        SnesPpuState state,
        ushort[] vram,
        int mode,
        int bg,
        int sx,
        ref int hofs,
        ref int vofs)
    {
        int fineX = hofs & 7;
        int tileCol = (sx + fineX) >> 3;

        if (tileCol == 0)
            return;

        ref SnesPpuBgConfig bg3 = ref state.Bgs[2];
        int optX = (bg3.Hofs & ~7) + ((tileCol - 1) << 3);
        int optY = bg3.Vofs;
        ushort hEntry = FetchTilemapEntry(vram, in bg3, optX, optY, 3, 3);
        int bitMask = bg == 0 ? 0x2000 : 0x4000;

        if (mode == 4)
        {
            if ((hEntry & bitMask) == 0)
                return;

            if ((hEntry & 0x8000) == 0)
                hofs = (hEntry & 0x03F8) | fineX;
            else vofs = hEntry & 0x03FF;

            return;
        }

        if ((hEntry & bitMask) != 0)
            hofs = (hEntry & 0x03F8) | fineX;

        ushort vEntry = FetchTilemapEntry(vram, in bg3, optX, optY + 8, 3, 3);

        if ((vEntry & bitMask) != 0)
            vofs = vEntry & 0x03FF;
    }

    private static ushort FetchTilemapEntry(
        ushort[] vram,
        in SnesPpuBgConfig cfg,
        int mapX,
        int mapY,
        int tileShiftX,
        int tileShiftY)
    {
        int tx = (mapX >> tileShiftX) & ((cfg.MapSize & 1) != 0 ? 63 : 31);
        int ty = (mapY >> tileShiftY) & ((cfg.MapSize & 2) != 0 ? 63 : 31);
        int screenOffset = 0;

        if (tx >= 32)
            screenOffset += 0x400;

        if (ty >= 32)
            screenOffset += (cfg.MapSize & 1) != 0 ? 0x800 : 0x400;

        int addr = (cfg.TilemapBase + screenOffset + ((ty & 31) << 5) + (tx & 31)) & 0x7FFF;
        return vram[addr];
    }

    private static int SampleTilePixel(
        ushort[] vram,
        ushort charBase,
        int wordsPerTile,
        int bpp,
        ushort entry,
        int mapX,
        int mapY,
        int tileW,
        int tileH)
    {
        int fx = mapX & (tileW - 1);
        int fy = mapY & (tileH - 1);

        if ((entry & 0x4000) != 0)
            fx = tileW - 1 - fx;

        if ((entry & 0x8000) != 0)
            fy = tileH - 1 - fy;

        int tile = ((entry & 0x3FF) + (fx >= 8 ? 1 : 0) + (fy >= 8 ? 16 : 0)) & 0x3FF;
        int shift = 7 - (fx & 7);
        int rowBase = (charBase + tile * wordsPerTile + (fy & 7)) & 0x7FFF;

        ushort w0 = vram[rowBase];
        int color = ((w0 >> shift) & 1) | (((w0 >> (shift + 8)) & 1) << 1);

        if (bpp >= 4)
        {
            ushort w1 = vram[(rowBase + 8) & 0x7FFF];
            color |= (((w1 >> shift) & 1) << 2) | (((w1 >> (shift + 8)) & 1) << 3);
        }

        if (bpp == 8)
        {
            ushort w2 = vram[(rowBase + 16) & 0x7FFF];
            ushort w3 = vram[(rowBase + 24) & 0x7FFF];
            color |= (((w2 >> shift) & 1) << 4) | (((w2 >> (shift + 8)) & 1) << 5);
            color |= (((w3 >> shift) & 1) << 6) | (((w3 >> (shift + 8)) & 1) << 7);
        }

        return color;
    }

    private static int GetCgramIndex(int mode, int bg, int bpp, int pal, int color)
    {
        if (bpp == 8)
            return color;

        if (bpp == 4)
            return (pal << 4) | color;

        return mode == 0 ? (bg << 5) | (pal << 2) | color : (pal << 2) | color;
    }

    internal static ushort DirectColor(int color, int pal)
    {
        int r = ((color & 0b0000_0111) << 2) | ((pal & 1) << 1);
        int g = (((color >> 3) & 0b0000_0111) << 2) | (pal & 2);
        int b = (((color >> 6) & 0b0000_0011) << 3) | (pal & 4);
        return (ushort)(r | (g << 5) | (b << 10));
    }
}
