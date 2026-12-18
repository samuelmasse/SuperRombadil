namespace SuperRombadil;

public static class SnesPpuWindow
{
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
