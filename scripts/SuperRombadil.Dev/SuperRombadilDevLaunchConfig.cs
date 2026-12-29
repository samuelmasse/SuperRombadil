namespace SuperRombadil;

/// <summary>Development launch overrides for <c>SuperRombadil.Dev</c>.</summary>
[Root]
public record SuperRombadilDevLaunchConfig
{
    /// <summary>Gets an optional fallback ROM path used when neither a ROM argument nor <c>--home</c> is specified.</summary>
    [ConfigOption("Fallback ROM path for dev launches when neither a ROM argument nor --home is specified.")]
    public string? DevDefaultRom { get; init; }
}
