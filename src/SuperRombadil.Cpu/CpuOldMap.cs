namespace SuperRombadil.Cpu;

public static class CpuOldMap
{
    public static bool Get(CpuInstruction instruction) => instruction switch
    {
        CpuInstruction.BRL or
        CpuInstruction.JSL or
        CpuInstruction.MVN or
        CpuInstruction.MVP or
        CpuInstruction.PEA or
        CpuInstruction.PEI or
        CpuInstruction.PER or
        CpuInstruction.PHB or
        CpuInstruction.PHD or
        CpuInstruction.PHK or
        CpuInstruction.PHX or
        CpuInstruction.PHY or
        CpuInstruction.PLB or
        CpuInstruction.PLD or
        CpuInstruction.PLX or
        CpuInstruction.PLY or
        CpuInstruction.REP or
        CpuInstruction.SEP or
        CpuInstruction.STP or
        CpuInstruction.STZ or
        CpuInstruction.TCD or
        CpuInstruction.TCS or
        CpuInstruction.TDC or
        CpuInstruction.TSC or
        CpuInstruction.TXY or
        CpuInstruction.TYX or
        CpuInstruction.WAI or
        CpuInstruction.WDM or
        CpuInstruction.XBA or
        CpuInstruction.XCE => false,
        _ => true
    };
}
