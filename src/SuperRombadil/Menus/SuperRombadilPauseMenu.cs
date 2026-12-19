namespace SuperRombadil;

/// <summary>Compact couch-friendly in-game pause menu overlay with Save States, Reset, Controls, Settings, and Home.</summary>
[Root]
public class SuperRombadilPauseMenu(
    RootUi ui,
    SuperRombadilStyle s,
    SuperRombadilSession session,
    SuperRombadilPromptHelper prompts,
    SuperRombadilSaveStatesMenu saveStatesMenu,
    SuperRombadilControlsMenu controlsMenu,
    SuperRombadilSettingsMenu settingsMenu)
{
    public void Create(EntMut root)
    {
        var lastRomHash = string.Empty;
        var cachedTitle = string.Empty;
        var cachedSubtitle = string.Empty;
        EntMut resumeBtn = default;
        EntMut saveStatesBtn = default;
        EntMut controlsBtn = default;
        EntMut settingsBtn = default;
        EntMut returnBtn = default;

        void SyncHeader()
        {
            var rom = session.ActiveRom;
            string hash = rom?.Sha256Hex ?? string.Empty;

            if (lastRomHash == hash)
                return;

            lastRomHash = hash;

            if (rom == null)
            {
                cachedTitle = "Paused";
                cachedSubtitle = string.Empty;
                return;
            }

            cachedTitle = rom.DisplayName;
            cachedSubtitle = $"NTSC 60 Hz  ·  {rom.Header.FormatHardwareSummary()}";
        }

        Vec2 CardSize()
        {
            var area = ui.Default.Size;

            if (session.CurrentPage == SuperRombadilMenuPage.Main)
                return (440f, 438f);

            if (session.CurrentPage == SuperRombadilMenuPage.SaveStates)
                return (Math.Min(area.X > 0f ? area.X - 64f : 740f, 740f), 516f);

            float w = area.X > 0f ? Math.Clamp(MathF.Round(area.X - 64f), 720f, 880f) : 860f;
            float h = area.Y > 0f ? Math.Clamp(MathF.Round(area.Y - 48f), 540f, 616f) : 600f;
            return (w, h);
        }

        Node(root, out var backdrop)
            .Mutate(s.PauseBackdrop)
            .IsFocusScopeV(true)
            .IsDisabledF(() => !session.IsPaused)
            .OnRefreshF(() =>
            {
                SyncHeader();
                returnBtn = resumeBtn;
            });
        {
            Node(backdrop, out var card)
                .Mutate(s.Panel)
                .SizeRelativeV((0, 0))
                .SizeF(CardSize);
            {
                Node(card, out var mainPage)
                    .SizeWeightV(1f)
                    .SizeRelativeV((1, 0))
                    .InnerLayoutV(InnerLayout.VerticalList)
                    .InnerSpacingV(10f)
                    .IsDisabledF(() => session.CurrentPage != SuperRombadilMenuPage.Main)
                    .OnRefreshF(() =>
                    {
                        var target = returnBtn != default && returnBtn.IsAlive ? returnBtn : resumeBtn;

                        if (target != default && ui.Focus.IsKeyboardNavigation)
                            ui.Focus.Focus(target, true);
                    });
                {
                    Node(mainPage)
                        .Mutate(s.Heading)
                        .SizeRelativeV((1, 0))
                        .SizeTextRelativeV((0, 0))
                        .SizeV((0, 28f))
                        .FontSizeV(20)
                        .TextAlignmentV(Alignment.Center)
                        .TextF(() => cachedTitle);

                    Node(mainPage)
                        .Mutate(s.MetaText)
                        .SizeWeightTypeV(SizeWeightType.Self)
                        .SizeRelativeV((1, 0))
                        .SizeV((0, 20f))
                        .TextAlignmentV(Alignment.Center)
                        .TextF(() => cachedSubtitle);

                    Node(mainPage, out resumeBtn)
                        .Mutate(n => s.FullWidthButton(n, true))
                        .SizeV((0, 44f))
                        .IsInitialFocusV(true)
                        .TextV("Resume")
                        .OnClickF(session.ResumeGame);

                    Node(mainPage, out saveStatesBtn)
                        .Mutate(n => s.FullWidthButton(n, false))
                        .SizeV((0, 44f))
                        .TextV("Save States")
                        .OnClickF(() =>
                        {
                            returnBtn = saveStatesBtn;
                            session.SetPage(SuperRombadilMenuPage.SaveStates);
                        });

                    Node(mainPage)
                        .Mutate(n => s.FullWidthButton(n, false))
                        .SizeV((0, 44f))
                        .TextV("Reset")
                        .OnClickF(() =>
                        {
                            session.ResetGame();
                            session.ResumeGame();
                        });

                    Node(mainPage)
                        .Mutate(s.Divider);

                    Node(mainPage, out var configRow)
                        .SizeWeightTypeV(SizeWeightType.Self)
                        .SizeRelativeV((1, 0))
                        .SizeV((0, 42f))
                        .InnerLayoutV(InnerLayout.HorizontalList)
                        .InnerSizingV(InnerSizing.HorizontalWeight)
                        .InnerSpacingV(10f);
                    {
                        Node(configRow, out controlsBtn)
                            .Mutate(n => s.FullWidthButton(n, false))
                            .SizeWeightTypeV(SizeWeightType.Proportional)
                            .SizeWeightV(1f)
                            .SizeRelativeV((0, 1))
                            .SizeV((0, 0))
                            .TextV("Controls")
                            .OnClickF(() =>
                            {
                                returnBtn = controlsBtn;
                                session.SetPage(SuperRombadilMenuPage.Controls);
                            });

                        Node(configRow, out settingsBtn)
                            .Mutate(n => s.FullWidthButton(n, false))
                            .SizeWeightTypeV(SizeWeightType.Proportional)
                            .SizeWeightV(1f)
                            .SizeRelativeV((0, 1))
                            .SizeV((0, 0))
                            .TextV("Settings")
                            .OnClickF(() =>
                            {
                                returnBtn = settingsBtn;
                                session.SetPage(SuperRombadilMenuPage.Settings);
                            });
                    }

                    Node(mainPage, out var exitRow)
                        .SizeWeightTypeV(SizeWeightType.Self)
                        .SizeRelativeV((1, 0))
                        .SizeV((0, 42f))
                        .InnerLayoutV(InnerLayout.HorizontalList)
                        .InnerSizingV(InnerSizing.HorizontalWeight)
                        .InnerSpacingV(10f);
                    {
                        Node(exitRow)
                            .Mutate(n => s.FullWidthButton(n, false))
                            .SizeWeightTypeV(SizeWeightType.Proportional)
                            .SizeWeightV(1f)
                            .SizeRelativeV((0, 1))
                            .SizeV((0, 0))
                            .TextV("Exit to Home")
                            .OnClickF(session.ReturnHome);

                        Node(exitRow)
                            .Mutate(n => s.FullWidthButton(n, false))
                            .SizeWeightTypeV(SizeWeightType.Proportional)
                            .SizeWeightV(1f)
                            .SizeRelativeV((0, 1))
                            .SizeV((0, 0))
                            .TextV("Quit")
                            .OnClickF(session.Quit);
                    }
                }

                Node(card, out var saveSlot)
                    .SizeWeightV(1f)
                    .SizeRelativeV((1, 0))
                    .IsDisabledF(() => session.CurrentPage != SuperRombadilMenuPage.SaveStates);
                {
                    saveStatesMenu.Create(
                        saveSlot,
                        () => session.IsPaused && session.CurrentPage == SuperRombadilMenuPage.SaveStates,
                        () => session.SetPage(SuperRombadilMenuPage.Main));
                }

                Node(card, out var controlsSlot)
                    .SizeWeightV(1f)
                    .SizeRelativeV((1, 0))
                    .IsDisabledF(() => session.CurrentPage != SuperRombadilMenuPage.Controls);
                {
                    controlsMenu.Create(
                        controlsSlot,
                        () => session.IsPaused && session.CurrentPage == SuperRombadilMenuPage.Controls,
                        () => session.SetPage(SuperRombadilMenuPage.Main));
                }

                Node(card, out var settingsSlot)
                    .SizeWeightV(1f)
                    .SizeRelativeV((1, 0))
                    .IsDisabledF(() => session.CurrentPage != SuperRombadilMenuPage.Settings);
                {
                    settingsMenu.Create(
                        settingsSlot,
                        () => session.IsPaused && session.CurrentPage == SuperRombadilMenuPage.Settings,
                        () => session.SetPage(SuperRombadilMenuPage.Main));
                }

                Node(card)
                    .Mutate(s.LegendBar)
                    .TextF(() => session.CurrentPage switch
                    {
                        SuperRombadilMenuPage.SaveStates => prompts.SaveStatesLegend(),
                        SuperRombadilMenuPage.Controls => prompts.ControlsLegend(),
                        SuperRombadilMenuPage.Settings => prompts.SettingsLegend(),
                        _ => prompts.PauseLegend(),
                    });
            }
        }
    }
}
