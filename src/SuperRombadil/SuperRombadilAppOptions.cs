namespace SuperRombadil;

/// <summary>Application startup and persistence options supplied by the desktop or dev launcher.</summary>
public record SuperRombadilAppOptions(
    GameUserPaths UserPaths,
    bool PersistSettings,
    string? InitialRomPath,
    bool ApplyDefaultWindowSize);
