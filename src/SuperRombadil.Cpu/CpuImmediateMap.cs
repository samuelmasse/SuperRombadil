namespace SuperRombadil.Cpu;

public static class CpuImmediateMap
{
    private static readonly (bool, bool)[] fromInstruction = new (bool, bool)[0x100];

    static CpuImmediateMap()
    {
        Register(CpuInstruction.ADC, acc: true, idx: false);
        Register(CpuInstruction.SBC, acc: true, idx: false);
    }

    public static (bool acc, bool idx) Get(CpuInstruction instruction) => fromInstruction[(byte)instruction];

    private static void Register(CpuInstruction instruction, bool acc, bool idx) =>
        fromInstruction[(byte)instruction] = (acc, idx);
}
