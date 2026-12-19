namespace SuperRombadil;

/// <summary>Provides active ROM, cartridge hardware, and emulation speed diagnostics to AlvorKit's performance overlay.</summary>
[Root]
public class SuperRombadilPerfSection(SuperRombadilSettings settings) : IPerfSection
{
    private string romName = string.Empty;
    private string hardwareSummary = string.Empty;
    private double speed = 1.0;
    private bool paused;
    private bool fastForward;

    public void SetHome()
    {
        romName = string.Empty;
        hardwareSummary = string.Empty;
        paused = false;
        fastForward = false;
        speed = 1.0;
    }

    public void SetRunning(SuperRombadilRom rom)
    {
        romName = rom.DisplayName;
        hardwareSummary = rom.Header.FormatHardwareSummary();
    }

    public void UpdateStatus(double currentSpeed, bool isPaused, bool isFastForward)
    {
        speed = currentSpeed;
        paused = isPaused;
        fastForward = isFastForward;
    }

    public void WriteRows(PerfRowBuffer buffer)
    {
        if (romName.Length == 0)
        {
            buffer.AddRow("SNES: Home", "SuperRombadil\nNo ROM loaded.");
            return;
        }

        string shortTitle = romName.Length > 38 ? romName[..35] + "..." : romName;
        buffer.AddRow($"ROM: {shortTitle}", $"Active Cartridge\n{romName}");

        buffer.AddRow($"Cart: {hardwareSummary} (NTSC 60Hz)",
            $"Cartridge Hardware\n{hardwareSummary} running at NTSC 60Hz.");

        string runState = paused ? "Paused" : fastForward ? "Fast-Forward" : $"{speed:0.00}x";
        string audioState = settings.Muted ? "Muted" : $"Vol {settings.MasterVolume}%";
        buffer.AddRow($"Run: {runState}  |  Audio: {audioState}",
            "Emulation Speed & Audio\nCurrent emulation rate and master audio volume.");
    }
}
