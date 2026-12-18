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
}
