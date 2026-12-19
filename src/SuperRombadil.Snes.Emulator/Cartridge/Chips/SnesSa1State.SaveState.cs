namespace SuperRombadil;

public partial class SnesSa1State
{
    public void SaveState(BinaryWriter w)
    {
        w.Write(Iram);
        w.Write(Brf);
        w.Write(Mmc);
        SaveBwAndIrq(w);
        SaveDmaAndMath(w);
        SaveVectorsAndTimer(w);
    }

    public void LoadState(BinaryReader r)
    {
        SnesStateCodec.ReadBytes(r, Iram);
        SnesStateCodec.ReadBytes(r, Brf);
        SnesStateCodec.ReadBytes(r, Mmc);
        LoadBwAndIrq(r);
        LoadDmaAndMath(r);
        LoadVectorsAndTimer(r);
    }

    private void SaveBwAndIrq(BinaryWriter w)
    {
        w.Write(Bw.Bmaps);
        w.Write(Bw.Bmap);
        w.Write(Bw.Sbwe);
        w.Write(Bw.Cbwe);
        w.Write(Bw.Bwpa);
        w.Write(Irq.Ccnt);
        w.Write(Irq.Sie);
        w.Write(Irq.Scnt);
        w.Write(Irq.Cie);
        w.Write(Irq.Sfr);
        w.Write(Irq.Cfr);
        w.Write(Irq.Siwp);
        w.Write(Irq.Ciwp);
    }

    private void LoadBwAndIrq(BinaryReader r)
    {
        Bw.Bmaps = r.ReadByte();
        Bw.Bmap = r.ReadByte();
        Bw.Sbwe = r.ReadByte();
        Bw.Cbwe = r.ReadByte();
        Bw.Bwpa = r.ReadByte();
        Irq.Ccnt = r.ReadByte();
        Irq.Sie = r.ReadByte();
        Irq.Scnt = r.ReadByte();
        Irq.Cie = r.ReadByte();
        Irq.Sfr = r.ReadByte();
        Irq.Cfr = r.ReadByte();
        Irq.Siwp = r.ReadByte();
        Irq.Ciwp = r.ReadByte();
    }

    private void SaveDmaAndMath(BinaryWriter w)
    {
        w.Write(Dma.Dcnt);
        w.Write(Dma.Cdma);
        w.Write(Dma.Bbf);
        w.Write(Dma.Sda);
        w.Write(Dma.Dda);
        w.Write(Dma.Dtc);
        w.Write(Dma.Cc2Line);
        w.Write(Dma.Cc1Active);
        w.Write(Math.Mcnt);
        w.Write(Math.Ma);
        w.Write(Math.Mb);
        w.Write(Math.Mr);
        w.Write(Math.Overflow);
        w.Write(Math.Vbd);
        w.Write(Math.Vda);
        w.Write(Math.Vbit);
    }

    private void LoadDmaAndMath(BinaryReader r)
    {
        Dma.Dcnt = r.ReadByte();
        Dma.Cdma = r.ReadByte();
        Dma.Bbf = r.ReadByte();
        Dma.Sda = r.ReadInt32();
        Dma.Dda = r.ReadInt32();
        Dma.Dtc = r.ReadUInt16();
        Dma.Cc2Line = r.ReadByte();
        Dma.Cc1Active = r.ReadBoolean();
        Math.Mcnt = r.ReadByte();
        Math.Ma = r.ReadUInt16();
        Math.Mb = r.ReadUInt16();
        Math.Mr = r.ReadUInt64();
        Math.Overflow = r.ReadByte();
        Math.Vbd = r.ReadByte();
        Math.Vda = r.ReadInt32();
        Math.Vbit = r.ReadByte();
    }

    private void SaveVectorsAndTimer(BinaryWriter w)
    {
        w.Write(Extra.Vectors.Crv);
        w.Write(Extra.Vectors.Cnv);
        w.Write(Extra.Vectors.Civ);
        w.Write(Extra.Vectors.Snv);
        w.Write(Extra.Vectors.Siv);
        w.Write(Extra.Timer.Tmc);
        w.Write(Extra.Timer.Hcnt);
        w.Write(Extra.Timer.Vcnt);
        w.Write(Extra.Timer.Hpos);
        w.Write(Extra.Timer.Vpos);
        w.Write(Extra.Timer.LatchedH);
        w.Write(Extra.Timer.LatchedV);
        w.Write(Extra.Timer.DotAccum);
    }

    private void LoadVectorsAndTimer(BinaryReader r)
    {
        Extra.Vectors.Crv = r.ReadUInt16();
        Extra.Vectors.Cnv = r.ReadUInt16();
        Extra.Vectors.Civ = r.ReadUInt16();
        Extra.Vectors.Snv = r.ReadUInt16();
        Extra.Vectors.Siv = r.ReadUInt16();
        Extra.Timer.Tmc = r.ReadByte();
        Extra.Timer.Hcnt = r.ReadUInt16();
        Extra.Timer.Vcnt = r.ReadUInt16();
        Extra.Timer.Hpos = r.ReadUInt16();
        Extra.Timer.Vpos = r.ReadUInt16();
        Extra.Timer.LatchedH = r.ReadUInt16();
        Extra.Timer.LatchedV = r.ReadUInt16();
        Extra.Timer.DotAccum = r.ReadByte();
    }
}
