namespace SuperRombadil;

public partial class SnesPpuState
{
    public void SaveState(BinaryWriter w)
    {
        for (int i = 0; i < bgs.Length; i++)
            bgs[i].SaveState(w);

        SaveDisplay(w);
        SaveMode7(w);
        SaveWindowAndColor(w);
        SaveStatus(w);
    }

    public void LoadState(BinaryReader r)
    {
        for (int i = 0; i < bgs.Length; i++)
            bgs[i].LoadState(r);

        LoadDisplay(r);
        LoadMode7(r);
        LoadWindowAndColor(r);
        LoadStatus(r);
    }

    private void SaveDisplay(BinaryWriter w)
    {
        w.Write(display.ForceBlank);
        w.Write(display.Brightness);
        w.Write(display.BgMode);
        w.Write(display.Bg3Priority);
        w.Write(display.Obsel);
        w.Write(display.MosaicSize);
        w.Write(display.BgLatch);
        w.Write(display.BgHofsLatch);
        w.Write(display.Tm);
        w.Write(display.Ts);
        w.Write(display.Tmw);
        w.Write(display.Tsw);
        w.Write(display.Interlace);
        w.Write(display.Overscan);
        w.Write(display.PseudoHires);
        w.Write(display.ExtBg);
    }

    private void LoadDisplay(BinaryReader r)
    {
        display.ForceBlank = r.ReadBoolean();
        display.Brightness = r.ReadInt32();
        display.BgMode = r.ReadInt32();
        display.Bg3Priority = r.ReadBoolean();
        display.Obsel = r.ReadByte();
        display.MosaicSize = r.ReadInt32();
        display.BgLatch = r.ReadByte();
        display.BgHofsLatch = r.ReadByte();
        display.Tm = r.ReadByte();
        display.Ts = r.ReadByte();
        display.Tmw = r.ReadByte();
        display.Tsw = r.ReadByte();
        display.Interlace = r.ReadBoolean();
        display.Overscan = r.ReadBoolean();
        display.PseudoHires = r.ReadBoolean();
        display.ExtBg = r.ReadBoolean();
    }

    private void SaveMode7(BinaryWriter w)
    {
        w.Write(mode7.Sel);
        w.Write(mode7.Latch);
        w.Write(mode7.A);
        w.Write(mode7.B);
        w.Write(mode7.C);
        w.Write(mode7.D);
        w.Write(mode7.X);
        w.Write(mode7.Y);
        w.Write(mode7.Hofs);
        w.Write(mode7.Vofs);
        w.Write(mode7.Multiply);
    }

    private void LoadMode7(BinaryReader r)
    {
        mode7.Sel = r.ReadByte();
        mode7.Latch = r.ReadByte();
        mode7.A = r.ReadInt16();
        mode7.B = r.ReadInt16();
        mode7.C = r.ReadInt16();
        mode7.D = r.ReadInt16();
        mode7.X = r.ReadInt16();
        mode7.Y = r.ReadInt16();
        mode7.Hofs = r.ReadInt16();
        mode7.Vofs = r.ReadInt16();
        mode7.Multiply = r.ReadInt32();
    }

    private void SaveWindowAndColor(BinaryWriter w)
    {
        w.Write(window.W12Sel);
        w.Write(window.W34Sel);
        w.Write(window.WObjSel);
        w.Write(window.Wh0);
        w.Write(window.Wh1);
        w.Write(window.Wh2);
        w.Write(window.Wh3);
        w.Write(window.WBgLog);
        w.Write(window.WObjLog);
        w.Write(colorMath.Cgwsel);
        w.Write(colorMath.Cgadsub);
        w.Write(colorMath.FixedR);
        w.Write(colorMath.FixedG);
        w.Write(colorMath.FixedB);
    }

    private void LoadWindowAndColor(BinaryReader r)
    {
        window.W12Sel = r.ReadByte();
        window.W34Sel = r.ReadByte();
        window.WObjSel = r.ReadByte();
        window.Wh0 = r.ReadByte();
        window.Wh1 = r.ReadByte();
        window.Wh2 = r.ReadByte();
        window.Wh3 = r.ReadByte();
        window.WBgLog = r.ReadByte();
        window.WObjLog = r.ReadByte();
        colorMath.Cgwsel = r.ReadByte();
        colorMath.Cgadsub = r.ReadByte();
        colorMath.FixedR = r.ReadByte();
        colorMath.FixedG = r.ReadByte();
        colorMath.FixedB = r.ReadByte();
    }

    private void SaveStatus(BinaryWriter w)
    {
        w.Write(status.OddFrame);
        w.Write(status.RangeOver);
        w.Write(status.TimeOver);
        w.Write(status.CountersLatched);
        w.Write(status.LatchedH);
        w.Write(status.LatchedV);
        w.Write(status.HToggle);
        w.Write(status.VToggle);
        w.Write(status.Ppu1OpenBus);
        w.Write(status.Ppu2OpenBus);
    }

    private void LoadStatus(BinaryReader r)
    {
        status.OddFrame = r.ReadBoolean();
        status.RangeOver = r.ReadBoolean();
        status.TimeOver = r.ReadBoolean();
        status.CountersLatched = r.ReadBoolean();
        status.LatchedH = r.ReadUInt16();
        status.LatchedV = r.ReadUInt16();
        status.HToggle = r.ReadBoolean();
        status.VToggle = r.ReadBoolean();
        status.Ppu1OpenBus = r.ReadByte();
        status.Ppu2OpenBus = r.ReadByte();
    }
}
