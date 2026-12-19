namespace SuperRombadil;

public interface ISnesCoprocessor
{
    bool IrqPending { get; }
    bool NmiPending { get; }

    void Reset();
    void ClearNmi();
    void Step(int masterCycles);
    void ObserveDmaRegister(ushort addr, byte value);
    bool TryRead(byte bank, ushort addr, byte openBus, out byte value);
    bool TryWrite(byte bank, ushort addr, byte value);
    bool TryReadDma(byte bank, ushort addr, byte openBus, out byte value);
    void SaveState(BinaryWriter w);
    void LoadState(BinaryReader r);
}
