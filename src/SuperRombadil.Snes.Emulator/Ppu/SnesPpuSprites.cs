namespace SuperRombadil;

public static class SnesPpuSprites
{
    public static void RenderScanline(
        SnesPpuState state,
        SnesPpuMemory mem,
        int y,
        Span<ushort> colorBuf,
        Span<byte> prioBuf,
        Span<byte> palBuf)
    {
        byte obsel = state.Obsel;
        int sizeSelect = (obsel >> 5) & 0b111;
        int baseWord = (obsel & 0b111) << 13;
        int gapWords = (((obsel >> 3) & 0b11) + 1) << 12;
        int first = mem.OamFirstSprite;
        byte[] oam = mem.Oam;

        Span<int> visible = stackalloc int[32];
        int visibleCount = 0;
        bool rangeOver = false;

        for (int i = 0; i < 128; i++)
        {
            int idx = (first + i) & 0x7F;
            int lowOff = idx << 2;
            byte highBits = (byte)((oam[0x200 + (idx >> 2)] >> ((idx & 3) << 1)) & 0b11);
            int x = oam[lowOff] | ((highBits & 1) != 0 ? -256 : 0);
            bool large = (highBits & 2) != 0;
            var (w, h) = GetSize(sizeSelect, large);

            if (x != -256 && (x + w <= 0 || x >= 256))
                continue;

            int spriteRow = (y - oam[lowOff + 1]) & 0xFF;

            if (spriteRow >= h)
                continue;

            if (visibleCount == 32)
            {
                rangeOver = true;
                break;
            }

            visible[visibleCount++] = idx;
        }

        int sliverCount = 0;
        bool timeOver = false;
        ushort[] vram = mem.Vram;
        ushort[] cgram = mem.Cgram;

        for (int s = visibleCount - 1; s >= 0; s--)
        {
            int idx = visible[s];
            DrawSprite(
                oam, vram, cgram, idx, sizeSelect, baseWord, gapWords, y,
                colorBuf, prioBuf, palBuf, ref sliverCount, ref timeOver);
        }

        state.SetSpriteOverflow(rangeOver, timeOver);
    }

    private static void DrawSprite(
        byte[] oam,
        ushort[] vram,
        ushort[] cgram,
        int idx,
        int sizeSelect,
        int baseWord,
        int gapWords,
        int y,
        Span<ushort> colorBuf,
        Span<byte> prioBuf,
        Span<byte> palBuf,
        ref int sliverCount,
        ref bool timeOver)
    {
        int lowOff = idx << 2;
        byte highBits = (byte)((oam[0x200 + (idx >> 2)] >> ((idx & 3) << 1)) & 0b11);
        int x = oam[lowOff] | ((highBits & 1) != 0 ? -256 : 0);
        var (w, h) = GetSize(sizeSelect, (highBits & 2) != 0);
        int row = (y - oam[lowOff + 1]) & 0xFF;
        byte tileNum = oam[lowOff + 2];
        byte attr = oam[lowOff + 3];
        bool hFlip = (attr & 0b0100_0000) != 0;
        bool vFlip = (attr & 0b1000_0000) != 0;
        int pal = (attr >> 1) & 0b111;
        byte prio = (byte)(((attr >> 4) & 0b11) + 1);
        int nameBase = baseWord + ((attr & 1) != 0 ? gapWords : 0);
        int fy = vFlip ? h - 1 - row : row;
        int tileRow = (((tileNum >> 4) & 0x0F) + (fy >> 3)) & 0x0F;
        int tilesWide = w >> 3;

        for (int tx = 0; tx < tilesWide; tx++)
        {
            int screenTileX = x + (tx << 3);

            if (x != -256 && (screenTileX <= -8 || screenTileX >= 256))
                continue;

            if (sliverCount >= 34)
            {
                timeOver = true;
                continue;
            }

            sliverCount++;

            if (screenTileX <= -8 || screenTileX >= 256)
                continue;

            int srcTileX = hFlip ? tilesWide - 1 - tx : tx;
            int tileCol = ((tileNum & 0x0F) + srcTileX) & 0x0F;
            int tileAddr = (nameBase + (((tileRow << 4) | tileCol) << 4) + (fy & 7)) & 0x7FFF;
            DrawSliver(vram, cgram, tileAddr, screenTileX, hFlip, pal, prio, colorBuf, prioBuf, palBuf);
        }
    }

    private static void DrawSliver(
        ushort[] vram,
        ushort[] cgram,
        int tileAddr,
        int screenTileX,
        bool hFlip,
        int pal,
        byte prio,
        Span<ushort> colorBuf,
        Span<byte> prioBuf,
        Span<byte> palBuf)
    {
        ushort w0 = vram[tileAddr];
        ushort w1 = vram[(tileAddr + 8) & 0x7FFF];

        if ((w0 | w1) == 0)
            return;

        int pxStart = Math.Max(0, -screenTileX);
        int pxEnd = Math.Min(8, 256 - screenTileX);
        int cgramBase = 128 + (pal << 4);
        byte palByte = (byte)pal;

        for (int px = pxStart; px < pxEnd; px++)
        {
            int shift = hFlip ? px : 7 - px;
            int color = ((w0 >> shift) & 1)
                | (((w0 >> (shift + 8)) & 1) << 1)
                | (((w1 >> shift) & 1) << 2)
                | (((w1 >> (shift + 8)) & 1) << 3);

            if (color == 0)
                continue;

            int screenX = screenTileX + px;
            colorBuf[screenX] = cgram[cgramBase + color];
            prioBuf[screenX] = prio;
            palBuf[screenX] = palByte;
        }
    }

    private static (int Width, int Height) GetSize(int select, bool large) => select switch
    {
        0 => large ? (16, 16) : (8, 8),
        1 => large ? (32, 32) : (8, 8),
        2 => large ? (64, 64) : (8, 8),
        3 => large ? (32, 32) : (16, 16),
        4 => large ? (64, 64) : (16, 16),
        5 => large ? (64, 64) : (32, 32),
        6 => large ? (32, 64) : (16, 32),
        _ => large ? (32, 32) : (16, 32),
    };
}
