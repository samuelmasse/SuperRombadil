namespace SuperRombadil.Cpu.Emulator;

public class CpuEmulatorBus
{
    private readonly byte[] memory = new byte[0x1000000];

    public virtual byte Peek(CpuTriple addr) => memory[addr];
    public virtual byte Read(CpuTriple addr) => memory[addr];
    public virtual void Write(CpuTriple addr, byte value) => memory[addr] = value;

    public byte this[CpuTriple index]
    {
        get => Read(index);
        set => Write(index, value);
    }

    public ushort Word(CpuTriple index) => (ushort)(this[index] | (this[index + 1] << 8));
}
