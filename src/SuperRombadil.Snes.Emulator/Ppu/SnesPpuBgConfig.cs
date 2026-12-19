namespace SuperRombadil;

public struct SnesPpuBgConfig
{
    public ushort TilemapBase;
    public byte MapSize;
    public ushort CharBase;
    public ushort Hofs;
    public ushort Vofs;
    public bool LargeTile;
    public bool Mosaic;

    public readonly void SaveState(BinaryWriter w)
    {
        w.Write(TilemapBase);
        w.Write(MapSize);
        w.Write(CharBase);
        w.Write(Hofs);
        w.Write(Vofs);
        w.Write(LargeTile);
        w.Write(Mosaic);
    }

    public void LoadState(BinaryReader r)
    {
        TilemapBase = r.ReadUInt16();
        MapSize = r.ReadByte();
        CharBase = r.ReadUInt16();
        Hofs = r.ReadUInt16();
        Vofs = r.ReadUInt16();
        LargeTile = r.ReadBoolean();
        Mosaic = r.ReadBoolean();
    }
}
