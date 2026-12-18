namespace SuperRombadil;

public static class SnesTiming
{
    public const double MasterHz = 39_375_000.0 * 6.0 / 11.0;
    public const long ApuClockNumerator = 1_024_000L * 11L;
    public const long ApuClockDenominator = 39_375_000L * 6L;
    public const int ApuSampleRate = 32_000;
    public const int SpcCyclesPerSample = 32;

    public const int MasterCyclesPerDot = 4;
    public const int DotsPerScanline = 341;
    public const int MasterCyclesPerScanline = 1364;
    public const int ShortScanlineMasterCycles = 1360;
    public const int ScanlinesPerFrame = 262;
    public const long MasterCyclesPerFrame = (long)MasterCyclesPerScanline * ScanlinesPerFrame;

    public const int CpuFastCycles = 6;
    public const int CpuSlowCycles = 8;
    public const int CpuXSlowCycles = 12;
    public const int DmaByteCycles = 8;
    public const int DramRefreshClock = 538;
    public const int DramRefreshCycles = 40;
    public const int HdmaInitClock = 12;
    public const int HdmaStartClock = 1104;
    public const int AutoJoypadCycles = 4224;
}
