return GameLauncher.RunRelease<RootSuperRombadilLoadState>(
    new()
    {
        GameName = SuperRombadilLaunchRegistration.GameName,
        EnvPrefix = SuperRombadilLaunchRegistration.EnvPrefix,
        Description = SuperRombadilLaunchRegistration.Description,
        CreateGraphicsHost = static () => new GlfwVulkanHost(),
        ConfigureConfig = SuperRombadilLaunchRegistration.Configure,
        CreateSharedSetups = SuperRombadilLaunchRegistration.CreateSharedSetups,
        ConfigureRoot = static root =>
        {
            var userPaths = root.Get<GameUserPaths>();
            var launch = root.Get<SuperRombadilLaunchConfig>();
            var hasWindowConfig = File.Exists(userPaths.WindowConfigPath);
            var initialRomPath = launch.Home || string.IsNullOrWhiteSpace(launch.Rom) ? null : launch.Rom;
            root.Add(new SuperRombadilAppOptions(userPaths, true, initialRomPath, !hasWindowConfig));
        },
    },
    args);
