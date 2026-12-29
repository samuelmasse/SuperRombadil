namespace SuperRombadil;

[Bench]
public class SuperRombadilBenchmarks : IBenchSuiteProvider
{
    private const int DefaultMeasureFrames = 120;

    private static readonly SuperRombadilRomSpec[] CommercialSpecs =
    [
        new(
            "SuperMarioWorld",
            "Super Mario World (USA).sfc",
            "LoROM Mode 1 + HDMA + SPC700/DSP (Yoshi's Island 1 gameplay)",
            480,
            DefaultMeasureFrames,
        [
            new(180, 195, SnesButtons.Start),
            new(240, 255, SnesButtons.Start),
            new(300, 315, SnesButtons.Start),
            new(370, 385, SnesButtons.B),
            new(450, 700, SnesButtons.Right),
            new(510, 535, SnesButtons.B),
        ]),
        new(
            "ZeldaALttP",
            "The Legend of Zelda - A Link to the Past (USA).sfc",
            "LoROM Mode 1 + transparency color math + rain",
            420,
            DefaultMeasureFrames,
        [
            new(180, 195, SnesButtons.Start),
            new(240, 255, SnesButtons.Start),
            new(300, 315, SnesButtons.Start),
            new(360, 375, SnesButtons.Start),
            new(410, 600, SnesButtons.Down),
        ]),
        new("SuperMarioKart", "Super Mario Kart (USA).sfc", "Mode 7 split-screen + DSP-1 coprocessor", 420, DefaultMeasureFrames,
        [
            new(180, 195, SnesButtons.Start),
            new(240, 255, SnesButtons.B),
            new(300, 315, SnesButtons.B),
            new(360, 375, SnesButtons.B),
            new(420, 600, SnesButtons.B),
        ]),
        new("DonkeyKongCountry", "Donkey Kong Country (USA).sfc", "HiROM + heavy DMA + 8-voice BRR/echo audio", 480, DefaultMeasureFrames,
        [
            new(220, 235, SnesButtons.Start),
            new(300, 315, SnesButtons.Start),
            new(380, 395, SnesButtons.Start),
            new(460, 650, SnesButtons.Right),
        ]),
        new("SuperMetroid", "Super Metroid (Japan, USA).sfc", "LoROM scrolling + color math + atmospheric audio", 420, DefaultMeasureFrames,
        [
            new(180, 195, SnesButtons.Start),
            new(260, 275, SnesButtons.Start),
            new(340, 355, SnesButtons.Start),
        ]),
        new("ChronoTrigger", "Chrono Trigger (USA).sfc", "HiROM + rich SPC700 audio + attract/gameplay", 480, DefaultMeasureFrames,
        [
            new(240, 255, SnesButtons.Start),
            new(320, 335, SnesButtons.Start),
            new(400, 415, SnesButtons.Start),
        ]),
        new("StarFox", "Star Fox (USA).sfc", "SuperFX 3D polygon rasterizer + PPU", 420, DefaultMeasureFrames,
        [
            new(200, 215, SnesButtons.Start),
            new(280, 295, SnesButtons.Start),
            new(360, 375, SnesButtons.Start),
        ]),
        new("YoshisIsland", "Super Mario World 2 - Yoshi's Island (USA).sfc", "SuperFX2 + heavy multi-layer PPU", 480, DefaultMeasureFrames,
        [
            new(240, 255, SnesButtons.Start),
            new(320, 335, SnesButtons.Start),
            new(400, 415, SnesButtons.Start),
        ]),
        new("KirbySuperStar", "Kirby Super Star (USA).sfc", "SA-1 10.74 MHz dual-65C816 coprocessor", 420, DefaultMeasureFrames,
        [
            new(180, 195, SnesButtons.Start),
            new(260, 275, SnesButtons.Start),
            new(340, 355, SnesButtons.Start),
        ]),
        new("MegaManX2", "Mega Man X2 (USA).sfc", "CX4 math/vector coprocessor + action gameplay", 420, DefaultMeasureFrames,
        [
            new(180, 195, SnesButtons.Start),
            new(260, 275, SnesButtons.Start),
            new(340, 355, SnesButtons.Start),
            new(400, 600, SnesButtons.Right),
        ]),
    ];

    public BenchSuite Create()
    {
        var synthetic = BuildSyntheticGroup();
        var commercial = BuildCommercialGroup();
        BenchNode[] roots = commercial != null ? [synthetic, commercial] : [synthetic];
        return new("SuperRombadil.Bench", roots);
    }

    private static BenchNode BuildSyntheticGroup()
    {
        var cpu = new SuperRombadilBenchWorkload(
            "Synthetic/Cpu65C816", SuperRombadilSyntheticRoms.BuildCpuLoopRom, null, 5, DefaultMeasureFrames, []);
        var mode1 = new SuperRombadilBenchWorkload(
            "Synthetic/PpuMode1", SuperRombadilSyntheticRoms.BuildPpuMode1Rom, null, 10, DefaultMeasureFrames, []);
        var mode7 = new SuperRombadilBenchWorkload(
            "Synthetic/PpuMode7", SuperRombadilSyntheticRoms.BuildPpuMode7Rom, null, 10, DefaultMeasureFrames, []);
        return BenchNode.Group("Synthetic", $"Checked-in deterministic SNES workloads ({DefaultMeasureFrames} frames/sample)",
        [
            BenchNode.Measure("Cpu65C816", "65C816 native 16-bit ALU/indexed loop (forced blank)", cpu.Measure),
            BenchNode.Measure("PpuMode1", "Mode 1 3-layer scrolling BG, 128 sprites, half color math, NMI", mode1.Measure),
            BenchNode.Measure("PpuMode7", "Mode 7 affine rotation/scroll, 128 sprites, half color math", mode7.Measure),
        ]);
    }

    private static BenchNode? BuildCommercialGroup()
    {
        string? romDir = ResolveRomDirectory();

        if (romDir == null)
            return null;

        Func<string, byte[]?> firmwareLoader = name =>
        {
            string fwPath = Path.Combine(romDir, name);
            return File.Exists(fwPath) ? File.ReadAllBytes(fwPath) : null;
        };

        List<BenchNode> nodes = [];

        for (int i = 0; i < CommercialSpecs.Length; i++)
        {
            var spec = CommercialSpecs[i];
            string path = Path.Combine(romDir, spec.FileName);

            if (!File.Exists(path))
                continue;

            var workload = new SuperRombadilBenchWorkload(
                $"Commercial/{spec.Name}",
                () => File.ReadAllBytes(path),
                firmwareLoader,
                spec.WarmupFrames,
                spec.MeasureFrames,
                spec.Script);
            nodes.Add(BenchNode.Measure(spec.Name, spec.Description, workload.Measure));
        }

        return nodes.Count == 0
            ? null
            : BenchNode.Group("Commercial", $"Local SNES ROM snapshots from {romDir} ({DefaultMeasureFrames} frames/sample)", [.. nodes]);
    }

    private static string? ResolveRomDirectory()
    {
        var config = new ConfigBuilder()
            .WithEnvPrefix("SUPERROMBADIL_BENCH")
            .Add<SuperRombadilBenchConfig>()
            .Build([]);
        string? overrideDir = config.ErrorMessage == null ? config.Get<SuperRombadilBenchConfig>().Roms : null;

        if (!string.IsNullOrWhiteSpace(overrideDir) && Directory.Exists(overrideDir))
            return overrideDir;

        string defaultDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Roms", "SNES");
        return Directory.Exists(defaultDir) ? defaultDir : null;
    }
}
