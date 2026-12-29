namespace SuperRombadil;

/// <summary>Environment-bound benchmark ROM directory configuration for <c>SuperRombadil.Bench</c>.</summary>
internal record SuperRombadilBenchConfig
{
    /// <summary>Gets an optional directory containing local commercial SNES ROMs to benchmark.</summary>
    [ConfigOption("Directory containing local SNES ROM files for commercial benchmarks.")]
    public string? Roms { get; init; }
}
