namespace SuperRombadil;

public static class SnesPpuMode7
{
    public static void Render(
        SnesPpuState state,
        SnesPpuMemory mem,
        int y,
        int xStart,
        int xEnd,
        Span<ushort> bg1Color,
        Span<byte> bg1Prio,
        Span<ushort> bg2Color,
        Span<byte> bg2Prio)
    {
        bool hFlip = (state.M7Sel & 0b0000_0001) != 0;
        bool vFlip = (state.M7Sel & 0b0000_0010) != 0;
        int screenOver = (state.M7Sel >> 6) & 0b11;
        bool directColor = (state.Cgwsel & 0b0000_0001) != 0;
        bool extBg = state.ExtBg;
        int mosaic = state.Bgs[0].Mosaic ? state.MosaicSize : 1;
        int sampleY = mosaic > 1 ? y - (y % mosaic) : y;
        int screenY = vFlip ? 255 - sampleY : sampleY;

        int orgX = Clip10(state.M7Hofs - state.M7X);
        int orgY = Clip10(state.M7Vofs - state.M7Y);
        int xBase = ((state.M7A * orgX) & ~0x3F) + ((state.M7B * orgY) & ~0x3F) + ((state.M7B * screenY) & ~0x3F) + (state.M7X << 8);
        int yBase = ((state.M7C * orgX) & ~0x3F) + ((state.M7D * orgY) & ~0x3F) + ((state.M7D * screenY) & ~0x3F) + (state.M7Y << 8);

        ushort[] vram = mem.Vram;
        ushort[] cgram = mem.Cgram;
        int m7a = state.M7A;
        int m7c = state.M7C;

        if (mosaic == 1 && !hFlip && !extBg && !directColor)
        {
            int curX = xBase + m7a * xStart;
            int curY = yBase + m7c * xStart;
            bg2Prio.Slice(xStart, xEnd - xStart).Clear();

            for (int x = xStart; x < xEnd; x++, curX += m7a, curY += m7c)
            {
                int color = SampleTexel(vram, curX >> 8, curY >> 8, screenOver);

                if (color == 0)
                    bg1Prio[x] = 0;
                else
                {
                    bg1Color[x] = cgram[color];
                    bg1Prio[x] = 1;
                }
            }

            return;
        }

        for (int x = xStart; x < xEnd; x++)
        {
            int sx = mosaic > 1 ? x - (x % mosaic) : x;
            int screenX = hFlip ? 255 - sx : sx;
            int tx = (xBase + m7a * screenX) >> 8;
            int ty = (yBase + m7c * screenX) >> 8;
            int color = SampleTexel(vram, tx, ty, screenOver);

            bg1Prio[x] = 0;
            bg2Prio[x] = 0;

            if (color != 0)
            {
                bg1Color[x] = directColor ? DirectColor(color) : cgram[color];
                bg1Prio[x] = 1;
            }

            if (extBg && (color & 0x7F) != 0)
            {
                bg2Color[x] = cgram[color & 0x7F];
                bg2Prio[x] = (byte)(((color >> 7) & 1) + 1);
            }
        }
    }

    private static int SampleTexel(ushort[] vram, int tx, int ty, int screenOver)
    {
        bool outOfBounds = (tx & ~0x3FF) != 0 || (ty & ~0x3FF) != 0;

        if (outOfBounds)
        {
            if (screenOver == 2)
                return 0;

            if (screenOver == 3)
                return (vram[((ty & 7) << 3) + (tx & 7)] >> 8) & 0xFF;
        }

        int wx = tx & 0x3FF;
        int wy = ty & 0x3FF;
        int tile = vram[((wy >> 3) << 7) + (wx >> 3)] & 0xFF;
        return (vram[(tile << 6) + ((wy & 7) << 3) + (wx & 7)] >> 8) & 0xFF;
    }

    private static int Clip10(int value) => (value & 0x2000) != 0 ? (value | ~0x3FF) : (value & 0x3FF);

    private static ushort DirectColor(int color)
    {
        int r = (color & 0b0000_0111) << 2;
        int g = ((color >> 3) & 0b0000_0111) << 2;
        int b = ((color >> 6) & 0b0000_0011) << 3;
        return (ushort)(r | (g << 5) | (b << 10));
    }
}
