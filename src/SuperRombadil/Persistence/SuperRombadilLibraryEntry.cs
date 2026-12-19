namespace SuperRombadil;

/// <summary>Kind of item displayed inside the in-app ROM library or folder picker.</summary>
public enum SuperRombadilLibraryEntryKind
{
    Folder,
    Rom,
}

/// <summary>One selectable folder or SNES ROM entry shown in the library list.</summary>
public readonly record struct SuperRombadilLibraryEntry(
    string Name,
    string FullPath,
    SuperRombadilLibraryEntryKind Kind,
    string Badge);
