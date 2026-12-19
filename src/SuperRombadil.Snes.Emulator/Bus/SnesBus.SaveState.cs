namespace SuperRombadil;

public partial class SnesBus
{
    public void SaveState(BinaryWriter w)
    {
        w.Write(Cycles);
        w.Write(wram);
        w.Write(busState.OpenBus);
        w.Write(busState.WramAddr);
        w.Write(busState.PendingApuMasterCycles);
        w.Write(busState.PendingDmaMask);
        w.Write(busState.LastCpuCycleSpeed);
    }

    public void LoadState(BinaryReader r)
    {
        SetCycles(r.ReadInt64());
        SnesStateCodec.ReadBytes(r, wram);
        busState.OpenBus = r.ReadByte();
        busState.WramAddr = r.ReadInt32();
        busState.PendingApuMasterCycles = r.ReadInt64();
        busState.PendingDmaMask = r.ReadByte();
        busState.LastCpuCycleSpeed = r.ReadInt32();
    }
}
