namespace SuperRombadil;

public class SnesEmulator
{
    private const uint StateVersion = 1;
    private const int StateHeaderBytes = 72;

    private readonly CpuEmulatorState cpuState;
    private readonly SnesCartridge cartridge;
    private readonly SnesPpu ppu;
    private readonly SnesApu apu;
    private readonly SnesBus bus;
    private readonly CpuEmulator65C816 cpu;
    private readonly byte[] romHash;
    private readonly SystemParts parts;

    public SnesHeader Header => cartridge.Header;
    public CpuEmulatorState CpuState => cpuState;
    public SnesBus Bus => bus;
    public SnesPpu Ppu => ppu;
    public SnesApu Apu => apu;
    public SnesIo Io => parts.Io;
    public int BatterySaveSize => cartridge.BatterySaveSize;
    public bool BatterySaveDirty => cartridge.BatterySaveDirty;

    public SnesEmulator(ReadOnlySpan<byte> rom, Memory<byte> framebuffer, List<short> audioSamples)
        : this(rom, framebuffer, audioSamples, null)
    {
    }

    public SnesEmulator(
        ReadOnlySpan<byte> rom,
        Memory<byte> framebuffer,
        List<short> audioSamples,
        Func<string, byte[]?>? firmwareLoader)
    {
        romHash = SHA256.HashData(rom);
        cpuState = new CpuEmulatorState();
        cartridge = new SnesCartridge(rom, firmwareLoader);
        ppu = new SnesPpu(framebuffer);
        apu = new SnesApu(audioSamples);
        var p1 = new SnesController();
        var p2 = new SnesController();
        var io = new SnesIo(cpuState, p1, p2);
        var dma = new SnesDma();
        parts = new() { Io = io, Dma = dma, Player1 = p1, Player2 = p2 };
        bus = new SnesBus(cartridge, ppu, apu, io, dma);
        cpu = new CpuEmulator65C816(cpuState, bus);
        Reset();
    }

    public void Reset()
    {
        bus.Reset();
        cpu.Reset();
    }

    public long Step(long masterCycles)
    {
        long start = bus.MasterCycles;
        long target = start + masterCycles;

        while (bus.MasterCycles < target)
            cpu.Step();

        bus.CatchUpApu();
        return bus.MasterCycles - target;
    }

    public void StepFrame()
    {
        bool startOdd = parts.Io.OddFrame;

        while (parts.Io.OddFrame == startOdd)
            cpu.Step();

        bus.CatchUpApu();
    }

    public void SetButtons1(SnesButtons buttons) => parts.Player1.SetButtons(buttons);

    public void SetButtons2(SnesButtons buttons) => parts.Player2.SetButtons(buttons);

    public void LoadBatterySave(ReadOnlySpan<byte> source) => cartridge.LoadBatterySave(source);

    public void CopyBatterySave(Span<byte> destination) => cartridge.CopyBatterySave(destination);

    public void MarkBatterySaveClean() => cartridge.MarkBatterySaveClean();

    public byte[] SaveState()
    {
        byte[] payload = SerializePayload();
        byte[] payloadHash = SHA256.HashData(payload);
        var result = new byte[StateHeaderBytes + payload.Length];

        using var stream = new MemoryStream(result, writable: true);
        using var writer = new BinaryWriter(stream);
        writer.Write((byte)'S');
        writer.Write((byte)'R');
        writer.Write((byte)'B');
        writer.Write((byte)'S');
        writer.Write(StateVersion);
        writer.Write(romHash);
        writer.Write(payloadHash);
        writer.Write(payload);
        return result;
    }

    public bool TryLoadState(ReadOnlySpan<byte> data, [NotNullWhen(false)] out string? error)
    {
        if (data.Length < StateHeaderBytes)
        {
            error = "Save state file is too small or corrupted.";
            return false;
        }

        if (data[0] != (byte)'S' || data[1] != (byte)'R' || data[2] != (byte)'B' || data[3] != (byte)'S')
        {
            error = "File is not a valid SuperRombadil save state.";
            return false;
        }

        uint version = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(4, 4));

        if (version != StateVersion)
        {
            error = $"Unsupported save state version {version} (expected {StateVersion}).";
            return false;
        }

        if (!data.Slice(8, 32).SequenceEqual(romHash))
        {
            error = "Save state belongs to a different ROM.";
            return false;
        }

        ReadOnlySpan<byte> payload = data[StateHeaderBytes..];
        Span<byte> computedHash = stackalloc byte[32];
        SHA256.HashData(payload, computedHash);

        if (!data.Slice(40, 32).SequenceEqual(computedHash))
        {
            error = "Save state checksum mismatch (file is corrupted).";
            return false;
        }

        DeserializePayload(payload);
        error = null;
        return true;
    }

    private byte[] SerializePayload()
    {
        using var stream = new MemoryStream(327680);
        using var writer = new BinaryWriter(stream);
        cpuState.SaveState(writer);
        bus.SaveState(writer);
        parts.Io.SaveState(writer);
        parts.Dma.SaveState(writer);
        ppu.SaveState(writer);
        apu.SaveState(writer);
        parts.Player1.SaveState(writer);
        parts.Player2.SaveState(writer);
        cartridge.SaveState(writer);
        return stream.ToArray();
    }

    private void DeserializePayload(ReadOnlySpan<byte> payload)
    {
        using var stream = new MemoryStream(payload.ToArray(), writable: false);
        using var reader = new BinaryReader(stream);
        cpuState.LoadState(reader);
        bus.LoadState(reader);
        parts.Io.LoadState(reader);
        parts.Dma.LoadState(reader);
        ppu.LoadState(reader);
        apu.LoadState(reader);
        parts.Player1.LoadState(reader);
        parts.Player2.LoadState(reader);
        cartridge.LoadState(reader);
    }

    private struct SystemParts
    {
        public SnesIo Io;
        public SnesDma Dma;
        public SnesController Player1;
        public SnesController Player2;
    }
}
