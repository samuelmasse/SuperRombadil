namespace SuperRombadil;

/// <summary>Super Famicom Midnight Cobalt, Crimson, Gold, and Emerald palette derived from Icon.png and 10-foot metrics.</summary>
public static class SuperRombadilTheme
{
    public const float ButtonHeight = 46f;
    public const float CompactButtonHeight = 38f;
    public const float OptionRowHeight = 48f;
    public const float ControlRowHeight = 44f;
    public const float TabHeight = 38f;

    public const int TitleSize = 28;
    public const int HeadingSize = 24;
    public const int ButtonTextSize = 17;
    public const int BodyTextSize = 16;
    public const int PillTextSize = 15;
    public const int MetaTextSize = 14;
    public const int SectionTextSize = 14;

    // Deep Midnight Cobalt (evoking Icon.png #1E52E0 sky, softened for comfortable couch viewing).
    public static readonly Vec4 VoidBg = (0.031f, 0.051f, 0.125f, 1.00f);
    public static readonly Vec4 PauseScrim = (0.020f, 0.035f, 0.086f, 0.84f);
    public static readonly Vec4 BridgeScrim = (0.020f, 0.035f, 0.086f, 0.56f);
    public static readonly Vec4 DropShadow = (0.008f, 0.016f, 0.047f, 0.82f);

    public static readonly Vec4 PanelBg = (0.055f, 0.094f, 0.212f, 1.00f);
    public static readonly Vec4 PanelWell = (0.035f, 0.063f, 0.153f, 1.00f);
    public static readonly Vec4 PanelInnerLine = (0.155f, 0.285f, 0.545f, 1.00f);
    public static readonly Vec4 DividerLine = (0.175f, 0.310f, 0.575f, 1.00f);

    // Super Famicom Crimson (straight from Icon.png #E62E3D frame).
    public static readonly Vec4 Crimson = (0.902f, 0.180f, 0.239f, 1.00f);
    public static readonly Vec4 CrimsonBright = (1.000f, 0.435f, 0.482f, 1.00f);
    public static readonly Vec4 CrimsonFill = (0.855f, 0.165f, 0.230f, 1.00f);
    public static readonly Vec4 CrimsonHover = (0.955f, 0.245f, 0.310f, 1.00f);
    public static readonly Vec4 CrimsonPressed = (0.675f, 0.115f, 0.165f, 1.00f);
    public static readonly Vec4 CrimsonShade = (0.480f, 0.075f, 0.115f, 1.00f);

    // Super Gold (from Icon.png #FFCC1A corners and hat feather).
    public static readonly Vec4 Gold = (1.000f, 0.820f, 0.120f, 1.00f);
    public static readonly Vec4 GoldBright = (1.000f, 0.945f, 0.540f, 1.00f);
    public static readonly Vec4 GoldFill = (0.935f, 0.745f, 0.085f, 1.00f);
    public static readonly Vec4 GoldShade = (0.505f, 0.365f, 0.085f, 1.00f);

    // Super Emerald (from Icon.png emerald jacket).
    public static readonly Vec4 Emerald = (0.155f, 0.785f, 0.480f, 1.00f);
    public static readonly Vec4 EmeraldBright = (0.310f, 0.925f, 0.605f, 1.00f);
    public static readonly Vec4 EmeraldDeep = (0.065f, 0.280f, 0.215f, 1.00f);
    public static readonly Vec4 EmeraldFocus = (0.085f, 0.320f, 0.265f, 1.00f);
    public static readonly Vec4 EmeraldHover = (0.115f, 0.395f, 0.325f, 1.00f);

    // Interactive Midnight Cobalt Surfaces.
    public static readonly Vec4 Surface = (0.086f, 0.150f, 0.325f, 1.00f);
    public static readonly Vec4 SurfaceHover = (0.130f, 0.220f, 0.455f, 1.00f);
    public static readonly Vec4 SurfacePressed = (0.062f, 0.108f, 0.245f, 1.00f);
    public static readonly Vec4 SurfaceHighlight = (0.205f, 0.345f, 0.655f, 1.00f);
    public static readonly Vec4 SurfaceShadow = (0.039f, 0.071f, 0.169f, 1.00f);
    public static readonly Vec4 SurfaceBorder = (0.255f, 0.430f, 0.780f, 1.00f);
    public static readonly Vec4 SurfaceHoverBorder = (0.420f, 0.625f, 0.975f, 1.00f);

    // Gamepad Pill (Super Emerald) vs Keyboard Pill (Midnight Cobalt).
    public static readonly Vec4 GamepadPillBg = (0.070f, 0.255f, 0.215f, 1.00f);
    public static readonly Vec4 GamepadPillHover = (0.105f, 0.355f, 0.295f, 1.00f);
    public static readonly Vec4 GamepadPillBorder = (0.265f, 0.855f, 0.560f, 1.00f);

    // High-contrast 10-foot typography.
    public static readonly Vec4 TextPrimary = (0.985f, 0.975f, 0.935f, 1.00f);
    public static readonly Vec4 TextSecondary = (0.745f, 0.825f, 0.955f, 1.00f);
    public static readonly Vec4 TextMuted = (0.475f, 0.575f, 0.765f, 1.00f);
    public static readonly Vec4 TextOnCrimson = (1.000f, 0.980f, 0.940f, 1.00f);
    public static readonly Vec4 TextOnGold = (0.055f, 0.085f, 0.195f, 1.00f);
    public static readonly Vec4 TextGamepad = (0.690f, 0.985f, 0.825f, 1.00f);
    public static readonly Vec4 TextShadow = (0.015f, 0.025f, 0.068f, 0.92f);

    // Status & Error accents.
    public static readonly Vec4 ErrorBg = (0.355f, 0.075f, 0.125f, 0.98f);
    public static readonly Vec4 ErrorBorder = (0.975f, 0.340f, 0.390f, 1.00f);
    public static readonly Vec4 ErrorStripe = (1.000f, 0.390f, 0.435f, 1.00f);
    public static readonly Vec4 WarningStripe = (1.000f, 0.820f, 0.160f, 1.00f);
    public static readonly Vec4 OsdBg = (0.060f, 0.105f, 0.240f, 0.97f);
}
