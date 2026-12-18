namespace SuperRombadil;

[SuperRombadil]
public class SuperRombadilEmulator(SuperRombadilRom rom, SuperRombadilFramebuffer framebuffer, SuperRombadilAudio audio)
{
    private readonly SnesEmulator snes = new(
        rom.Bytes,
        framebuffer.Pixels,
        audio.Samples,
        name => LoadFirmware(rom.Directory, name));

    public int BatterySaveSize => snes.BatterySaveSize;
    public bool BatterySaveDirty => snes.BatterySaveDirty;

    public void Reset() => snes.Reset();

    public long Step(long masterCycles) => snes.Step(masterCycles);

    public void SetButtons1(SnesButtons buttons) => snes.SetButtons1(buttons);

    public void SetButtons2(SnesButtons buttons) => snes.SetButtons2(buttons);

    public void LoadBatterySave(ReadOnlySpan<byte> source) => snes.LoadBatterySave(source);

    public void CopyBatterySave(Span<byte> destination) => snes.CopyBatterySave(destination);

    public void MarkBatterySaveClean() => snes.MarkBatterySaveClean();

    private static byte[]? LoadFirmware(string? romDirectory, string fileName)
    {
        if (romDirectory != null)
        {
            string inRomDir = Path.Combine(romDirectory, fileName);

            if (File.Exists(inRomDir))
                return File.ReadAllBytes(inRomDir);
        }

        string inBaseDir = Path.Combine(AppContext.BaseDirectory, fileName);
        return File.Exists(inBaseDir) ? File.ReadAllBytes(inBaseDir) : null;
    }
}
