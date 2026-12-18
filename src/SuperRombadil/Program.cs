var userPaths = new GameUserPaths("SuperRombadil");
var hasWindowConfig = File.Exists(userPaths.WindowConfigPath);

RootLoop.Run<RootSuperRombadilLoadState>(
    new GlfwOpenGLHost(),
    [
        new EngineShortcutsSetup(),
        new WindowConfigSetup(userPaths.WindowConfigPath),
        new InputConfigSetup(userPaths.ControlsConfigPath),
    ],
    injector =>
    {
        string? romPath = args.Length > 0 && File.Exists(args[0]) ? args[0] : null;
        byte[]? rom = romPath != null ? File.ReadAllBytes(romPath) : null;
        injector.Add(new SuperRombadilStartupRom(rom, romPath != null ? Path.GetDirectoryName(romPath) : null));
        injector.Add(new SuperRombadilWindowOptions(!hasWindowConfig));
    });
