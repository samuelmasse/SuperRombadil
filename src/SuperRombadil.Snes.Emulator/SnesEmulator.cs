namespace SuperRombadil;

public class SnesEmulator
{
    private readonly CpuEmulatorState cpuState;
    private readonly SnesCartridge cartridge;
    private readonly SnesPpu ppu;
    private readonly SnesApu apu;
    private readonly SnesIo io;
    private readonly SnesBus bus;
    private readonly CpuEmulator65C816 cpu;
    private readonly Controllers controllers;

    public SnesHeader Header => cartridge.Header;
    public CpuEmulatorState CpuState => cpuState;
    public SnesBus Bus => bus;
    public SnesPpu Ppu => ppu;
    public SnesApu Apu => apu;
    public SnesIo Io => io;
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
        cpuState = new CpuEmulatorState();
        cartridge = new SnesCartridge(rom, firmwareLoader);
        ppu = new SnesPpu(framebuffer);
        apu = new SnesApu(audioSamples);
        controllers = new() { Player1 = new SnesController(), Player2 = new SnesController() };
        io = new SnesIo(cpuState, controllers.Player1, controllers.Player2);
        var dma = new SnesDma();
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
        bool startOdd = io.OddFrame;

        while (io.OddFrame == startOdd)
            cpu.Step();

        bus.CatchUpApu();
    }

    public void SetButtons1(SnesButtons buttons) => controllers.Player1.SetButtons(buttons);

    public void SetButtons2(SnesButtons buttons) => controllers.Player2.SetButtons(buttons);

    public void LoadBatterySave(ReadOnlySpan<byte> source) => cartridge.LoadBatterySave(source);

    public void CopyBatterySave(Span<byte> destination) => cartridge.CopyBatterySave(destination);

    public void MarkBatterySaveClean() => cartridge.MarkBatterySaveClean();

    private struct Controllers
    {
        public SnesController Player1;
        public SnesController Player2;
    }
}
