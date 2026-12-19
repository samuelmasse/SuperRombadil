namespace SuperRombadil;

/// <summary>Midnight Cobalt, Super Crimson, and Ice Sky style recipes backed by <see cref="SuperRombadilDraw"/>.</summary>
[Root]
public class SuperRombadilStyle(RootBlendUi bl, SuperRombadilDraw draw)
{
    public void FullBackdrop(EntMut node) => node.Mutate()
        .SizeRelativeV((1, 1))
        .ColorV(SuperRombadilTheme.VoidBg)
        .InnerLayoutV(InnerLayout.Board)
        .InnerAlignmentSnapV(1f)
        .IsSelectableV(true)
        .IsSilentFocusableV(true);

    public void PauseBackdrop(EntMut node) => node.Mutate()
        .SizeRelativeV((1, 1))
        .ColorV(SuperRombadilTheme.PauseScrim)
        .InnerLayoutV(InnerLayout.Board)
        .InnerAlignmentSnapV(1f)
        .IsSelectableV(true)
        .IsSilentFocusableV(true);

    public void Panel(EntMut node) => node.Mutate()
        .AlignmentV(Alignment.Center)
        .AlignmentSnapV(1f)
        .InnerAlignmentSnapV(1f)
        .InnerLayoutV(InnerLayout.VerticalList)
        .InnerSizingV(InnerSizing.VerticalWeight)
        .InnerSpacingV(12f)
        .PaddingV((30f, 28f, 30f, 24f))
        .ColorV(SuperRombadilTheme.PanelBg)
        .IsSelectableV(true)
        .IsSilentFocusableV(true)
        .OnDrawF(() => draw.DrawPanelChrome(node));

    public void Title(EntMut node) => node.Mutate()
        .Mutate(bl.S.EmphasisText)
        .SizeWeightTypeV(SizeWeightType.Self)
        .SizeRelativeV((0, 0))
        .SizeTextRelativeV((1, 0))
        .SizeV((0, 34f))
        .FontSizeV(SuperRombadilTheme.TitleSize)
        .TextAlignmentV(Alignment.Left | Alignment.Vertical)
        .TextColorV(SuperRombadilTheme.CrimsonText)
        .TextShadowOffsetV((2, 2))
        .TextShadowColorV(SuperRombadilTheme.TextShadow);

    public void Heading(EntMut node) => node.Mutate()
        .Mutate(bl.S.EmphasisText)
        .SizeWeightTypeV(SizeWeightType.Self)
        .SizeRelativeV((0, 0))
        .SizeTextRelativeV((1, 0))
        .SizeV((0, 32f))
        .FontSizeV(SuperRombadilTheme.HeadingSize)
        .TextAlignmentV(Alignment.Left | Alignment.Vertical)
        .TextColorV(SuperRombadilTheme.CrimsonText)
        .TextShadowOffsetV((2, 2))
        .TextShadowColorV(SuperRombadilTheme.TextShadow);

    public void SectionHeader(EntMut node) => node.Mutate()
        .Mutate(bl.S.EmphasisText)
        .SizeWeightTypeV(SizeWeightType.Self)
        .SizeRelativeV((0, 0))
        .SizeTextRelativeV((1, 0))
        .SizeV((0, 22f))
        .FontSizeV(SuperRombadilTheme.SectionTextSize)
        .TextAlignmentV(Alignment.Left | Alignment.Vertical)
        .TextColorV(SuperRombadilTheme.SkyBright);

    public void BodyText(EntMut node) => node.Mutate()
        .Mutate(bl.S.Text)
        .FontSizeV(SuperRombadilTheme.BodyTextSize)
        .TextAlignmentV(Alignment.Left | Alignment.Vertical)
        .TextColorV(SuperRombadilTheme.TextPrimary);

    public void BoldBodyText(EntMut node) => node.Mutate()
        .Mutate(bl.S.EmphasisText)
        .FontSizeV(SuperRombadilTheme.BodyTextSize)
        .TextAlignmentV(Alignment.Left | Alignment.Vertical)
        .TextColorV(SuperRombadilTheme.TextPrimary)
        .TextShadowOffsetV((1, 1))
        .TextShadowColorV(SuperRombadilTheme.TextShadow);

    public void MetaText(EntMut node) => node.Mutate()
        .Mutate(bl.S.Text)
        .FontSizeV(SuperRombadilTheme.MetaTextSize)
        .TextAlignmentV(Alignment.Left | Alignment.Vertical)
        .TextColorV(SuperRombadilTheme.TextSecondary);

    public void Divider(EntMut node) => node.Mutate()
        .SizeWeightTypeV(SizeWeightType.Self)
        .SizeRelativeV((1, 0))
        .SizeV((0, 2f))
        .OnDrawF(() => draw.DrawDivider(node));

    public void PrimaryButton(EntMut node) => ConfigureButton(node, true, NeverActive, false, SuperRombadilTheme.ButtonHeight, 30f);

    public void Button(EntMut node) => ConfigureButton(node, false, NeverActive, false, SuperRombadilTheme.ButtonHeight, 26f);

    public void CompactButton(EntMut node) => ConfigureButton(node, false, NeverActive, false, SuperRombadilTheme.CompactButtonHeight, 20f);

    public void PillButton(EntMut node, Func<bool> active, bool gamepadTint) =>
        ConfigureButton(node, false, active, gamepadTint, 34f, 12f);

    public void FullWidthButton(EntMut node, bool primary)
    {
        ConfigureButton(node, primary, NeverActive, false, SuperRombadilTheme.ButtonHeight, 24f);
        node.Mutate()
            .SizeRelativeV((1, 0))
            .SizeTextRelativeV((0, 0));
    }

    public void Tab(EntMut node, Func<bool> active) => node.Mutate()
        .Mutate(bl.S.EmphasisText)
        .SizeWeightTypeV(SizeWeightType.Self)
        .SizeRelativeV((0, 0))
        .SizeTextRelativeV((1, 0))
        .SizeV((0, SuperRombadilTheme.TabHeight))
        .FontSizeV(SuperRombadilTheme.PillTextSize)
        .TextPaddingV((16f, 0, 16f, 0))
        .TextAlignmentV(Alignment.Center)
        .ColorF(() => active() ? SuperRombadilTheme.SkyFocus
            : (node.IsHoveredR || node.IsFocusedR ? SuperRombadilTheme.SurfaceHover : SuperRombadilTheme.PanelWell))
        .TextColorF(() => active() ? SuperRombadilTheme.CrimsonActiveText
            : (node.IsFocusedR || node.IsHoveredR ? SuperRombadilTheme.TextPrimary : SuperRombadilTheme.TextSecondary))
        .TextShadowOffsetV((1, 1))
        .TextShadowColorV(SuperRombadilTheme.TextShadow)
        .IsSelectableV(true)
        .IsFocusableV(true)
        .CursorF(() => CursorShape.Hand)
        .OnDrawF(() => draw.DrawTabChrome(node, active(), node.IsFocusedR));

    public void LegendBar(EntMut node) => node.Mutate()
        .Mutate(bl.S.Text)
        .SizeWeightTypeV(SizeWeightType.Self)
        .SizeRelativeV((1, 0))
        .SizeV((0, 24f))
        .FontSizeV(SuperRombadilTheme.MetaTextSize)
        .TextAlignmentV(Alignment.Center)
        .TextColorV(SuperRombadilTheme.TextMuted);

    public void ErrorBanner(EntMut node) => node.Mutate()
        .SizeWeightTypeV(SizeWeightType.Self)
        .SizeRelativeV((1, 0))
        .SizeV((0, 46f))
        .PaddingV((18f, 6f, 10f, 6f))
        .ColorV(SuperRombadilTheme.ErrorBg)
        .InnerLayoutV(InnerLayout.HorizontalList)
        .InnerSizingV(InnerSizing.HorizontalWeight)
        .InnerSpacingV(12f)
        .OnDrawF(() => draw.DrawErrorChrome(node));

    public void OsdPill(EntMut node, SuperRombadilOsd osd) => node.Mutate()
        .Mutate(bl.S.EmphasisText)
        .IsFloatingV(true)
        .AlignmentV(Alignment.Top | Alignment.Horizontal)
        .OffsetV((0, 8f))
        .SizeRelativeV((0, 0))
        .SizeTextRelativeV((1, 0))
        .SizeV((0, 44f))
        .FontSizeV(SuperRombadilTheme.BodyTextSize)
        .TextAlignmentV(Alignment.Center)
        .TextPaddingV((22f, 0, 18f, 0))
        .ColorF(() => osd.ToastKind == SuperRombadilOsdKind.Error ? SuperRombadilTheme.ErrorBg : SuperRombadilTheme.OsdBg)
        .TextColorV(SuperRombadilTheme.TextPrimary)
        .TextShadowOffsetV((1, 1))
        .TextShadowColorV(SuperRombadilTheme.TextShadow)
        .OnDrawF(() => draw.DrawOsdChrome(node, osd.ToastKind));

    private void ConfigureButton(EntMut node, bool primary, Func<bool> active, bool gamepadTint, float height, float padX)
    {
        node.Mutate()
            .Mutate(bl.S.EmphasisText)
            .SizeWeightTypeV(SizeWeightType.Self)
            .SizeRelativeV((0, 0))
            .SizeTextRelativeV((1, 0))
            .SizeV((0, height))
            .FontSizeV(height >= SuperRombadilTheme.ButtonHeight ? SuperRombadilTheme.ButtonTextSize : SuperRombadilTheme.PillTextSize)
            .TextPaddingV((padX, 0, padX, 0))
            .TextAlignmentV(Alignment.Center)
            .ColorF(() => SuperRombadilDraw.ButtonFill(node, primary, active(), node.IsFocusedR, gamepadTint))
            .TextColorF(() => primary ? SuperRombadilTheme.TextOnCrimson
                : gamepadTint ? SuperRombadilTheme.TextGamepad
                    : (active() ? SuperRombadilTheme.CrimsonActiveText
                        : (node.IsFocusedR || node.IsHoveredR ? SuperRombadilTheme.TextPrimary : SuperRombadilTheme.TextSecondary)))
            .TextShadowOffsetV((1, 1))
            .TextShadowColorV(SuperRombadilTheme.TextShadow)
            .IsSelectableV(true)
            .IsFocusableV(true)
            .CursorF(() => CursorShape.Hand)
            .OnDrawF(() => draw.DrawButtonChrome(node, primary, active(), node.IsFocusedR, gamepadTint));
    }

    private static bool NeverActive() => false;
}
