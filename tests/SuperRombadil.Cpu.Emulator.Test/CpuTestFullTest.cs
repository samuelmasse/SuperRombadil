namespace SuperRombadil;

[TestClass]
public class CpuTestFullTest
{
    [TestMethod]
    public void ExecuteAllInstructionsMatchReferenceLog()
    {
        var state = new CpuEmulatorState();
        var bus = new FlatCpuEmulatorBus();
        var cpu = new CpuEmulator65C816(state, bus);
        var logger = new CpuEmulatorLogger(state, bus, cpu);

        var rom = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "cputest-full.bin"));

        for (uint i = 0; i < rom.Length; i++)
        {
            uint bank = i / 0x8000;
            uint offset = i % 0x8000;
            ushort addr = (ushort)(0x8000 + offset);
            bus[((byte)bank, addr)] = rom[i];
        }

        string[] log = ReadReferenceLog();
        cpu.Reset();

        for (int i = 0; i < log.Length - 1; i++)
        {
            string actual = logger.Log();
            int expectedIndex = log[i].IndexOf("A:", StringComparison.Ordinal);
            int actualIndex = actual.IndexOf("A:", StringComparison.Ordinal);

            string expectedState = log[i][expectedIndex..];
            string actualState = actual[actualIndex..];

            Assert.AreEqual(expectedState, actualState, $"Mismatch at instruction {i}: expected '{log[i]}', actual '{actual}'.");
            cpu.Step();
        }
    }

    private static string[] ReadReferenceLog()
    {
        using var zip = ZipFile.OpenRead(Path.Combine(AppContext.BaseDirectory, "cputest-full-log.zip"));
        var entry = zip.GetEntry("cputest-full.txt")!;
        using var reader = new StreamReader(entry.Open());
        return reader.ReadToEnd().ReplaceLineEndings("\n").Split('\n');
    }
}
