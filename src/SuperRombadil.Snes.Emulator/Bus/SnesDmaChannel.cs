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

    public readonly void SaveState(BinaryWriter w)
    {
        w.Write(Control);
        w.Write(DestReg);
        w.Write(SrcAddr);
        w.Write(SrcBank);
        w.Write(SizeOrIndirectAddr);
        w.Write(IndirectBank);
        w.Write(HdmaTableAddr);
        w.Write(LineCounter);
        w.Write(Unused);
        w.Write(HdmaCompleted);
        w.Write(HdmaDoTransfer);
    }

    public void LoadState(BinaryReader r)
    {
        Control = r.ReadByte();
        DestReg = r.ReadByte();
        SrcAddr = r.ReadUInt16();
        SrcBank = r.ReadByte();
        SizeOrIndirectAddr = r.ReadUInt16();
        IndirectBank = r.ReadByte();
        HdmaTableAddr = r.ReadUInt16();
        LineCounter = r.ReadByte();
        Unused = r.ReadByte();
        HdmaCompleted = r.ReadBoolean();
        HdmaDoTransfer = r.ReadBoolean();
    }
}
