namespace SuperRombadil;

/// <summary>Root command and lifecycle coordinator shared across Home, gameplay, drag-and-drop, and menus.</summary>
[Root]
public class SuperRombadilSession(
    RootScope root,
    RootState state,
    RootScreen screen,
    RootInput input,
    RootUiCursor cursor,
    RootFileDialogs fileDialogs,
    RootPerf perf,
    SuperRombadilRomLoader romLoader,
    SuperRombadilSettings settings,
    SuperRombadilLibraryNavState libraryNav,
    SuperRombadilStateStore stateStore,
    SuperRombadilOsd osd,
    SuperRombadilPerfSection perfSection)
{
    private SessionState s;

    public bool HasActiveGame => s.ActiveRom != null;
    public SuperRombadilRom? ActiveRom => s.ActiveRom;
    public SuperRombadilMenuPage CurrentPage => s.CurrentPage;
    public int SlotsRevision => s.SlotsRevision;
    public bool IsPaused => s.IsPaused;
    public bool IsBridgeActive => s.IsBridgeActive;
    public double EmulationSpeed => s.EmulationSpeed;
    public bool FastForward => s.FastForward;

    public void Initialize()
    {
        if (s.Initialized)
            return;

        s.Initialized = true;
        perf.AddSection(perfSection);
        input.FilesDropped += OnFilesDropped;
    }

    public void SetPage(SuperRombadilMenuPage page) => s.CurrentPage = page;

    public void BindActiveGame(
        SuperRombadilRom rom,
        Action resume,
        Action reset,
        Func<byte[]> captureState,
        Func<byte[], (bool Ok, string? Error)> restoreState)
    {
        s.ActiveRom = rom;
        s.ResumeAction = resume;
        s.ResetAction = reset;
        s.CaptureState = captureState;
        s.RestoreState = restoreState;
        s.CurrentPage = SuperRombadilMenuPage.Main;
        s.IsPaused = false;
        s.IsBridgeActive = false;
        s.EmulationSpeed = 1.0;
        s.FastForward = false;
        perfSection.SetRunning(rom);
    }

    public void UnbindActiveGame()
    {
        s.ActiveRom = null;
        s.ResumeAction = null;
        s.ResetAction = null;
        s.CaptureState = null;
        s.RestoreState = null;
        s.IsPaused = false;
        s.IsBridgeActive = false;
        s.CurrentPage = SuperRombadilMenuPage.Main;
        perfSection.SetHome();
    }

    public void SetPaused(bool paused)
    {
        s.IsPaused = paused;

        if (paused)
            s.IsBridgeActive = false;
        else s.CurrentPage = SuperRombadilMenuPage.Main;
    }

    public void UpdateBridgeStatus(bool active, double speed, bool fastForward)
    {
        s.IsBridgeActive = active && !s.IsPaused;
        s.EmulationSpeed = speed;
        s.FastForward = fastForward;
    }

    public void ResumeGame() => s.ResumeAction?.Invoke();

    public void ResetGame()
    {
        if (s.ResetAction == null)
            return;

        s.ResetAction();
        osd.ShowInfo("Console Reset");
    }

    public void OpenSources()
    {
        libraryNav.ResetPicker();
        s.CurrentPage = SuperRombadilMenuPage.Sources;
    }

    public bool TryPickLibraryFolder()
    {
        string? defaultPath = ResolveFolderPickerStart();
        cursor.Show();
        string? picked = fileDialogs.PickFolder(defaultPath);

        if (string.IsNullOrWhiteSpace(picked))
            return false;

        AddLibraryFolder(picked);
        return true;
    }

    public void AddLibraryFolder(string path)
    {
        if (!Directory.Exists(path))
        {
            ReportError($"Folder not found: {path}");
            return;
        }

        string normalized = SuperRombadilLibraryFs.NormalizeFolderPath(path);
        bool added = settings.AddLibraryFolder(normalized);
        libraryNav.OpenLibrarySource(normalized);
        osd.ClearErrorBanner();
        string name = SuperRombadilLibraryFs.GetFolderDisplayName(normalized);
        osd.ShowInfo(added ? $"Added ROM Folder: {name}" : $"Opened ROM Folder: {name}");
    }

    public bool TryLaunchRomPath(string path)
    {
        if (!romLoader.TryLoadFromPath(path, out var rom, out var error))
        {
            ReportError(error);
            return false;
        }

        LaunchRom(rom);
        return true;
    }

    public void LaunchRom(SuperRombadilRom rom)
    {
        osd.ClearErrorBanner();

        if (!string.IsNullOrWhiteSpace(rom.SourcePath))
            settings.RecordRecentRom(rom.SourcePath);

        s.CurrentPage = SuperRombadilMenuPage.Main;
        root.Scope<SuperRombadilScope>()
            .With(rom)
            .Run(x => x.Scope<SuperRombadilLoaderScope>()
                .Run(l => l.Get<SuperRombadilRuntimeLoader>().Run()))
            .Run(x => state.Current = x.New<SuperRombadilRunState>());
    }

    public void ReturnHome()
    {
        osd.ClearToast();
        s.CurrentPage = SuperRombadilMenuPage.Main;
        state.Current = root.New<SuperRombadilHomeState>();
    }

    public void Quit() => screen.Close();

    public SuperRombadilStateSlotInfo GetSlotInfo(int slot) =>
        s.ActiveRom == null ? new(slot, false, null) : stateStore.GetSlotInfo(s.ActiveRom.Sha256Hex, slot);

    public bool SaveStateSlot(int slot)
    {
        if (s.ActiveRom == null || s.CaptureState == null)
            return false;

        int clamped = Math.Clamp(slot, 1, SuperRombadilSettings.SaveSlotCount);
        byte[] payload = s.CaptureState();
        stateStore.SaveSlot(s.ActiveRom.Sha256Hex, clamped, payload);
        settings.ActiveSaveSlot = clamped;
        s.SlotsRevision++;
        osd.ShowInfo($"Saved Slot {clamped}");
        return true;
    }

    public bool LoadStateSlot(int slot)
    {
        if (s.ActiveRom == null || s.RestoreState == null)
            return false;

        int clamped = Math.Clamp(slot, 1, SuperRombadilSettings.SaveSlotCount);

        if (!stateStore.TryLoadSlot(s.ActiveRom.Sha256Hex, clamped, out var bytes, out var readError))
        {
            osd.ShowWarning(readError);
            return false;
        }

        var (ok, loadError) = s.RestoreState(bytes);

        if (!ok)
        {
            ReportError(loadError ?? "Failed to load save state.");
            return false;
        }

        settings.ActiveSaveSlot = clamped;
        osd.ClearErrorBanner();
        osd.ShowInfo($"Loaded Slot {clamped}");
        return true;
    }

    public bool DeleteStateSlot(int slot)
    {
        if (s.ActiveRom == null)
            return false;

        int clamped = Math.Clamp(slot, 1, SuperRombadilSettings.SaveSlotCount);

        if (!stateStore.DeleteSlot(s.ActiveRom.Sha256Hex, clamped))
            return false;

        s.SlotsRevision++;
        osd.ShowInfo($"Deleted Slot {clamped}");
        return true;
    }

    private string? ResolveFolderPickerStart()
    {
        var folders = settings.LibraryFolders;

        if (folders.Count > 0)
        {
            string last = folders[^1];
            string? parent = Path.GetDirectoryName(last);

            if (!string.IsNullOrEmpty(parent) && Directory.Exists(parent))
                return parent;

            if (Directory.Exists(last))
                return last;
        }

        string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        return Directory.Exists(docs) ? docs : null;
    }

    private void ReportError(string message)
    {
        if (!HasActiveGame && s.CurrentPage == SuperRombadilMenuPage.Main)
        {
            osd.ClearToast();
            osd.SetErrorBanner(message);
        }
        else osd.ShowError(message);
    }

    private void OnFilesDropped(WindowFileDropEvent e)
    {
        if (e.Paths.Count == 0)
            return;

        string path = e.Paths[0];

        if (Directory.Exists(path))
        {
            AddLibraryFolder(path);

            if (!HasActiveGame)
            {
                libraryNav.HomeOnLibraryTab = true;
                s.CurrentPage = SuperRombadilMenuPage.Main;
            }

            return;
        }

        TryLaunchRomPath(path);
    }

    private struct SessionState
    {
        public bool Initialized;
        public SuperRombadilRom? ActiveRom;
        public SuperRombadilMenuPage CurrentPage;
        public int SlotsRevision;
        public bool IsPaused;
        public bool IsBridgeActive;
        public double EmulationSpeed;
        public bool FastForward;
        public Action? ResumeAction;
        public Action? ResetAction;
        public Func<byte[]>? CaptureState;
        public Func<byte[], (bool Ok, string? Error)>? RestoreState;
    }
}
