namespace SuperRombadil;

public static class SnesPpuColor
{
    private static readonly byte[] ChannelByteLut = BuildChannelByteLut();
    private static readonly uint[] RedRgbaLut = BuildChannelRgbaLut(0, includeAlpha: true);
    private static readonly uint[] GreenRgbaLut = BuildChannelRgbaLut(1, includeAlpha: false);
    private static readonly uint[] BlueRgbaLut = BuildChannelRgbaLut(2, includeAlpha: false);
    private static readonly uint BlackRgba32 = PackRgba(0, 0, 0, 255);

    public static void GetBrightnessLuts(
        int brightness,
        out ReadOnlySpan<uint> rLut,
        out ReadOnlySpan<uint> gLut,
        out ReadOnlySpan<uint> bLut)
    {
        int off = brightness << 5;
        rLut = RedRgbaLut.AsSpan(off, 32);
        gLut = GreenRgbaLut.AsSpan(off, 32);
        bLut = BlueRgbaLut.AsSpan(off, 32);
    }

    public static ushort ApplyColorMath(
        SnesPpuState state,
        bool inColorWindow,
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
        int off = brightness << 5;
        dst[0] = ChannelByteLut[off + (bgr555 & 0x1F)];
        dst[1] = ChannelByteLut[off + ((bgr555 >> 5) & 0x1F)];
        dst[2] = ChannelByteLut[off + ((bgr555 >> 10) & 0x1F)];
        dst[3] = 255;
    }

    public static void WriteRgbaHires(Span<byte> dst, ushort sub555, ushort main555, int brightness)
    {
        int off = brightness << 5;
        int r = (ChannelByteLut[off + (sub555 & 0x1F)] + ChannelByteLut[off + (main555 & 0x1F)]) >> 1;
        int g = (ChannelByteLut[off + ((sub555 >> 5) & 0x1F)] + ChannelByteLut[off + ((main555 >> 5) & 0x1F)]) >> 1;
        int b = (ChannelByteLut[off + ((sub555 >> 10) & 0x1F)] + ChannelByteLut[off + ((main555 >> 10) & 0x1F)]) >> 1;
        dst[0] = (byte)r;
        dst[1] = (byte)g;
        dst[2] = (byte)b;
        dst[3] = 255;
    }

    public static void ClearBlackRow(Span<byte> rowOut, int xStart, int xEnd) =>
        MemoryMarshal.Cast<byte, uint>(rowOut).Slice(xStart, xEnd - xStart).Fill(BlackRgba32);

    private static byte[] BuildChannelByteLut()
    {
        var lut = new byte[16 * 32];

        for (int b = 0; b < 16; b++)
        {
            for (int c = 0; c < 32; c++)
            {
                int scaled = (c * b) / 15;
                lut[(b << 5) | c] = (byte)((scaled << 3) | (scaled >> 2));
            }
        }

        return lut;
    }

    private static uint[] BuildChannelRgbaLut(int channelIndex, bool includeAlpha)
    {
        var lut = new uint[16 * 32];

        for (int i = 0; i < lut.Length; i++)
        {
            byte val = ChannelByteLut[i];
            byte r = channelIndex == 0 ? val : (byte)0;
            byte g = channelIndex == 1 ? val : (byte)0;
            byte b = channelIndex == 2 ? val : (byte)0;
            byte a = includeAlpha ? (byte)255 : (byte)0;
            lut[i] = PackRgba(r, g, b, a);
        }

        return lut;
    }

    private static uint PackRgba(byte r, byte g, byte b, byte a)
    {
        Span<byte> px = [r, g, b, a];
        return MemoryMarshal.Read<uint>(px);
    }
}
