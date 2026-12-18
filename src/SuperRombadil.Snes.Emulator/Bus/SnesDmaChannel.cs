namespace SuperRombadil;

public struct SnesDmaChannel
{
    public byte Control;
    public byte DestReg;
    public ushort SrcAddr;
    public byte SrcBank;
    public ushort SizeOrIndirectAddr;
    public byte IndirectBank;
    public ushort HdmaTableAddr;
    public byte LineCounter;
    public byte Unused;
    public bool HdmaCompleted;
    public bool HdmaDoTransfer;

    public readonly bool DirectionBToA => (Control & 0b1000_0000) != 0;
    public readonly bool HdmaIndirect => (Control & 0b0100_0000) != 0;
    public readonly bool FixedAddress => (Control & 0b0000_1000) != 0;
    public readonly bool DecrementAddress => (Control & 0b0001_0000) != 0;
    public readonly int TransferMode => Control & 0b0000_0111;

    public void Reset()
    {
        Control = 0xFF;
        DestReg = 0xFF;
        SrcAddr = 0xFFFF;
        SrcBank = 0xFF;
        SizeOrIndirectAddr = 0xFFFF;
        IndirectBank = 0xFF;
        HdmaTableAddr = 0xFFFF;
        LineCounter = 0xFF;
        Unused = 0xFF;
        HdmaCompleted = false;
        HdmaDoTransfer = false;
    }
}
