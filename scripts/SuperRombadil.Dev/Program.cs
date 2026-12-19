var devUserPaths = GameUserPaths.FromRoot(Path.Combine(Path.GetTempPath(), "SuperRombadil.Dev"));
string? initialRomPath = null;

if (args.Length > 0)
{
    if (!string.Equals(args[0], "--home", StringComparison.OrdinalIgnoreCase))
        initialRomPath = args[0];
}
else
{
    string documentsPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
    string defaultRom = Path.Combine(documentsPath, "Roms", "SNES", "Super Mario World (USA).sfc");

    if (File.Exists(defaultRom))
        initialRomPath = defaultRom;
}

RootLoop.Run<RootSuperRombadilLoadState>(
    new GlfwVulkanHost(),
    [
        new UiSetup(),
        SuperRombadilControls.CreateEngineShortcutsSetup(),
        SuperRombadilControls.CreatePerfOverlaySetup(),
        new BridgeSetup("SuperRombadil"),
    ],
    injector =>
    {
        injector.Add(new SuperRombadilAppOptions(devUserPaths, false, initialRomPath, true));
    });
