namespace SuperRombadil;

public static class CpuImmediateMap
{
    private static readonly (bool, bool)[] fromInstruction = new (bool, bool)[0x100];

    static CpuImmediateMap()
    {
        Register(CpuInstruction.ADC, acc: true, idx: false);
        Register(CpuInstruction.SBC, acc: true, idx: false);
        Register(CpuInstruction.CMP, acc: true, idx: false);
        Register(CpuInstruction.CPX, acc: false, idx: true);
        Register(CpuInstruction.CPY, acc: false, idx: true);
        Register(CpuInstruction.AND, acc: true, idx: false);
        Register(CpuInstruction.EOR, acc: true, idx: false);
        Register(CpuInstruction.ORA, acc: true, idx: false);
        Register(CpuInstruction.BIT, acc: true, idx: false);
        Register(CpuInstruction.TRB, acc: true, idx: false);
        Register(CpuInstruction.TSB, acc: true, idx: false);
        Register(CpuInstruction.INC, acc: true, idx: false);
        Register(CpuInstruction.DEC, acc: true, idx: false);
        Register(CpuInstruction.ASL, acc: true, idx: false);
        Register(CpuInstruction.LSR, acc: true, idx: false);
        Register(CpuInstruction.ROL, acc: true, idx: false);
        Register(CpuInstruction.ROR, acc: true, idx: false);
        Register(CpuInstruction.LDA, acc: true, idx: false);
        Register(CpuInstruction.LDX, acc: false, idx: true);
        Register(CpuInstruction.LDY, acc: false, idx: true);
        Register(CpuInstruction.STA, acc: true, idx: false);
        Register(CpuInstruction.STX, acc: false, idx: true);
        Register(CpuInstruction.STY, acc: false, idx: true);
        Register(CpuInstruction.STZ, acc: true, idx: false);
    }

    public static (bool acc, bool idx) Get(CpuInstruction instruction) => fromInstruction[(byte)instruction];

    private static void Register(CpuInstruction instruction, bool acc, bool idx) =>
        fromInstruction[(byte)instruction] = (acc, idx);
}
