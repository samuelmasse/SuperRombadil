namespace SuperRombadil;

public partial class SnesSuperFxState
{
    public void SaveState(BinaryWriter w)
    {
        SnesStateCodec.WriteArray(w, R);
        w.Write(CacheRam);
        w.Write(PixelData);
        w.Write(Bus.Sfr);
        w.Write(Bus.Cbr);
        w.Write(Bus.Pbr);
        w.Write(Bus.Rombr);
        w.Write(Bus.Rambr);
        w.Write(Bus.Cfgr);
        w.Write(Bus.Clsr);
        w.Write(Bus.Vcr);
        w.Write(Draw.Scbr);
        w.Write(Draw.Scmr);
        w.Write(Draw.Colr);
        w.Write(Draw.Por);
        w.Write(Draw.Sreg);
        w.Write(Draw.Dreg);
        w.Write(Draw.RegLatch);
        w.Write(Draw.Bramr);
        w.Write(Cache.ValidMask);
        w.Write(Cache.RamAddr);
        w.Write(Cache.Pipe);
        w.Write(Cache.RomBuffer);
        w.Write(Cache.PixelX);
        w.Write(Cache.PixelY);
        w.Write(Cache.PixelValid);
        w.Write(Cache.R15Modified);
        w.Write(CycleBudget);
    }

    public void LoadState(BinaryReader r)
    {
        SnesStateCodec.ReadArray(r, R);
        SnesStateCodec.ReadBytes(r, CacheRam);
        SnesStateCodec.ReadBytes(r, PixelData);
        Bus.Sfr = r.ReadUInt16();
        Bus.Cbr = r.ReadUInt16();
        Bus.Pbr = r.ReadByte();
        Bus.Rombr = r.ReadByte();
        Bus.Rambr = r.ReadByte();
        Bus.Cfgr = r.ReadByte();
        Bus.Clsr = r.ReadByte();
        Bus.Vcr = r.ReadByte();
        Draw.Scbr = r.ReadByte();
        Draw.Scmr = r.ReadByte();
        Draw.Colr = r.ReadByte();
        Draw.Por = r.ReadByte();
        Draw.Sreg = r.ReadByte();
        Draw.Dreg = r.ReadByte();
        Draw.RegLatch = r.ReadByte();
        Draw.Bramr = r.ReadByte();
        Cache.ValidMask = r.ReadUInt32();
        Cache.RamAddr = r.ReadUInt16();
        Cache.Pipe = r.ReadByte();
        Cache.RomBuffer = r.ReadByte();
        Cache.PixelX = r.ReadByte();
        Cache.PixelY = r.ReadByte();
        Cache.PixelValid = r.ReadByte();
        Cache.R15Modified = r.ReadBoolean();
        CycleBudget = r.ReadInt32();
    }
}
