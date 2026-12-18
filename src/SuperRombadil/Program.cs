var userPaths = new GameUserPaths("SuperRombadil");

RootLoop.Run<RootSuperRombadilState>(
    new GlfwOpenGLHost(),
    [
        new EngineShortcutsSetup(),
        new WindowConfigSetup(userPaths.WindowConfigPath),
        new InputConfigSetup(userPaths.ControlsConfigPath),
    ]);
