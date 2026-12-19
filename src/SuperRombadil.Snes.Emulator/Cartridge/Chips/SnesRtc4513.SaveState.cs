namespace SuperRombadil;

public partial class SnesRtc4513
{
    public void SaveState(BinaryWriter w)
    {
        w.Write(time.Second);
        w.Write(time.Minute);
        w.Write(time.Hour);
        w.Write(time.Day);
        w.Write(time.Month);
        w.Write(time.Year);
        w.Write(time.Weekday);
        w.Write(time.UserRam);
        w.Write(io.ChipSelect);
        w.Write(io.State);
        w.Write(io.Offset);
        w.Write(io.Mdr);
        w.Write(io.Ready);
        w.Write(io.WaitCycles);
        w.Write(ctrlFlags);
        w.Write(regE);
        w.Write(cycleAccum);
    }

    public void LoadState(BinaryReader r)
    {
        time.Second = r.ReadByte();
        time.Minute = r.ReadByte();
        time.Hour = r.ReadByte();
        time.Day = r.ReadByte();
        time.Month = r.ReadByte();
        time.Year = r.ReadByte();
        time.Weekday = r.ReadByte();
        time.UserRam = r.ReadByte();
        io.ChipSelect = r.ReadByte();
        io.State = r.ReadByte();
        io.Offset = r.ReadByte();
        io.Mdr = r.ReadByte();
        io.Ready = r.ReadBoolean();
        io.WaitCycles = r.ReadInt32();
        ctrlFlags = r.ReadUInt16();
        regE = r.ReadByte();
        cycleAccum = r.ReadInt32();
    }
}
