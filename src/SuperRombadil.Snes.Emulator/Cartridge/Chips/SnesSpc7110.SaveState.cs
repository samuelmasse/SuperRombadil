namespace SuperRombadil;

public partial class SnesSpc7110
{
    public void SaveState(BinaryWriter w)
    {
        w.Write(regs);
        w.Write(dcuTile);
        w.Write(dcu.Mode);
        w.Write(dcu.Address);
        w.Write(dcu.TileOffset);
        decompressor.SaveState(w);
        rtc?.SaveState(w);
    }

    public void LoadState(BinaryReader r)
    {
        SnesStateCodec.ReadBytes(r, regs);
        SnesStateCodec.ReadBytes(r, dcuTile);
        dcu.Mode = r.ReadByte();
        dcu.Address = r.ReadUInt32();
        dcu.TileOffset = r.ReadInt32();
        decompressor.LoadState(r);
        rtc?.LoadState(r);
    }
}
