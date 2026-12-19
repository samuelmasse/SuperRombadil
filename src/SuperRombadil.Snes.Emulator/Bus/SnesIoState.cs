namespace SuperRombadil;

public struct SnesIoRegisters
{
    public bool NmiEnabled;
    public bool NmiFlag;
    public bool NmiPrevLine;
    public bool IrqFlag;
    public bool IrqPrevTest;
    public byte IrqMode;
    public bool AutoJoypad;
    public bool FastRom;
    public byte WrIo;
    public ushort HTime;
    public ushort VTime;
    public byte HdmaEnable;
    public ushort Joy1;
    public ushort Joy2;

    public readonly void SaveState(BinaryWriter w)
    {
        w.Write(NmiEnabled);
        w.Write(NmiFlag);
        w.Write(NmiPrevLine);
        w.Write(IrqFlag);
        w.Write(IrqPrevTest);
        w.Write(IrqMode);
        w.Write(AutoJoypad);
        w.Write(FastRom);
        w.Write(WrIo);
        w.Write(HTime);
        w.Write(VTime);
        w.Write(HdmaEnable);
        w.Write(Joy1);
        w.Write(Joy2);
    }

    public void LoadState(BinaryReader r)
    {
        NmiEnabled = r.ReadBoolean();
        NmiFlag = r.ReadBoolean();
        NmiPrevLine = r.ReadBoolean();
        IrqFlag = r.ReadBoolean();
        IrqPrevTest = r.ReadBoolean();
        IrqMode = r.ReadByte();
        AutoJoypad = r.ReadBoolean();
        FastRom = r.ReadBoolean();
        WrIo = r.ReadByte();
        HTime = r.ReadUInt16();
        VTime = r.ReadUInt16();
        HdmaEnable = r.ReadByte();
        Joy1 = r.ReadUInt16();
        Joy2 = r.ReadUInt16();
    }
}

public struct SnesIoTimingState
{
    public int Scanline;
    public int HClock;
    public bool OddFrame;
    public bool InVBlank;
    public bool DramRefreshed;
    public bool InDramRefresh;
    public bool HdmaInitRan;
    public bool HdmaRan;
    public bool InHdma;
    public bool LineRendered;
    public int AutoJoypadRemaining;
    public int NmiDelay;
    public int IrqFlagDelay;
    public int IrqLineDelay;

    public readonly void SaveState(BinaryWriter w)
    {
        w.Write(Scanline);
        w.Write(HClock);
        w.Write(OddFrame);
        w.Write(InVBlank);
        w.Write(DramRefreshed);
        w.Write(InDramRefresh);
        w.Write(HdmaInitRan);
        w.Write(HdmaRan);
        w.Write(InHdma);
        w.Write(LineRendered);
        w.Write(AutoJoypadRemaining);
        w.Write(NmiDelay);
        w.Write(IrqFlagDelay);
        w.Write(IrqLineDelay);
    }

    public void LoadState(BinaryReader r)
    {
        Scanline = r.ReadInt32();
        HClock = r.ReadInt32();
        OddFrame = r.ReadBoolean();
        InVBlank = r.ReadBoolean();
        DramRefreshed = r.ReadBoolean();
        InDramRefresh = r.ReadBoolean();
        HdmaInitRan = r.ReadBoolean();
        HdmaRan = r.ReadBoolean();
        InHdma = r.ReadBoolean();
        LineRendered = r.ReadBoolean();
        AutoJoypadRemaining = r.ReadInt32();
        NmiDelay = r.ReadInt32();
        IrqFlagDelay = r.ReadInt32();
        IrqLineDelay = r.ReadInt32();
    }
}
