namespace SuperRombadil.Cpu.Emulator;

public class CpuEmulator65C816(CpuEmulatorState state, CpuEmulatorBus bus)
{
    public void Step()
    {
        var code = bus[state.PC++];

        Console.WriteLine($"opcode {code:X2}");
    }
}
