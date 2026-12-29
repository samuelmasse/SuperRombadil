namespace SuperRombadil;

/// <summary>Root-scope startup launch options for SuperRombadil.</summary>
[Root]
public record SuperRombadilLaunchConfig
{
    /// <summary>Gets an optional ROM file (.sfc, .smc, or .zip) to launch directly.</summary>
    [ConfigArgument("Optional ROM file (.sfc, .smc, or .zip) to launch directly.", Order = 0)]
    public string? Rom { get; init; }

    /// <summary>Gets whether to start on the Home screen without auto-loading a ROM.</summary>
    [ConfigOption("Start on the Home screen without auto-loading a ROM.")]
    public bool Home { get; init; }
}
