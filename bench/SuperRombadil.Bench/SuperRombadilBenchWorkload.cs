namespace SuperRombadil;

internal readonly record struct SuperRombadilInputBeat(int StartFrame, int EndFrame, SnesButtons Buttons);

internal readonly record struct SuperRombadilRomSpec(
    string Name,
    string FileName,
    string Description,
    int WarmupFrames,
    int MeasureFrames,
    SuperRombadilInputBeat[] Script);

internal class SuperRombadilBenchWorkload(
    string name,
    Func<byte[]> loadRom,
    Func<string, byte[]?>? firmwareLoader,
    int warmupFrames,
    int measureFrames,
    SuperRombadilInputBeat[] script)
{
    private readonly byte[] framebuffer = new byte[SnesPpu.ScreenWidth * SnesPpu.ScreenHeight * 4];
    private readonly List<short> samples = [];
    private SnesEmulator? emulator;
    private byte[]? snapshot;
    private byte[]? expectedHash;

    public BenchResult Measure()
    {
        EnsurePrepared();

        if (!emulator!.TryLoadState(snapshot!, out var error))
            throw new InvalidOperationException($"Failed to restore benchmark snapshot for {name}: {error}");

        samples.Clear();
        long sampleTotal = 0;
        var timer = BenchTimer.Start();

        for (int i = 0; i < measureFrames; i++)
        {
            emulator.SetButtons1(ResolveButtons(warmupFrames + i));
            emulator.StepFrame();
            sampleTotal += samples.Count;
            samples.Clear();
        }

        var result = timer.Stop(measureFrames, "frame");
        VerifyDeterminism(sampleTotal);
        return result;
    }

    private void EnsurePrepared()
    {
        if (emulator != null)
            return;

        byte[] rom = loadRom();
        samples.EnsureCapacity(4096);
        emulator = new SnesEmulator(rom, framebuffer, samples, firmwareLoader);

        for (int frame = 0; frame < warmupFrames; frame++)
        {
            emulator.SetButtons1(ResolveButtons(frame));
            emulator.StepFrame();
            samples.Clear();
        }

        emulator.SetButtons1(0);
        snapshot = emulator.SaveState();
    }

    private SnesButtons ResolveButtons(int frame)
    {
        SnesButtons buttons = 0;

        for (int i = 0; i < script.Length; i++)
        {
            var beat = script[i];

            if (frame >= beat.StartFrame && frame < beat.EndFrame)
                buttons |= beat.Buttons;
        }

        return buttons;
    }

    private void VerifyDeterminism(long sampleTotal)
    {
        Span<byte> countBytes = stackalloc byte[8];
        BitConverter.TryWriteBytes(countBytes, sampleTotal);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hash.AppendData(framebuffer);
        hash.AppendData(countBytes);
        byte[] digest = hash.GetHashAndReset();

        if (expectedHash == null)
        {
            expectedHash = digest;

            if (ShouldPrintHashes())
                Console.Error.WriteLine($"[HASH] SuperRombadil/{name} = {Convert.ToHexString(digest)[..16]} samples={sampleTotal}");

            return;
        }

        if (!digest.AsSpan().SequenceEqual(expectedHash))
            throw new InvalidOperationException($"Non-deterministic output detected in benchmark '{name}'.");
    }

    private static bool ShouldPrintHashes()
    {
        var config = new ConfigBuilder()
            .WithEnvPrefix("BENCH")
            .Add<BenchHashConfig>()
            .Build([]);
        return config.ErrorMessage == null && config.Get<BenchHashConfig>().PrintHashes;
    }
}
