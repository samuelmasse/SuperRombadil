namespace SuperRombadil;

public class SnesPpu(Memory<byte> framebuffer)
{
    public const int ScreenWidth = 256;
    public const int ScreenHeight = 224;

    private readonly SnesPpuMemory memory = new();
    private readonly SnesPpuState state = new();
    private readonly ushort[] layerColors = new ushort[5 * ScreenWidth];
    private readonly byte[] layerPrios = new byte[5 * ScreenWidth];
    private readonly byte[] objPals = new byte[ScreenWidth];

    public bool Interlace => state.Interlace;
    public bool Overscan => state.Overscan;
    public SnesPpuMemory Memory => memory;
    public SnesPpuState State => state;

    public void Reset()
    {
        memory.Reset();
        state.Reset();
        framebuffer.Span.Clear();
    }

    public void BeginFrame(bool oddFrame) => state.BeginFrame(oddFrame);

    public void EnterVBlank()
    {
        if (!state.ForceBlank)
            memory.ReloadOamAddress();
    }

    public void LatchCounters(int dot, int scanline) => state.LatchCounters(dot, scanline);

    public void WriteRegister(byte reg, byte value) => state.WriteRegister(reg, value, memory);

    public byte ReadRegister(byte reg, byte openBus, int dot, int scanline) =>
        state.ReadRegister(reg, openBus, dot, scanline, memory);

    public void RenderScanline(int scanline)
    {
        int y = scanline - 1;

        if ((uint)y >= ScreenHeight)
            return;

        Span<byte> rowOut = framebuffer.Span.Slice(y * ScreenWidth * 4, ScreenWidth * 4);

        if (state.ForceBlank)
        {
            ClearBlackRow(rowOut);
            return;
        }

        layerPrios.AsSpan().Clear();
        RenderActiveLayers(y);
        CompositeRow(rowOut);
    }

    private void RenderActiveLayers(int y)
    {
        byte enabled = (byte)(state.Tm | state.Ts);

        if (state.BgMode == 7)
        {
            if ((enabled & 0b0000_0011) != 0)
            {
                SnesPpuMode7.Render(
                    state, memory, y,
                    layerColors.AsSpan(0, ScreenWidth), layerPrios.AsSpan(0, ScreenWidth),
                    layerColors.AsSpan(ScreenWidth, ScreenWidth), layerPrios.AsSpan(ScreenWidth, ScreenWidth));
            }
        }
        else
        {
            for (int bg = 0; bg < 4; bg++)
            {
                if ((enabled & (1 << bg)) == 0)
                    continue;

                int off = bg * ScreenWidth;
                var bgColor = layerColors.AsSpan(off, ScreenWidth);
                var bgPrio = layerPrios.AsSpan(off, ScreenWidth);
                SnesPpuBackground.RenderLayer(state, memory, bg, y, bgColor, bgPrio);
            }
        }

        if ((enabled & 0b0001_0000) != 0)
        {
            SnesPpuSprites.RenderScanline(
                state, memory, y,
                layerColors.AsSpan(4 * ScreenWidth, ScreenWidth),
                layerPrios.AsSpan(4 * ScreenWidth, ScreenWidth),
                objPals);
        }
    }

    private void CompositeRow(Span<byte> rowOut)
    {
        int brightness = state.Brightness;
        ushort backdrop = memory.Cgram[0];
        bool addSubScreen = (state.Cgwsel & 0b0000_0010) != 0;
        int clipMode = (state.Cgwsel >> 6) & 0b11;
        int preventMode = (state.Cgwsel >> 4) & 0b11;
        bool subtract = (state.Cgadsub & 0b1000_0000) != 0;
        bool halfMath = (state.Cgadsub & 0b0100_0000) != 0;

        for (int x = 0; x < ScreenWidth; x++)
        {
            var (mainColor, mainLayer, mainObjPal) = ResolvePixel(x, state.Tm, state.Tmw, backdrop);
            ushort finalBgr = ApplyColorMath(
                x, mainColor, mainLayer, mainObjPal, backdrop, addSubScreen, clipMode, preventMode, subtract, halfMath);
            WriteRgba(rowOut.Slice(x * 4, 4), finalBgr, brightness);
        }
    }

    private ushort ApplyColorMath(
        int x,
        ushort mainColor,
        int mainLayer,
        byte mainObjPal,
        ushort backdrop,
        bool addSubScreen,
        int clipMode,
        int preventMode,
        bool subtract,
        bool halfMath)
    {
        bool inColorWindow = SnesPpuWindow.IsMasked(state, 5, x);
        bool clipMain = clipMode == 3 || (clipMode == 1 && !inColorWindow) || (clipMode == 2 && inColorWindow);
        bool allowMath = preventMode == 0 || (preventMode == 1 && inColorWindow) || (preventMode == 2 && !inColorWindow);
        ushort finalMain = clipMain ? (ushort)0 : mainColor;
        bool layerMath = (state.Cgadsub & (1 << mainLayer)) != 0 && (mainLayer != 4 || mainObjPal >= 4);

        if (!allowMath || !layerMath)
            return finalMain;

        ushort subColor = state.FixedColor;
        bool subIsLayer = false;

        if (addSubScreen)
        {
            var (sc, sl, _) = ResolvePixel(x, state.Ts, state.Tsw, backdrop);

            if (sl != 5)
            {
                subColor = sc;
                subIsLayer = true;
            }
        }

        return BlendColor(finalMain, subColor, subtract, halfMath && !clipMain && (subIsLayer || !addSubScreen));
    }

    private (ushort Color, int Layer, byte ObjPal) ResolvePixel(int x, byte enableMask, byte windowMask, ushort backdrop)
    {
        int mode = state.BgMode;

        if (mode == 1 && state.Bg3Priority && TryBg(2, 2, x, enableMask, windowMask, out ushort c3))
            return (c3, 2, 0);

        if (TryObj(4, x, enableMask, windowMask, out ushort o3, out byte p3))
            return (o3, 4, p3);

        if (mode is 0 or 1)
            return ResolveMode01(x, enableMask, windowMask, backdrop, mode);

        if (mode == 7)
            return ResolveMode7(x, enableMask, windowMask, backdrop);

        return ResolveMode2To6(x, enableMask, windowMask, backdrop);
    }

    private (ushort Color, int Layer, byte ObjPal) ResolveMode01(int x, byte en, byte win, ushort backdrop, int mode)
    {
        if (TryBg(0, 2, x, en, win, out ushort c)) return (c, 0, 0);
        if (TryBg(1, 2, x, en, win, out c)) return (c, 1, 0);
        if (TryObj(3, x, en, win, out c, out byte p)) return (c, 4, p);
        if (TryBg(0, 1, x, en, win, out c)) return (c, 0, 0);
        if (TryBg(1, 1, x, en, win, out c)) return (c, 1, 0);
        if (TryObj(2, x, en, win, out c, out p)) return (c, 4, p);
        if (!(mode == 1 && state.Bg3Priority) && TryBg(2, 2, x, en, win, out c)) return (c, 2, 0);
        if (mode == 0 && TryBg(3, 2, x, en, win, out c)) return (c, 3, 0);
        if (TryObj(1, x, en, win, out c, out p)) return (c, 4, p);
        if (TryBg(2, 1, x, en, win, out c)) return (c, 2, 0);
        if (mode == 0 && TryBg(3, 1, x, en, win, out c)) return (c, 3, 0);
        return (backdrop, 5, 0);
    }

    private (ushort Color, int Layer, byte ObjPal) ResolveMode2To6(int x, byte en, byte win, ushort backdrop)
    {
        if (TryBg(0, 2, x, en, win, out ushort c)) return (c, 0, 0);
        if (TryObj(3, x, en, win, out c, out byte p)) return (c, 4, p);
        if (TryBg(1, 2, x, en, win, out c)) return (c, 1, 0);
        if (TryObj(2, x, en, win, out c, out p)) return (c, 4, p);
        if (TryBg(0, 1, x, en, win, out c)) return (c, 0, 0);
        if (TryObj(1, x, en, win, out c, out p)) return (c, 4, p);
        if (TryBg(1, 1, x, en, win, out c)) return (c, 1, 0);
        return (backdrop, 5, 0);
    }

    private (ushort Color, int Layer, byte ObjPal) ResolveMode7(int x, byte en, byte win, ushort backdrop)
    {
        if (TryObj(3, x, en, win, out ushort c, out byte p)) return (c, 4, p);
        if (state.ExtBg && TryBg(1, 2, x, en, win, out c)) return (c, 1, 0);
        if (TryObj(2, x, en, win, out c, out p)) return (c, 4, p);
        if (TryBg(0, 1, x, en, win, out c)) return (c, 0, 0);
        if (TryObj(1, x, en, win, out c, out p)) return (c, 4, p);
        if (state.ExtBg && TryBg(1, 1, x, en, win, out c)) return (c, 1, 0);
        return (backdrop, 5, 0);
    }

    private bool TryBg(int bg, byte prio, int x, byte en, byte win, out ushort color)
    {
        int idx = bg * ScreenWidth + x;

        if ((en & (1 << bg)) == 0 || layerPrios[idx] != prio)
        {
            color = 0;
            return false;
        }

        if ((win & (1 << bg)) != 0 && SnesPpuWindow.IsMasked(state, bg, x))
        {
            color = 0;
            return false;
        }

        color = layerColors[idx];
        return true;
    }

    private bool TryObj(byte prio, int x, byte en, byte win, out ushort color, out byte pal)
    {
        int idx = 4 * ScreenWidth + x;

        if ((en & 0b0001_0000) == 0 || layerPrios[idx] != prio)
        {
            color = 0;
            pal = 0;
            return false;
        }

        if ((win & 0b0001_0000) != 0 && SnesPpuWindow.IsMasked(state, 4, x))
        {
            color = 0;
            pal = 0;
            return false;
        }

        color = layerColors[idx];
        pal = objPals[x];
        return true;
    }

    private static ushort BlendColor(ushort main, ushort sub, bool subtract, bool half)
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

    private static void WriteRgba(Span<byte> dst, ushort bgr555, int brightness)
    {
        int r = ((bgr555 & 0x1F) * brightness) / 15;
        int g = (((bgr555 >> 5) & 0x1F) * brightness) / 15;
        int b = (((bgr555 >> 10) & 0x1F) * brightness) / 15;
        dst[0] = (byte)((r << 3) | (r >> 2));
        dst[1] = (byte)((g << 3) | (g >> 2));
        dst[2] = (byte)((b << 3) | (b >> 2));
        dst[3] = 255;
    }

    private static void ClearBlackRow(Span<byte> rowOut)
    {
        for (int i = 0; i < rowOut.Length; i += 4)
        {
            rowOut[i] = 0;
            rowOut[i + 1] = 0;
            rowOut[i + 2] = 0;
            rowOut[i + 3] = 255;
        }
    }
}
