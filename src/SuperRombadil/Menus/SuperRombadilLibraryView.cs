namespace SuperRombadil;

/// <summary>Reusable controller-friendly ROM library browser used inside Home.</summary>
[Root]
public class SuperRombadilLibraryView(
    RootUi ui,
    SuperRombadilStyle s,
    SuperRombadilDraw draw,
    SuperRombadilScrollView scrollView,
    SuperRombadilSettings settings,
    SuperRombadilLibraryNavState nav,
    SuperRombadilSession session)
{
    public Action Create(
        EntMut root,
        Func<bool> isVisible,
        Action<EntMut> onOpenSources,
        out Func<string> statusText,
        out Action requestRefresh)
    {
        var entries = new List<SuperRombadilLibraryEntry>();
        var mounted = new List<EntMut>();
        var builtLibRev = -1;
        var builtNavRev = -1;
        var pendingFocus = false;
        var status = "SNES EMULATOR";
        var canStepUp = false;
        EntMut firstItem = default;
        SuperRombadilScrollHandle scroll = null!;
        EntMut content = default;

        Node(root, out var container)
            .SizeRelativeV((1, 1))
            .InnerLayoutV(InnerLayout.VerticalList)
            .InnerSizingV(InnerSizing.VerticalWeight);

        scroll = scrollView.Create(
            container,
            56f,
            isVisible,
            out _,
            out content);
        content.Mutate().InnerSpacingV(6f);

        container.Mutate()
            .OnRefreshF(() =>
            {
                var focusOnSync = pendingFocus;
                pendingFocus = false;

                if (builtLibRev != settings.LibraryRevision || builtNavRev != nav.LibraryRevision)
                    Rebuild(focusOnSync);
                else if (focusOnSync && firstItem != default && ui.Focus.IsKeyboardNavigation)
                    ui.Focus.Focus(firstItem, true);
            })
            .OnUpdateF(() =>
            {
                if (builtLibRev != settings.LibraryRevision || builtNavRev != nav.LibraryRevision)
                {
                    pendingFocus = false;
                    Rebuild(true);
                }
                else if (pendingFocus)
                {
                    pendingFocus = false;

                    if (firstItem != default && ui.Focus.IsKeyboardNavigation)
                        ui.Focus.Focus(firstItem, true);
                }
            });

        statusText = () => status;
        requestRefresh = () =>
        {
            pendingFocus = true;
            container.RefreshCountFV = 1;
        };
        return () => pendingFocus = true;

        void Rebuild(bool focusFirst)
        {
            nav.EnsureValidLibraryPath();

            for (var i = 0; i < mounted.Count; i++)
                NodesRemove(content, mounted[i]);

            mounted.Clear();
            scroll.Reset();
            builtLibRev = settings.LibraryRevision;
            builtNavRev = nav.LibraryRevision;

            EntMut firstFocusable;
            var folders = settings.LibraryFolders;

            if (folders.Count == 0)
            {
                status = "SNES EMULATOR";
                canStepUp = false;
                firstFocusable = BuildEmptyState();
            }
            else if (nav.CurrentLibraryPath == null)
            {
                status = $"ROM FOLDERS  ·  {folders.Count}";
                canStepUp = false;
                firstFocusable = BuildSourceRootList(folders);
            }
            else
            {
                string current = nav.CurrentLibraryPath;
                string crumb = SuperRombadilLibraryFs.FormatBreadcrumb(nav.ActiveSourceRoot, current).ToUpperInvariant();
                canStepUp = folders.Count > 1 || SuperRombadilLibraryFs.TryGetParent(current, nav.ActiveSourceRoot, out _);
                firstFocusable = BuildDirectoryContents(current, crumb, folders.Count > 1);
            }

            firstItem = firstFocusable;

            if (focusFirst && isVisible() && firstFocusable != default && ui.Focus.IsKeyboardNavigation)
                ui.Focus.Focus(firstFocusable, true);
        }

        EntMut BuildEmptyState()
        {
            Node(content, out var box)
                .SizeWeightTypeV(SizeWeightType.Self)
                .SizeRelativeV((1, 0))
                .SizeV((0, 150f))
                .PaddingV((20f, 24f, 20f, 16f))
                .InnerLayoutV(InnerLayout.VerticalList)
                .InnerSpacingV(16f);
            {
                Node(box)
                    .Mutate(s.MetaText)
                    .SizeWeightTypeV(SizeWeightType.Self)
                    .SizeRelativeV((1, 0))
                    .SizeV((0, 32f))
                    .FontSizeV(SuperRombadilTheme.BodyTextSize)
                    .TextAlignmentV(Alignment.Center)
                    .TextV("No ROM folders added.");

                Node(box, out var addBtn)
                    .Mutate(s.PrimaryButton)
                    .AlignmentV(Alignment.Horizontal)
                    .TextV("+ Add ROM Folder")
                    .OnClickF(() => onOpenSources(addBtn));

                mounted.Add(box);
                return addBtn;
            }
        }

        EntMut BuildSourceRootList(IReadOnlyList<string> folders)
        {
            EntMut first = default;
            var exited = nav.TakeLastExitedLibraryPath();

            for (var i = 0; i < folders.Count; i++)
            {
                var folder = folders[i];
                var name = SuperRombadilLibraryFs.GetFolderDisplayName(folder);
                var exists = Directory.Exists(folder);
                var badge = exists ? SuperRombadilLibraryFs.FormatRomCount(SuperRombadilLibraryFs.CountDirectRoms(folder)) : "MISSING";
                var badgeColor = exists ? SuperRombadilTheme.SkyBright : SuperRombadilTheme.ErrorStripe;
                var row = MountRow(name, badge, badgeColor, () =>
                {
                    nav.OpenLibrarySource(folder);
                    pendingFocus = true;
                    container.RefreshCountFV = 1;
                });
                mounted.Add(row);

                if (exited != null && string.Equals(folder, exited, StringComparison.OrdinalIgnoreCase))
                    first = row;
                else if (first == default)
                    first = row;
            }

            return first;
        }

        EntMut BuildDirectoryContents(string folder, string crumb, bool multipleSources)
        {
            EntMut first = default;

            if (!Directory.Exists(folder))
            {
                status = $"{crumb}  ·  MISSING";
                MountNotice($"Folder not found: {folder}");
                return default;
            }

            if (canStepUp)
            {
                bool atSourceRoot = nav.ActiveSourceRoot != null
                    && string.Equals(
                        SuperRombadilLibraryFs.NormalizeFolderPath(folder),
                        SuperRombadilLibraryFs.NormalizeFolderPath(nav.ActiveSourceRoot),
                        StringComparison.OrdinalIgnoreCase);
                string upLabel = atSourceRoot && multipleSources ? "↑  All ROM Folders" : "↑  Parent Folder";
                var upRow = MountRow(upLabel, "UP", SuperRombadilTheme.CrimsonText, () =>
                {
                    if (nav.TryStepLibraryUp())
                    {
                        pendingFocus = true;
                        container.RefreshCountFV = 1;
                    }
                });
                mounted.Add(upRow);
                first = upRow;
            }

            SuperRombadilLibraryFs.ListDirectory(folder, true, entries);
            var romCount = 0;
            var exited = nav.TakeLastExitedLibraryPath();
            EntMut matchedExited = default;

            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];

                if (entry.Kind == SuperRombadilLibraryEntryKind.Rom)
                    romCount++;

                var badgeColor = entry.Kind == SuperRombadilLibraryEntryKind.Folder
                    ? SuperRombadilTheme.SkyBright
                    : SuperRombadilTheme.CrimsonText;
                var row = MountRow(entry.Name, entry.Badge, badgeColor, () =>
                {
                    if (entry.Kind == SuperRombadilLibraryEntryKind.Folder)
                    {
                        nav.OpenLibrarySubfolder(entry.FullPath);
                        pendingFocus = true;
                        container.RefreshCountFV = 1;
                    }
                    else session.TryLaunchRomPath(entry.FullPath);
                });
                mounted.Add(row);

                if (exited != null && string.Equals(entry.FullPath, exited, StringComparison.OrdinalIgnoreCase))
                    matchedExited = row;

                if (first == default || (first == mounted[0] && canStepUp && entries.Count > 0 && i == 0))
                    first = row;
            }

            if (matchedExited != default)
                first = matchedExited;

            status = romCount > 0 ? $"{crumb}  ·  {SuperRombadilLibraryFs.FormatRomCount(romCount)}" : crumb;

            if (entries.Count == 0)
                MountNotice("No ROMs in this folder.");

            return first;
        }

        void MountNotice(string message)
        {
            Node(content, out var note)
                .Mutate(s.MetaText)
                .SizeWeightTypeV(SizeWeightType.Self)
                .SizeRelativeV((1, 0))
                .SizeV((0, 64f))
                .FontSizeV(SuperRombadilTheme.BodyTextSize)
                .TextAlignmentV(Alignment.Center)
                .TextV(message);
            mounted.Add(note);
        }

        EntMut MountRow(string label, string badge, Vec4 badgeColor, Action onClick)
        {
            Node(content, out var row)
                .SizeWeightTypeV(SizeWeightType.Self)
                .SizeRelativeV((1, 0))
                .SizeV((0, 52f))
                .PaddingV((30f, 0, 16f, 0))
                .InnerLayoutV(InnerLayout.HorizontalList)
                .InnerSizingV(InnerSizing.HorizontalWeight)
                .InnerSpacingV(12f)
                .IsSelectableV(true)
                .IsFocusableV(true)
                .CursorF(() => CursorShape.Hand)
                .ColorF(() => SuperRombadilDraw.RowFill(row, row.IsFocusedR))
                .OnDrawF(() => draw.DrawOptionRowChrome(row, row.IsFocusedR))
                .OnClickF(onClick)
                .OnUpdateF(() =>
                {
                    if (isVisible() && ui.Focus.IsKeyboardFocused(row))
                        scroll.EnsureFocusedVisible(row);
                });
            {
                Node(row)
                    .Mutate(s.BoldBodyText)
                    .SizeWeightV(1f)
                    .SizeRelativeV((0, 1))
                    .FontSizeV(SuperRombadilTheme.ButtonTextSize)
                    .TextV(label);

                if (badge.Length > 0)
                {
                    Node(row)
                        .Mutate(s.SectionHeader)
                        .SizeRelativeV((0, 1))
                        .SizeV((0, 0))
                        .TextColorV(badgeColor)
                        .TextV(badge);
                }
            }

            return row;
        }
    }
}
