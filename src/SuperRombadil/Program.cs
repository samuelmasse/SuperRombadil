using SuperRombadil.Cpu;
using SuperRombadil.Cpu.Emulator;

var state = new CpuEmulatorState();
var bus = new CpuEmulatorBus();
var cpu = new CpuEmulator65C816(state, bus);

bus[0] = (byte)CpuOpcode.ADC_IM;
bus[1] = 0x10;
bus[2] = 0x00;

bus[3] = (byte)CpuOpcode.ADC_IM;
bus[4] = 0x10;
bus[5] = 0x00;

bus[6] = (byte)CpuOpcode.ADC_IM;
bus[7] = 0x10;
bus[8] = 0x00;

bus[9] = (byte)CpuOpcode.ADC_IM;
bus[10] = 0x10;
bus[11] = 0x00;

for (int i = 0; i < 4; i++)
    cpu.Step();
