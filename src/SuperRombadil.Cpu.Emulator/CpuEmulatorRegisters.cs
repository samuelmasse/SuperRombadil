namespace SuperRombadil.Cpu.Emulator;

public struct CpuEmulatorRegisters
{
    public CpuWord AC;
    public byte DBR;
    public CpuWord D;
    public byte K;
    public CpuWord PC;
    public CpuStatus P;
    public CpuWord S;
    public CpuWord X;
    public CpuWord Y;
}
