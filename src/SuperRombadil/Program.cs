using System.IO.Compression;
using SuperRombadil.Cpu.Emulator;

var state = new CpuEmulatorState();
var bus = new CpuEmulatorBus();
var cpu = new CpuEmulator65C816(state, bus);
var logger = new CpuEmulatorLogger(state, bus, cpu);

using var zip = ZipFile.OpenRead("cputest-full-log.zip");
var entry = zip.GetEntry("cputest-full.txt")!;

using var reader = new StreamReader(entry.Open());
var log = reader.ReadToEnd().ReplaceLineEndings().Split(Environment.NewLine);

var rom = File.ReadAllBytes("cputest-full.sfc");
for (uint i = 0; i < rom.Length; i++)
{
    uint bank = i / 0x8000;
    uint offset = i % 0x8000;
    ushort addr = (ushort)(0x8000 + offset);

    bus[((byte)bank, addr)] = rom[i];
}

cpu.Reset();

for (int i = 0; i < 5; i++)
{
    Console.WriteLine(logger.Log());
    cpu.Step();
}
