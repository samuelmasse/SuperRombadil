namespace SuperRombadil;

public class SnesPpu(Memory<byte> framebuffer)
{
    public const int ScreenWidth = 256;
    public const int ScreenHeight = 224;

    private readonly SnesPpuMemory memory = new();
    private readonly SnesPpuState state = new();
    private readonly ushort[] layerColors = new ushort[7 * ScreenWidth];
    private readonly byte[] layerPrios = new byte[7 * ScreenWidth];
    private readonly byte[] objPals = new byte[ScreenWidth];
    private int renderedX;
    private ushort lastMainColor;

    public bool Interlace => state.Interlace;
    public bool Overscan => state.Overscan;
    public SnesPpuMemory Memory => memory;
    public SnesPpuState State => state;

    public void Reset()
    {
        memory.Reset();
        state.Reset();
        layerPrios.AsSpan().Clear();
        renderedX = 0;
        lastMainColor = 0;
        framebuffer.Span.Clear();
    }

    public void SaveState(BinaryWriter w)
    {
        memory.SaveState(w);
        state.SaveState(w);
        SnesStateCodec.WriteArray(w, layerColors);
        w.Write(layerPrios);
        w.Write(objPals);
        w.Write(renderedX);
        w.Write(lastMainColor);
        w.Write(framebuffer.Span);
    }

    public void LoadState(BinaryReader r)
    {
        memory.LoadState(r);
        state.LoadState(r);
        SnesStateCodec.ReadArray(r, layerColors);
        SnesStateCodec.ReadBytes(r, layerPrios);
        SnesStateCodec.ReadBytes(r, objPals);
        renderedX = r.ReadInt32();
        lastMainColor = r.ReadUInt16();
        SnesStateCodec.ReadBytes(r, framebuffer.Span);
    }

    public void BeginFrame(bool oddFrame) => state.BeginFrame(oddFrame);

    public void BeginScanline()
    {
        renderedX = 0;
        lastMainColor = memory.Cgram[0];
    }

    public void EnterVBlank()
    {
        if (!state.ForceBlank)
            memory.ReloadOamAddress();
    }

    public void LatchCounters(int dot, int scanline) => state.LatchCounters(dot, scanline);

    public void WriteRegister(byte reg, byte value) => state.WriteRegister(reg, value, memory);

    public byte ReadRegister(byte reg, byte openBus, int dot, int scanline) =>
        state.ReadRegister(reg, openBus, dot, scanline, memory);

    public void CatchUpScanline(int scanline, int dot)
    {
        int vBlankStart = state.Overscan ? 240 : 225;

        if (scanline < 1 || scanline >= vBlankStart)
            return;

        int targetX = Math.Clamp(dot - 22, 0, ScreenWidth);

        if (targetX <= renderedX)
            return;

        RenderScanlineRange(scanline, renderedX, targetX);
        renderedX = targetX;
    }

    public void FinishScanline(int scanline)
    {
        if (scanline >= 1 && renderedX < ScreenWidth)
        {
            RenderScanlineRange(scanline, renderedX, ScreenWidth);
            renderedX = ScreenWidth;
        }

        if ((uint)scanline >= ScreenHeight)
            return;

        layerPrios.AsSpan(4 * ScreenWidth, ScreenWidth).Clear();

        if (!state.ForceBlank)
        {
            SnesPpuSprites.RenderScanline(
                state, memory, scanline,
                layerColors.AsSpan(4 * ScreenWidth, ScreenWidth),
                layerPrios.AsSpan(4 * ScreenWidth, ScreenWidth),
                objPals);
        }
    }

    private void RenderScanlineRange(int scanline, int xStart, int xEnd)
    {
        int y = scanline - 1;

        if ((uint)y >= ScreenHeight || xStart >= xEnd)
            return;

        Span<byte> rowOut = framebuffer.Span.Slice(y * ScreenWidth * 4, ScreenWidth * 4);

        if (state.ForceBlank)
        {
            SnesPpuColor.ClearBlackRow(rowOut, xStart, xEnd);
            return;
        }

        RenderActiveLayers(y, xStart, xEnd);
        CompositeRow(rowOut, xStart, xEnd);
    }

    private void RenderActiveLayers(int y, int xStart, int xEnd)
    {
        byte enabled = (byte)(state.Tm | state.Ts);

        if (state.BgMode == 7)
        {
            if ((enabled & 0b0000_0011) != 0)
            {
                SnesPpuMode7.Render(
                    state, memory, y, xStart, xEnd,
                    layerColors.AsSpan(0, ScreenWidth), layerPrios.AsSpan(0, ScreenWidth),
                    layerColors.AsSpan(ScreenWidth, ScreenWidth), layerPrios.AsSpan(ScreenWidth, ScreenWidth));
            }
            else
            {
                layerPrios.AsSpan(xStart, xEnd - xStart).Clear();
                layerPrios.AsSpan(ScreenWidth + xStart, xEnd - xStart).Clear();
            }

            return;
        }

        for (int bg = 0; bg < 4; bg++)
        {
            int off = bg * ScreenWidth;

            if ((enabled & (1 << bg)) == 0)
            {
                layerPrios.AsSpan(off + xStart, xEnd - xStart).Clear();

                if (bg < 2)
                    layerPrios.AsSpan((5 + bg) * ScreenWidth + xStart, xEnd - xStart).Clear();

                continue;
            }

            var bgColor = layerColors.AsSpan(off, ScreenWidth);
            var bgPrio = layerPrios.AsSpan(off, ScreenWidth);
            var subColor = bg < 2 ? layerColors.AsSpan((5 + bg) * ScreenWidth, ScreenWidth) : default;
            var subPrio = bg < 2 ? layerPrios.AsSpan((5 + bg) * ScreenWidth, ScreenWidth) : default;
            SnesPpuBackground.RenderLayer(state, memory, bg, y, xStart, xEnd, bgColor, bgPrio, subColor, subPrio);
        }
    }

    private void CompositeRow(Span<byte> rowOut, int xStart, int xEnd)
    {
        int brightness = state.Brightness;
        ushort backdrop = memory.Cgram[0];
        bool addSubScreen = (state.Cgwsel & 0b0000_0010) != 0;
        int clipMode = (state.Cgwsel >> 6) & 0b11;
        int preventMode = (state.Cgwsel >> 4) & 0b11;
        bool subtract = (state.Cgadsub & 0b1000_0000) != 0;
        bool halfMath = (state.Cgadsub & 0b0100_0000) != 0;
        bool hiresMode = state.BgMode is 5 or 6;
        bool hiresOutput = state.PseudoHires || hiresMode;

        for (int x = xStart; x < xEnd; x++)
        {
            var (mainColor, mainLayer, mainObjPal) = ResolvePixel(x, state.Tm, state.Tmw, backdrop, useSubHires: false);
            var (subColor, subLayer, _) = ResolvePixel(x, state.Ts, state.Tsw, backdrop, useSubHires: hiresMode);
            ushort mainFinal = SnesPpuColor.ApplyColorMath(
                state, x, mainColor, mainLayer, mainObjPal, subColor, subLayer, addSubScreen, clipMode, preventMode, subtract, halfMath);

            if (!hiresOutput)
            {
                SnesPpuColor.WriteRgba(rowOut.Slice(x * 4, 4), mainFinal, brightness);
                continue;
            }

            ushort subFinal = SnesPpuColor.ApplyColorMath(
                state, x, subColor, mainLayer, mainObjPal, lastMainColor, mainLayer,
                addSubScreen, clipMode, preventMode, subtract, halfMath);
            lastMainColor = mainColor;
            SnesPpuColor.WriteRgbaHires(rowOut.Slice(x * 4, 4), subFinal, mainFinal, brightness);
        }
    }

    private (ushort Color, int Layer, byte ObjPal) ResolvePixel(
        int x,
        byte enableMask,
        byte windowMask,
        ushort backdrop,
        bool useSubHires)
    {
        int mode = state.BgMode;

        if (mode == 1 && state.Bg3Priority && TryBg(2, 2, x, enableMask, windowMask, false, out ushort c3))
            return (c3, 2, 0);

        if (TryObj(4, x, enableMask, windowMask, out ushort o3, out byte p3))
            return (o3, 4, p3);

        if (mode is 0 or 1)
            return ResolveMode01(x, enableMask, windowMask, backdrop, mode);

        if (mode == 7)
            return ResolveMode7(x, enableMask, windowMask, backdrop);

        return ResolveMode2To6(x, enableMask, windowMask, backdrop, useSubHires);
    }

    private (ushort Color, int Layer, byte ObjPal) ResolveMode01(int x, byte en, byte win, ushort backdrop, int mode)
    {
        if (TryBg(0, 2, x, en, win, false, out ushort c)) return (c, 0, 0);
        if (TryBg(1, 2, x, en, win, false, out c)) return (c, 1, 0);
        if (TryObj(3, x, en, win, out c, out byte p)) return (c, 4, p);
        if (TryBg(0, 1, x, en, win, false, out c)) return (c, 0, 0);
        if (TryBg(1, 1, x, en, win, false, out c)) return (c, 1, 0);
        if (TryObj(2, x, en, win, out c, out p)) return (c, 4, p);
        if (!(mode == 1 && state.Bg3Priority) && TryBg(2, 2, x, en, win, false, out c)) return (c, 2, 0);
        if (mode == 0 && TryBg(3, 2, x, en, win, false, out c)) return (c, 3, 0);
        if (TryObj(1, x, en, win, out c, out p)) return (c, 4, p);
        if (TryBg(2, 1, x, en, win, false, out c)) return (c, 2, 0);
        if (mode == 0 && TryBg(3, 1, x, en, win, false, out c)) return (c, 3, 0);
        return (backdrop, 5, 0);
    }

    private (ushort Color, int Layer, byte ObjPal) ResolveMode2To6(
        int x,
        byte en,
        byte win,
        ushort backdrop,
        bool subHires)
    {
        if (TryBg(0, 2, x, en, win, subHires, out ushort c)) return (c, 0, 0);
        if (TryObj(3, x, en, win, out c, out byte p)) return (c, 4, p);
        if (TryBg(1, 2, x, en, win, subHires, out c)) return (c, 1, 0);
        if (TryObj(2, x, en, win, out c, out p)) return (c, 4, p);
        if (TryBg(0, 1, x, en, win, subHires, out c)) return (c, 0, 0);
        if (TryObj(1, x, en, win, out c, out p)) return (c, 4, p);
        if (TryBg(1, 1, x, en, win, subHires, out c)) return (c, 1, 0);
        return (backdrop, 5, 0);
    }

    private (ushort Color, int Layer, byte ObjPal) ResolveMode7(int x, byte en, byte win, ushort backdrop)
    {
        if (TryObj(3, x, en, win, out ushort c, out byte p)) return (c, 4, p);
        if (state.ExtBg && TryBg(1, 2, x, en, win, false, out c)) return (c, 1, 0);
        if (TryObj(2, x, en, win, out c, out p)) return (c, 4, p);
        if (TryBg(0, 1, x, en, win, false, out c)) return (c, 0, 0);
        if (TryObj(1, x, en, win, out c, out p)) return (c, 4, p);
        if (state.ExtBg && TryBg(1, 1, x, en, win, false, out c)) return (c, 1, 0);
        return (backdrop, 5, 0);
    }

    private bool TryBg(int bg, byte prio, int x, byte en, byte win, bool subHires, out ushort color)
    {
        int slot = subHires && bg < 2 ? 5 + bg : bg;
        int idx = slot * ScreenWidth + x;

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
}
