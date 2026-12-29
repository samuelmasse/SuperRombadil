return GameLauncher.RunDev<RootSuperRombadilLoadState>(
    new()
    {
        GameName = SuperRombadilLaunchRegistration.GameName,
        EnvPrefix = SuperRombadilLaunchRegistration.EnvPrefix,
        Description = SuperRombadilLaunchRegistration.Description,
        CreateGraphicsHost = static () => new GlfwVulkanHost(),
        ConfigureConfig = static builder =>
        {
            SuperRombadilLaunchRegistration.Configure(builder);
            builder.Add<SuperRombadilDevLaunchConfig>();
        },
        CreateSharedSetups = SuperRombadilLaunchRegistration.CreateSharedSetups,
        ConfigureRoot = static root =>
        {
            var devUserPaths = GameUserPaths.FromRoot(Path.Combine(Path.GetTempPath(), "SuperRombadil.Dev"));
            var launch = root.Get<SuperRombadilLaunchConfig>();
            var devLaunch = root.Get<SuperRombadilDevLaunchConfig>();
            var initialRomPath = ResolveDevRomPath(launch, devLaunch);
            root.Add(new SuperRombadilAppOptions(devUserPaths, false, initialRomPath, true));
        },
    },
    args,
    new BridgeSetup("SuperRombadil"));

static string? ResolveDevRomPath(SuperRombadilLaunchConfig launch, SuperRombadilDevLaunchConfig devLaunch)
{
    if (launch.Home)
        return null;

    if (!string.IsNullOrWhiteSpace(launch.Rom))
        return launch.Rom;

    if (!string.IsNullOrWhiteSpace(devLaunch.DevDefaultRom))
        return devLaunch.DevDefaultRom;

    var documentsPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
    var defaultRom = Path.Combine(documentsPath, "Roms", "SNES", "Super Mario World (USA).sfc");
    return File.Exists(defaultRom) ? defaultRom : null;
}
