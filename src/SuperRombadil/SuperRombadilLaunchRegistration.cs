namespace SuperRombadil;

/// <summary>Shared configuration schema and setups for SuperRombadil Release and <c>.Dev</c> launchers.</summary>
public static class SuperRombadilLaunchRegistration
{
    /// <summary>Canonical game name for <c>Documents/My Games/SuperRombadil</c>.</summary>
    public const string GameName = "SuperRombadil";

    /// <summary>Environment variable prefix for SuperRombadil configuration.</summary>
    public const string EnvPrefix = "SUPERROMBADIL";

    /// <summary>CLI description shown in <c>--help</c>.</summary>
    public const string Description = "SNES emulator implemented in C# on AlvorKit.";

    /// <summary>Registers all SuperRombadil configuration records on <paramref name="builder"/>.</summary>
    public static void Configure(ConfigBuilder builder) =>
        builder.Add<SuperRombadilLaunchConfig>();

    /// <summary>Creates the shared root setups applied to both Release and <c>.Dev</c> launches.</summary>
    public static IRootSetup[] CreateSharedSetups(ConfigLoadResult config, GameUserPaths userPaths) =>
    [
        new UiSetup(),
        SuperRombadilControls.CreateEngineShortcutsSetup(),
        SuperRombadilControls.CreatePerfOverlaySetup(),
    ];
}
