namespace SuperRombadil;

/// <summary>Root startup state hosting the SuperRombadil Home screen when no ROM is actively running.</summary>
[Root]
public class SuperRombadilHomeState(
    RootBackbuffer backbuffer,
    RootUi ui,
    RootInput input,
    RootInputActions actions,
    RootPerf perf,
    PerfOverlayWindowState windowState,
    SuperRombadilControls controls,
    SuperRombadilLibraryNavState libraryNav,
    SuperRombadilSession session,
    SuperRombadilOsd osd,
    SuperRombadilHomeMenu homeMenu) : State
{
    private UiSurface? surface;
    private Action? requestMenuRefresh;

    public override void Load()
    {
        input.CursorMode = CursorMode.Normal;
        session.SetPage(SuperRombadilMenuPage.Main);
        surface = ui.Surfaces.Create(() => ui.Default.CurrentScale, 10f);
        requestMenuRefresh = homeMenu.Create(surface.Root);
        ui.Focus.SetKeyboardMode(true);
    }

    public override void Unload()
    {
        windowState.CancelEdit();
        controls.CancelRebind();
        requestMenuRefresh = null;
        surface?.Dispose();
        surface = null;
        ui.Mouse.Release();
    }

    public override void Update(double delta)
    {
        osd.Update(delta);

        var wasCapturing = controls.IsCapturingRebind;
        controls.PollRebind();

        if (wasCapturing || controls.IsCapturingRebind)
        {
            ui.Input.Cancel.Consume();
            return;
        }

        if (windowState.ConsumeEscape() || perf.IsCapturingInput
            || actions.TextEntryContext.IsActive || actions.RebindCaptureContext.IsActive)
            return;

        if (ui.Input.Cancel.WasPressed)
        {
            ui.Input.Cancel.Consume();

            if (session.CurrentPage == SuperRombadilMenuPage.Sources)
            {
                if (libraryNav.TryStepPickerUp())
                    requestMenuRefresh?.Invoke();
                else session.SetPage(SuperRombadilMenuPage.Main);
            }
            else if (session.CurrentPage != SuperRombadilMenuPage.Main)
            {
                session.SetPage(SuperRombadilMenuPage.Main);
            }
            else if (libraryNav.HomeOnLibraryTab && libraryNav.TryStepLibraryUp())
            {
                requestMenuRefresh?.Invoke();
            }
        }
    }

    public override void Render() => backbuffer.Clear((0f, 0f, 0f, 1f));
}
