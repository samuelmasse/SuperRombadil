namespace SuperRombadil;

public class FlatCpuEmulatorBus : CpuEmulatorBus
{
    private readonly byte[] memory = new byte[0x1000000];

    public byte[] Memory => memory;

    public override byte Peek(CpuTriple addr) => memory[addr];

    protected override byte ReadCore(CpuTriple addr)
    {
        AdvanceCycles(1);
        return memory[addr];
    }

    protected override void WriteCore(CpuTriple addr, byte value)
    {
        AdvanceCycles(1);
        memory[addr] = value;
    }
}
