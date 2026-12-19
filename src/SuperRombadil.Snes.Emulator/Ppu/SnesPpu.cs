namespace SuperRombadil;

public class SnesPpu
{
    public const int ScreenWidth = 256;
    public const int ScreenHeight = 224;

    private readonly Memory<byte> framebuffer;
    private readonly SnesPpuMemory memory = new();
    private readonly SnesPpuState state = new();
    private readonly ushort[] layerColors = new ushort[7 * ScreenWidth];
    private readonly byte[] layerPrios = new byte[7 * ScreenWidth];
    private readonly byte[] objPals = new byte[ScreenWidth];
    private readonly SnesPpuCompositor compositor;
    private int renderedX;
    private ushort lastMainColor;

    public SnesPpu(Memory<byte> framebuffer)
    {
        this.framebuffer = framebuffer;
        compositor = new SnesPpuCompositor(state, layerColors, layerPrios, objPals);
    }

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
        compositor.CompositeRow(rowOut, xStart, xEnd, memory.Cgram[0], ref lastMainColor);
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
}
