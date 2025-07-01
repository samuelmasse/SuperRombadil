namespace SuperRombadil.Cpu.Emulator;

public struct CpuEmulatorRegisters
{
    public CpuWord AC;
    public byte DBR;
    public CpuWord D;
    public byte K;
    public CpuWord PC;
    public CpuWord S;
    public CpuWord X;
    public CpuWord Y;

    public bool Break;
    public bool Carry;
    public bool Decimal;
    public bool Emulation;
    public bool Interrupt;
    public bool AccumulatorWidth;
    public bool Negative;
    public bool Overflow;
    public bool IndexWidth;
    public bool Zero;
}
