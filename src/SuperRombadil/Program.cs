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
        byte[]? rom = args.Length > 0 && File.Exists(args[0]) ? File.ReadAllBytes(args[0]) : null;
        injector.Add(new SuperRombadilStartupRom(rom));
        injector.Add(new SuperRombadilWindowOptions(!hasWindowConfig));
    });
