namespace SuperRombadil.Cpu.Emulator;

public class CpuEmulatorBus
{
    private readonly byte[] memory = new byte[0x1000000];

    public virtual byte Peek(uint addr) => memory[addr];
    public virtual byte Read(uint addr) => memory[addr];
    public virtual void Write(uint addr, byte value) => memory[addr] = value;

    public byte this[uint index]
    {
        get => Read(index);
        set => Write(index, value);
    }
}
