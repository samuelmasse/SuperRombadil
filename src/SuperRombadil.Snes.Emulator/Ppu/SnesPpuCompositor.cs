namespace SuperRombadil;

internal class SnesPpuCompositor(SnesPpuState state, ushort[] layerColors, byte[] layerPrios, byte[] objPals)
{
    private const int W = SnesPpu.ScreenWidth;
    private readonly byte[] winBuf = new byte[W];

    public void CompositeRow(Span<byte> rowOut, int xStart, int xEnd, ushort backdrop, ref ushort lastMainColor)
    {
        int brightness = state.Brightness;
        bool addSubScreen = (state.Cgwsel & 0b0000_0010) != 0;
        int clipMode = (state.Cgwsel >> 6) & 0b11;
        int preventMode = (state.Cgwsel >> 4) & 0b11;
        bool subtract = (state.Cgadsub & 0b1000_0000) != 0;
        bool halfMath = (state.Cgadsub & 0b0100_0000) != 0;
        bool hiresMode = state.BgMode is 5 or 6;
        bool hiresOutput = state.PseudoHires || hiresMode;

        byte activeWin = SnesPpuWindow.GetActiveLayerMask(state);
        byte tm = state.Tm;
        byte ts = state.Ts;
        byte effTmw = (byte)(state.Tmw & tm & activeWin);
        byte effTsw = (byte)(state.Tsw & ts & activeWin);
        bool needColorWin = (clipMode is 1 or 2 || preventMode is 1 or 2) && (activeWin & 0x20) != 0;
        bool constClipMain = clipMode is 1 or 3;
        bool constAllowMath = preventMode is 0 or 2;
        bool noColorMath = !hiresOutput && !needColorWin && !constClipMain && (!constAllowMath || (state.Cgadsub & 0x3F) == 0);
        bool needSubScreen = hiresOutput || (addSubScreen && ts != 0 && (needColorWin || (constAllowMath && (state.Cgadsub & 0x3F) != 0)));

        SnesPpuColor.GetBrightnessLuts(brightness, out var rLut, out var gLut, out var bLut);

        if (noColorMath && effTmw == 0 && state.BgMode == 1)
        {
            CompositeMode1NoMath(MemoryMarshal.Cast<byte, uint>(rowOut), xStart, xEnd, tm, backdrop, rLut, gLut, bLut);
            return;
        }

        byte neededWin = (byte)(effTmw | (needSubScreen ? effTsw : 0) | (needColorWin ? 0x20 : 0));

        if (neededWin != 0)
            SnesPpuWindow.FillRowMask(state, neededWin, xStart, xEnd, winBuf);

        if (!hiresOutput)
        {
            CompositeNormal(
                MemoryMarshal.Cast<byte, uint>(rowOut), xStart, xEnd, tm, ts, effTmw, effTsw,
                neededWin, needColorWin, noColorMath, needSubScreen, backdrop,
                addSubScreen, clipMode, preventMode, subtract, halfMath, rLut, gLut, bLut);
            return;
        }

        for (int x = xStart; x < xEnd; x++)
        {
            byte w = neededWin != 0 ? winBuf[x] : (byte)0;
            bool inColorWin = needColorWin && (w & 0x20) != 0;
            var (mainColor, mainLayer, mainObjPal) = ResolvePixel(x, (byte)(tm & ~(effTmw & w)), backdrop, useSubHires: false);
            var (subColor, subLayer, _) = ResolvePixel(x, (byte)(ts & ~(effTsw & w)), backdrop, useSubHires: hiresMode);
            ushort mainFinal = SnesPpuColor.ApplyColorMath(
                state, inColorWin, mainColor, mainLayer, mainObjPal, subColor, subLayer,
                addSubScreen, clipMode, preventMode, subtract, halfMath);
            ushort subFinal = SnesPpuColor.ApplyColorMath(
                state, inColorWin, subColor, mainLayer, mainObjPal, lastMainColor, mainLayer,
                addSubScreen, clipMode, preventMode, subtract, halfMath);
            lastMainColor = mainColor;
            SnesPpuColor.WriteRgbaHires(rowOut.Slice(x * 4, 4), subFinal, mainFinal, brightness);
        }
    }

    private void CompositeNormal(
        Span<uint> rowU32,
        int xStart,
        int xEnd,
        byte tm,
        byte ts,
        byte effTmw,
        byte effTsw,
        byte neededWin,
        bool needColorWin,
        bool noColorMath,
        bool needSubScreen,
        ushort backdrop,
        bool addSubScreen,
        int clipMode,
        int preventMode,
        bool subtract,
        bool halfMath,
        ReadOnlySpan<uint> rLut,
        ReadOnlySpan<uint> gLut,
        ReadOnlySpan<uint> bLut)
    {
        int mode = state.BgMode;
        bool bg3Prio = state.Bg3Priority;
        bool extBg = state.ExtBg;

        for (int x = xStart; x < xEnd; x++)
        {
            byte w = neededWin != 0 ? winBuf[x] : (byte)0;
            byte mainEn = (byte)(tm & ~(effTmw & w));
            var (mainColor, mainLayer, mainObjPal) = mode == 1
                ? ResolveMode1Inline(x, mainEn, backdrop, bg3Prio)
                : mode == 7
                    ? ResolveMode7Inline(x, mainEn, backdrop, extBg)
                    : ResolvePixel(x, mainEn, backdrop, useSubHires: false);

            ushort mainFinal;

            if (noColorMath)
                mainFinal = mainColor;
            else
            {
                ushort subColor = backdrop;
                int subLayer = 5;

                if (needSubScreen)
                {
                    byte subEn = (byte)(ts & ~(effTsw & w));
                    (subColor, subLayer, _) = mode == 1
                        ? ResolveMode1Inline(x, subEn, backdrop, bg3Prio)
                        : mode == 7
                            ? ResolveMode7Inline(x, subEn, backdrop, extBg)
                            : ResolvePixel(x, subEn, backdrop, useSubHires: false);
                }

                bool inColorWin = needColorWin && (w & 0x20) != 0;
                mainFinal = SnesPpuColor.ApplyColorMath(
                    state, inColorWin, mainColor, mainLayer, mainObjPal, subColor, subLayer,
                    addSubScreen, clipMode, preventMode, subtract, halfMath);
            }

            rowU32[x] = rLut[mainFinal & 0x1F] | gLut[(mainFinal >> 5) & 0x1F] | bLut[(mainFinal >> 10) & 0x1F];
        }
    }

    private void CompositeMode1NoMath(
        Span<uint> rowU32,
        int xStart,
        int xEnd,
        byte tm,
        ushort backdrop,
        ReadOnlySpan<uint> rLut,
        ReadOnlySpan<uint> gLut,
        ReadOnlySpan<uint> bLut)
    {
        bool bg0En = (tm & 0x01) != 0;
        bool bg1En = (tm & 0x02) != 0;
        bool bg2En = (tm & 0x04) != 0;
        bool objEn = (tm & 0x10) != 0;
        bool bg3Prio = state.Bg3Priority;
        byte[] prios = layerPrios;
        ushort[] colors = layerColors;

        for (int x = xStart; x < xEnd; x++)
        {
            byte p0 = bg0En ? prios[x] : (byte)0;
            byte p1 = bg1En ? prios[W + x] : (byte)0;
            byte p2 = bg2En ? prios[2 * W + x] : (byte)0;
            byte po = objEn ? prios[4 * W + x] : (byte)0;
            ushort c;

            if (bg3Prio && p2 == 2) c = colors[2 * W + x];
            else if (po == 4) c = colors[4 * W + x];
            else if (p0 == 2) c = colors[x];
            else if (p1 == 2) c = colors[W + x];
            else if (po == 3) c = colors[4 * W + x];
            else if (p0 == 1) c = colors[x];
            else if (p1 == 1) c = colors[W + x];
            else if (po == 2) c = colors[4 * W + x];
            else if (!bg3Prio && p2 == 2) c = colors[2 * W + x];
            else if (po == 1) c = colors[4 * W + x];
            else if (p2 == 1) c = colors[2 * W + x];
            else c = backdrop;

            rowU32[x] = rLut[c & 0x1F] | gLut[(c >> 5) & 0x1F] | bLut[(c >> 10) & 0x1F];
        }
    }

    private (ushort Color, int Layer, byte ObjPal) ResolveMode1Inline(int x, byte en, ushort backdrop, bool bg3Prio)
    {
        byte p0 = (en & 0x01) != 0 ? layerPrios[x] : (byte)0;
        byte p1 = (en & 0x02) != 0 ? layerPrios[W + x] : (byte)0;
        byte p2 = (en & 0x04) != 0 ? layerPrios[2 * W + x] : (byte)0;
        byte po = (en & 0x10) != 0 ? layerPrios[4 * W + x] : (byte)0;

        if (bg3Prio && p2 == 2) return (layerColors[2 * W + x], 2, 0);
        if (po == 4) return (layerColors[4 * W + x], 4, objPals[x]);
        if (p0 == 2) return (layerColors[x], 0, 0);
        if (p1 == 2) return (layerColors[W + x], 1, 0);
        if (po == 3) return (layerColors[4 * W + x], 4, objPals[x]);
        if (p0 == 1) return (layerColors[x], 0, 0);
        if (p1 == 1) return (layerColors[W + x], 1, 0);
        if (po == 2) return (layerColors[4 * W + x], 4, objPals[x]);
        if (!bg3Prio && p2 == 2) return (layerColors[2 * W + x], 2, 0);
        if (po == 1) return (layerColors[4 * W + x], 4, objPals[x]);
        if (p2 == 1) return (layerColors[2 * W + x], 2, 0);
        return (backdrop, 5, 0);
    }

    private (ushort Color, int Layer, byte ObjPal) ResolveMode7Inline(int x, byte en, ushort backdrop, bool extBg)
    {
        byte po = (en & 0x10) != 0 ? layerPrios[4 * W + x] : (byte)0;
        byte p0 = (en & 0x01) != 0 ? layerPrios[x] : (byte)0;
        byte p1 = extBg && (en & 0x02) != 0 ? layerPrios[W + x] : (byte)0;

        if (po == 4) return (layerColors[4 * W + x], 4, objPals[x]);
        if (po == 3) return (layerColors[4 * W + x], 4, objPals[x]);
        if (p1 == 2) return (layerColors[W + x], 1, 0);
        if (po == 2) return (layerColors[4 * W + x], 4, objPals[x]);
        if (p0 == 1) return (layerColors[x], 0, 0);
        if (po == 1) return (layerColors[4 * W + x], 4, objPals[x]);
        if (p1 == 1) return (layerColors[W + x], 1, 0);
        return (backdrop, 5, 0);
    }

    private (ushort Color, int Layer, byte ObjPal) ResolvePixel(int x, byte en, ushort backdrop, bool useSubHires)
    {
        int mode = state.BgMode;

        if (mode == 1 && state.Bg3Priority && TryBg(2, 2, x, en, false, out ushort c3))
            return (c3, 2, 0);

        if (TryObj(4, x, en, out ushort o3, out byte p3))
            return (o3, 4, p3);

        if (mode is 0 or 1)
            return ResolveMode01(x, en, backdrop, mode);

        if (mode == 7)
            return ResolveMode7Inline(x, en, backdrop, state.ExtBg);

        return ResolveMode2To6(x, en, backdrop, useSubHires);
    }

    private (ushort Color, int Layer, byte ObjPal) ResolveMode01(int x, byte en, ushort backdrop, int mode)
    {
        if (TryBg(0, 2, x, en, false, out ushort c)) return (c, 0, 0);
        if (TryBg(1, 2, x, en, false, out c)) return (c, 1, 0);
        if (TryObj(3, x, en, out c, out byte p)) return (c, 4, p);
        if (TryBg(0, 1, x, en, false, out c)) return (c, 0, 0);
        if (TryBg(1, 1, x, en, false, out c)) return (c, 1, 0);
        if (TryObj(2, x, en, out c, out p)) return (c, 4, p);
        if (!(mode == 1 && state.Bg3Priority) && TryBg(2, 2, x, en, false, out c)) return (c, 2, 0);
        if (mode == 0 && TryBg(3, 2, x, en, false, out c)) return (c, 3, 0);
        if (TryObj(1, x, en, out c, out p)) return (c, 4, p);
        if (TryBg(2, 1, x, en, false, out c)) return (c, 2, 0);
        if (mode == 0 && TryBg(3, 1, x, en, false, out c)) return (c, 3, 0);
        return (backdrop, 5, 0);
    }

    private (ushort Color, int Layer, byte ObjPal) ResolveMode2To6(int x, byte en, ushort backdrop, bool subHires)
    {
        if (TryBg(0, 2, x, en, subHires, out ushort c)) return (c, 0, 0);
        if (TryObj(3, x, en, out c, out byte p)) return (c, 4, p);
        if (TryBg(1, 2, x, en, subHires, out c)) return (c, 1, 0);
        if (TryObj(2, x, en, out c, out p)) return (c, 4, p);
        if (TryBg(0, 1, x, en, subHires, out c)) return (c, 0, 0);
        if (TryObj(1, x, en, out c, out p)) return (c, 4, p);
        if (TryBg(1, 1, x, en, subHires, out c)) return (c, 1, 0);
        return (backdrop, 5, 0);
    }

    private bool TryBg(int bg, byte prio, int x, byte en, bool subHires, out ushort color)
    {
        int slot = subHires && bg < 2 ? 5 + bg : bg;
        int idx = slot * W + x;

        if ((en & (1 << bg)) == 0 || layerPrios[idx] != prio)
        {
            color = 0;
            return false;
        }

        color = layerColors[idx];
        return true;
    }

    private bool TryObj(byte prio, int x, byte en, out ushort color, out byte pal)
    {
        int idx = 4 * W + x;

        if ((en & 0b0001_0000) == 0 || layerPrios[idx] != prio)
        {
            color = 0;
            pal = 0;
            return false;
        }

        color = layerColors[idx];
        pal = objPals[x];
        return true;
    }
}
