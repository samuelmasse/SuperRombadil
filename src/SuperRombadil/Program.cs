var userPaths = new GameUserPaths("SuperRombadil");
var hasWindowConfig = File.Exists(userPaths.WindowConfigPath);
string? initialRomPath = args.Length > 0 ? args[0] : null;

RootLoop.Run<RootSuperRombadilLoadState>(
    new GlfwVulkanHost(),
    [
        new UiSetup(),
        SuperRombadilControls.CreateEngineShortcutsSetup(),
        SuperRombadilControls.CreatePerfOverlaySetup(),
        new WindowConfigSetup(userPaths.WindowConfigPath),
        new InputConfigSetup(userPaths.ControlsConfigPath),
    ],
    injector =>
    {
        injector.Add(new SuperRombadilAppOptions(userPaths, true, initialRomPath, !hasWindowConfig));
    });
