namespace SuperRombadil;

public static class SnesPpuColor
{
    public static ushort ApplyColorMath(
        SnesPpuState state,
        int x,
        ushort primaryColor,
        int mainLayer,
        byte mainObjPal,
        ushort secondaryColor,
        int secondaryLayer,
        bool addSubScreen,
        int clipMode,
        int preventMode,
        bool subtract,
        bool halfMath)
    {
        bool inColorWindow = SnesPpuWindow.IsMasked(state, 5, x);
        bool clipMain = clipMode == 3 || (clipMode == 1 && !inColorWindow) || (clipMode == 2 && inColorWindow);
        bool allowMath = preventMode == 0 || (preventMode == 1 && inColorWindow) || (preventMode == 2 && !inColorWindow);
        ushort finalMain = clipMain ? (ushort)0 : primaryColor;
        bool layerMath = (state.Cgadsub & (1 << mainLayer)) != 0 && (mainLayer != 4 || mainObjPal >= 4);

        if (!allowMath || !layerMath)
            return finalMain;

        bool subIsLayer = addSubScreen && secondaryLayer != 5;
        ushort partner = subIsLayer ? secondaryColor : state.FixedColor;
        return BlendColor(finalMain, partner, subtract, halfMath && !clipMain && (subIsLayer || !addSubScreen));
    }

    public static ushort BlendColor(ushort main, ushort sub, bool subtract, bool half)
    {
        int mr = main & 0x1F;
        int mg = (main >> 5) & 0x1F;
        int mb = (main >> 10) & 0x1F;
        int sr = sub & 0x1F;
        int sg = (sub >> 5) & 0x1F;
        int sb = (sub >> 10) & 0x1F;

        int r = subtract ? mr - sr : mr + sr;
        int g = subtract ? mg - sg : mg + sg;
        int b = subtract ? mb - sb : mb + sb;

        if (half)
        {
            r >>= 1;
            g >>= 1;
            b >>= 1;
        }

        r = Math.Clamp(r, 0, 31);
        g = Math.Clamp(g, 0, 31);
        b = Math.Clamp(b, 0, 31);
        return (ushort)(r | (g << 5) | (b << 10));
    }

    public static void WriteRgba(Span<byte> dst, ushort bgr555, int brightness)
    {
        int r = ((bgr555 & 0x1F) * brightness) / 15;
        int g = (((bgr555 >> 5) & 0x1F) * brightness) / 15;
        int b = (((bgr555 >> 10) & 0x1F) * brightness) / 15;
        dst[0] = (byte)((r << 3) | (r >> 2));
        dst[1] = (byte)((g << 3) | (g >> 2));
        dst[2] = (byte)((b << 3) | (b >> 2));
        dst[3] = 255;
    }

    public static void WriteRgbaHires(Span<byte> dst, ushort sub555, ushort main555, int brightness)
    {
        int sr = ((sub555 & 0x1F) * brightness) / 15;
        int sg = (((sub555 >> 5) & 0x1F) * brightness) / 15;
        int sb = (((sub555 >> 10) & 0x1F) * brightness) / 15;
        int mr = ((main555 & 0x1F) * brightness) / 15;
        int mg = (((main555 >> 5) & 0x1F) * brightness) / 15;
        int mb = (((main555 >> 10) & 0x1F) * brightness) / 15;
        int r = (((sr << 3) | (sr >> 2)) + ((mr << 3) | (mr >> 2))) >> 1;
        int g = (((sg << 3) | (sg >> 2)) + ((mg << 3) | (mg >> 2))) >> 1;
        int b = (((sb << 3) | (sb >> 2)) + ((mb << 3) | (mb >> 2))) >> 1;
        dst[0] = (byte)r;
        dst[1] = (byte)g;
        dst[2] = (byte)b;
        dst[3] = 255;
    }

    public static void ClearBlackRow(Span<byte> rowOut, int xStart, int xEnd)
    {
        for (int x = xStart; x < xEnd; x++)
        {
            int i = x * 4;
            rowOut[i] = 0;
            rowOut[i + 1] = 0;
            rowOut[i + 2] = 0;
            rowOut[i + 3] = 255;
        }
    }
}
