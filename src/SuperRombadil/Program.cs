using SuperRombadil.Cpu.Emulator;

var state = new CpuEmulatorState();
var bus = new CpuEmulatorBus();
var cpu = new CpuEmulator65C816(state, bus);

for (int i = 0; i < 10; i++)
    cpu.Step();
