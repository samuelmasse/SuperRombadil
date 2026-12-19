namespace SuperRombadil;

/// <summary>Midnight Cobalt, Super Crimson, and Ice Sky palette derived from Icon.png and 10-foot metrics.</summary>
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

    // Deep Midnight Cobalt (derived from Icon.png #1D44B8 sky, softened for comfortable couch viewing).
    public static readonly Vec4 VoidBg = (0.031f, 0.055f, 0.125f, 1.00f);
    public static readonly Vec4 PauseScrim = (0.020f, 0.035f, 0.082f, 0.84f);
    public static readonly Vec4 BridgeScrim = (0.020f, 0.035f, 0.082f, 0.56f);
    public static readonly Vec4 DropShadow = (0.008f, 0.016f, 0.044f, 0.82f);

    public static readonly Vec4 PanelBg = (0.059f, 0.094f, 0.204f, 1.00f);
    public static readonly Vec4 PanelWell = (0.039f, 0.067f, 0.149f, 1.00f);
    public static readonly Vec4 PanelInnerLine = (0.149f, 0.247f, 0.478f, 1.00f);
    public static readonly Vec4 DividerLine = (0.169f, 0.275f, 0.522f, 1.00f);

    // Super Crimson (straight from Icon.png #F03245 frame & #FF8E99 feather highlight).
    public static readonly Vec4 Crimson = (0.961f, 0.220f, 0.294f, 1.00f);
    public static readonly Vec4 CrimsonBright = (1.000f, 0.490f, 0.541f, 1.00f);
    public static readonly Vec4 CrimsonText = (1.000f, 0.361f, 0.424f, 1.00f);
    public static readonly Vec4 CrimsonActiveText = (1.000f, 0.549f, 0.592f, 1.00f);
    public static readonly Vec4 CrimsonFill = (0.878f, 0.169f, 0.243f, 1.00f);
    public static readonly Vec4 CrimsonHover = (0.961f, 0.239f, 0.314f, 1.00f);
    public static readonly Vec4 CrimsonPressed = (0.722f, 0.118f, 0.180f, 1.00f);
    public static readonly Vec4 CrimsonShade = (0.459f, 0.071f, 0.114f, 1.00f);

    // Ice Sky (from Icon.png #68C6FF & #3E96E8 jacket).
    public static readonly Vec4 Sky = (0.275f, 0.643f, 0.961f, 1.00f);
    public static readonly Vec4 SkyBright = (0.447f, 0.776f, 1.000f, 1.00f);
    public static readonly Vec4 SkyDeep = (0.075f, 0.196f, 0.380f, 1.00f);
    public static readonly Vec4 SkyFocus = (0.094f, 0.243f, 0.471f, 1.00f);
    public static readonly Vec4 SkyHover = (0.125f, 0.306f, 0.580f, 1.00f);

    // Interactive Midnight Cobalt Surfaces.
    public static readonly Vec4 Surface = (0.090f, 0.145f, 0.302f, 1.00f);
    public static readonly Vec4 SurfaceHover = (0.122f, 0.196f, 0.400f, 1.00f);
    public static readonly Vec4 SurfacePressed = (0.063f, 0.102f, 0.220f, 1.00f);
    public static readonly Vec4 SurfaceHighlight = (0.192f, 0.314f, 0.569f, 1.00f);
    public static readonly Vec4 SurfaceShadow = (0.043f, 0.075f, 0.169f, 1.00f);
    public static readonly Vec4 SurfaceBorder = (0.231f, 0.369f, 0.659f, 1.00f);
    public static readonly Vec4 SurfaceHoverBorder = (0.349f, 0.518f, 0.871f, 1.00f);

    // Gamepad Pill (Ice Sky) vs Keyboard Pill (Midnight Cobalt).
    public static readonly Vec4 GamepadPillBg = (0.075f, 0.212f, 0.412f, 1.00f);
    public static readonly Vec4 GamepadPillHover = (0.102f, 0.282f, 0.541f, 1.00f);
    public static readonly Vec4 GamepadPillBorder = (0.361f, 0.722f, 1.000f, 1.00f);

    // High-contrast 10-foot typography.
    public static readonly Vec4 TextPrimary = (0.961f, 0.969f, 0.988f, 1.00f);
    public static readonly Vec4 TextSecondary = (0.722f, 0.800f, 0.910f, 1.00f);
    public static readonly Vec4 TextMuted = (0.467f, 0.557f, 0.722f, 1.00f);
    public static readonly Vec4 TextOnCrimson = (1.000f, 0.969f, 0.973f, 1.00f);
    public static readonly Vec4 TextGamepad = (0.784f, 0.918f, 1.000f, 1.00f);
    public static readonly Vec4 TextShadow = (0.015f, 0.025f, 0.062f, 0.92f);

    // Status & Error accents.
    public static readonly Vec4 ErrorBg = (0.320f, 0.055f, 0.105f, 0.98f);
    public static readonly Vec4 ErrorBorder = (1.000f, 0.420f, 0.340f, 1.00f);
    public static readonly Vec4 ErrorStripe = (1.000f, 0.470f, 0.388f, 1.00f);
    public static readonly Vec4 WarningStripe = (0.980f, 0.569f, 0.275f, 1.00f);
    public static readonly Vec4 OsdBg = (0.067f, 0.110f, 0.239f, 0.97f);
}
