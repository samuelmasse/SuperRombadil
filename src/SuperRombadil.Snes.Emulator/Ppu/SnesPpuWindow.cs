namespace SuperRombadil;

public static class SnesPpuWindow
{
    public static byte GetActiveLayerMask(SnesPpuState state)
    {
        byte mask = 0;
        byte w12 = state.W12Sel;
        byte w34 = state.W34Sel;
        byte wObj = state.WObjSel;

        if ((w12 & 0x0A) != 0) mask |= 0x01;
        if ((w12 & 0xA0) != 0) mask |= 0x02;
        if ((w34 & 0x0A) != 0) mask |= 0x04;
        if ((w34 & 0xA0) != 0) mask |= 0x08;
        if ((wObj & 0x0A) != 0) mask |= 0x10;
        if ((wObj & 0xA0) != 0) mask |= 0x20;
        return mask;
    }

    public static void FillRowMask(SnesPpuState state, byte activeMask, int xStart, int xEnd, Span<byte> winBuf)
    {
        winBuf.Slice(xStart, xEnd - xStart).Clear();
        int wh0 = state.Wh0;
        int wh1 = state.Wh1;
        int wh2 = state.Wh2;
        int wh3 = state.Wh3;

        for (int layer = 0; layer < 6; layer++)
        {
            byte bit = (byte)(1 << layer);

            if ((activeMask & bit) == 0)
                continue;

            byte sel = GetLayerWindowSelect(state, layer);
            bool en1 = (sel & 0b0010) != 0;
            bool en2 = (sel & 0b1000) != 0;
            bool inv1 = (sel & 0b0001) != 0;
            bool inv2 = (sel & 0b0100) != 0;

            if (en1 && !en2)
            {
                for (int x = xStart; x < xEnd; x++)
                {
                    if ((x >= wh0 && x <= wh1) ^ inv1)
                        winBuf[x] |= bit;
                }
            }
            else if (!en1 && en2)
            {
                for (int x = xStart; x < xEnd; x++)
                {
                    if ((x >= wh2 && x <= wh3) ^ inv2)
                        winBuf[x] |= bit;
                }
            }
            else
            {
                int logic = GetLayerWindowLogic(state, layer);

                for (int x = xStart; x < xEnd; x++)
                {
                    bool w1 = (x >= wh0 && x <= wh1) ^ inv1;
                    bool w2 = (x >= wh2 && x <= wh3) ^ inv2;
                    bool masked = logic switch
                    {
                        0 => w1 || w2,
                        1 => w1 && w2,
                        2 => w1 ^ w2,
                        _ => !(w1 ^ w2),
                    };

                    if (masked)
                        winBuf[x] |= bit;
                }
            }
        }
    }

    public static bool IsMasked(SnesPpuState state, int layer, int x)
    {
        byte sel = GetLayerWindowSelect(state, layer);
        bool en1 = (sel & 0b0010) != 0;
        bool en2 = (sel & 0b1000) != 0;

        if (!en1 && !en2)
            return false;

        bool w1 = (x >= state.Wh0 && x <= state.Wh1) ^ ((sel & 0b0001) != 0);
        bool w2 = (x >= state.Wh2 && x <= state.Wh3) ^ ((sel & 0b0100) != 0);

        if (en1 && !en2)
            return w1;

        if (!en1 && en2)
            return w2;

        int logic = GetLayerWindowLogic(state, layer);
        return logic switch
        {
            0 => w1 || w2,
            1 => w1 && w2,
            2 => w1 ^ w2,
            _ => !(w1 ^ w2),
        };
    }

    private static byte GetLayerWindowSelect(SnesPpuState state, int layer) => layer switch
    {
        0 => (byte)(state.W12Sel & 0x0F),
        1 => (byte)(state.W12Sel >> 4),
        2 => (byte)(state.W34Sel & 0x0F),
        3 => (byte)(state.W34Sel >> 4),
        4 => (byte)(state.WObjSel & 0x0F),
        _ => (byte)(state.WObjSel >> 4),
    };

    private static int GetLayerWindowLogic(SnesPpuState state, int layer) => layer switch
    {
        0 => state.WBgLog & 0b11,
        1 => (state.WBgLog >> 2) & 0b11,
        2 => (state.WBgLog >> 4) & 0b11,
        3 => (state.WBgLog >> 6) & 0b11,
        4 => state.WObjLog & 0b11,
        _ => (state.WObjLog >> 2) & 0b11,
    };
}
