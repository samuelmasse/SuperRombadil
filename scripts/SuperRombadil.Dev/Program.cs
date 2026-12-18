RootLoop.Run<RootSuperRombadilLoadState>(
    new GlfwOpenGLHost(),
    [new EngineShortcutsSetup(), new BridgeSetup()],
    injector =>
    {
        string documentsPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        string romFile = Path.Combine(documentsPath, "Roms", "SNES", "Super Mario World (USA).sfc");

        if (args.Length > 0)
            romFile = args[0];

        injector.Add(new SuperRombadilStartupRom(File.ReadAllBytes(romFile), Path.GetDirectoryName(romFile)));
        injector.Add(new SuperRombadilWindowOptions(true));
    });
