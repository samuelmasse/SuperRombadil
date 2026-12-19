namespace SuperRombadil;

/// <summary>Retro 16-bit pixel-bevel border, crimson RPG frame, pointer cursor, and block-meter renderer.</summary>
[Root]
public class SuperRombadilDraw(RootSprites sprites)
{
    public void DrawPanelChrome(EntMut node)
    {
        var x = MathF.Round(node.PositionR.X);
        var y = MathF.Round(node.PositionR.Y);
        var w = MathF.Round(node.SizeR.X);
        var h = MathF.Round(node.SizeR.Y);

        if (w < 32f || h < 32f)
            return;

        var b = sprites.Batch;

        // Hard retro drop shadow to bottom-right.
        b.Draw((x + w, y + 6f), (6f, h), SuperRombadilTheme.DropShadow);
        b.Draw((x + 6f, y + h), (w, 6f), SuperRombadilTheme.DropShadow);

        // Stepped-corner Super Crimson border (#F5384B) with coral top bevel & deep ruby bottom shade.
        b.Draw((x + 3f, y), (w - 6f, 3f), SuperRombadilTheme.Crimson);
        b.Draw((x + 3f, y), (w - 6f, 1f), SuperRombadilTheme.CrimsonBright);
        b.Draw((x + 3f, y + h - 3f), (w - 6f, 3f), SuperRombadilTheme.Crimson);
        b.Draw((x + 3f, y + h - 1f), (w - 6f, 1f), SuperRombadilTheme.CrimsonShade);
        b.Draw((x, y + 3f), (3f, h - 6f), SuperRombadilTheme.Crimson);
        b.Draw((x, y + 3f), (1f, h - 6f), SuperRombadilTheme.CrimsonBright);
        b.Draw((x + w - 3f, y + 3f), (3f, h - 6f), SuperRombadilTheme.Crimson);
        b.Draw((x + w - 1f, y + 3f), (1f, h - 6f), SuperRombadilTheme.CrimsonShade);

        // Matching Crimson corner steps + inner rule + Ice Sky corner rivets.
        DrawCornerStep(b, x, y, w, h, SuperRombadilTheme.Crimson);
        Stroke(b, x + 5f, y + 5f, w - 10f, h - 10f, 1f, SuperRombadilTheme.PanelInnerLine);
        DrawCornerGem(b, x + 8f, y + 8f);
        DrawCornerGem(b, x + w - 12f, y + 8f);
        DrawCornerGem(b, x + 8f, y + h - 12f);
        DrawCornerGem(b, x + w - 12f, y + h - 12f);
    }

    public void DrawButtonChrome(EntMut node, bool primary, bool active, bool focused, bool gamepadTint)
    {
        var x = MathF.Round(node.PositionR.X);
        var y = MathF.Round(node.PositionR.Y);
        var w = MathF.Round(node.SizeR.X);
        var h = MathF.Round(node.SizeR.Y);

        if (w < 8f || h < 8f)
            return;

        var b = sprites.Batch;
        var pressed = node.IsPressedR;

        Vec4 hi = primary ? SuperRombadilTheme.CrimsonBright
            : (active || focused || gamepadTint ? SuperRombadilTheme.SkyBright : SuperRombadilTheme.SurfaceHighlight);
        Vec4 lo = primary ? SuperRombadilTheme.CrimsonShade
            : (active || focused || gamepadTint ? SuperRombadilTheme.SkyDeep : SuperRombadilTheme.SurfaceShadow);

        if (pressed)
            (hi, lo) = (lo, hi);

        b.Draw((x + 2f, y + 2f), (w - 4f, 2f), hi);
        b.Draw((x + 2f, y + h - 4f), (w - 4f, 2f), lo);

        Vec4 border = focused
            ? (primary ? SuperRombadilTheme.TextPrimary : SuperRombadilTheme.Crimson)
            : primary
                ? SuperRombadilTheme.CrimsonBright
                : active
                    ? SuperRombadilTheme.SkyBright
                    : gamepadTint
                        ? SuperRombadilTheme.GamepadPillBorder
                        : (node.IsHoveredR ? SuperRombadilTheme.SurfaceHoverBorder : SuperRombadilTheme.SurfaceBorder);

        Stroke(b, x, y, w, h, focused ? 3f : 2f, border);

        if (focused && h >= 40f && w >= 140f)
            DrawPixelArrow(b, x + 14f, MathF.Round(y + h * 0.5f), primary ? SuperRombadilTheme.TextOnCrimson : SuperRombadilTheme.Crimson);
    }

    public void DrawOptionRowChrome(EntMut node, bool focused)
    {
        var x = MathF.Round(node.PositionR.X);
        var y = MathF.Round(node.PositionR.Y);
        var w = MathF.Round(node.SizeR.X);
        var h = MathF.Round(node.SizeR.Y);

        if (w < 16f || h < 16f)
            return;

        var b = sprites.Batch;
        var border = focused
            ? SuperRombadilTheme.Crimson
            : (node.IsHoveredR ? SuperRombadilTheme.SurfaceHoverBorder : SuperRombadilTheme.PanelInnerLine);

        Stroke(b, x, y, w, h, focused ? 3f : 2f, border);

        if (focused)
            DrawPixelArrow(b, x + 12f, MathF.Round(y + h * 0.5f), SuperRombadilTheme.Crimson);
    }

    public void DrawTabChrome(EntMut node, bool active, bool focused)
    {
        var x = MathF.Round(node.PositionR.X);
        var y = MathF.Round(node.PositionR.Y);
        var w = MathF.Round(node.SizeR.X);
        var h = MathF.Round(node.SizeR.Y);

        if (w < 8f || h < 8f)
            return;

        var b = sprites.Batch;
        var border = focused
            ? SuperRombadilTheme.Crimson
            : (active ? SuperRombadilTheme.SkyBright : SuperRombadilTheme.SurfaceBorder);

        Stroke(b, x, y, w, h, focused ? 3f : 2f, border);

        if (active)
            b.Draw((x + 3f, y + h - 5f), (w - 6f, 3f), SuperRombadilTheme.Crimson);
    }

    public void DrawVolumeBar(EntMut node, float ratio, bool muted)
    {
        var x = MathF.Round(node.PositionR.X);
        var y = MathF.Round(node.PositionR.Y);
        var w = MathF.Round(node.SizeR.X);
        var h = MathF.Round(node.SizeR.Y);

        if (w < 24f || h < 8f)
            return;

        const int blocks = 12;
        const float gap = 3f;
        var b = sprites.Batch;
        b.Draw((x, y), (w, h), SuperRombadilTheme.PanelWell);
        Stroke(b, x, y, w, h, 2f, SuperRombadilTheme.SurfaceBorder);

        var innerW = w - 8f;
        var blockW = MathF.Floor((innerW - gap * (blocks - 1)) / blocks);
        var litBlocks = (int)MathF.Round(Math.Clamp(ratio, 0f, 1f) * blocks);

        for (var i = 0; i < blocks; i++)
        {
            var bx = x + 4f + i * (blockW + gap);
            Vec4 col;

            if (i >= litBlocks)
                col = SuperRombadilTheme.Surface;
            else if (muted)
                col = SuperRombadilTheme.TextMuted;
            else if (i >= 9)
                col = SuperRombadilTheme.Crimson;
            else if (i >= 5)
                col = SuperRombadilTheme.SkyBright;
            else col = SuperRombadilTheme.Sky;

            b.Draw((bx, y + 4f), (blockW, h - 8f), col);
        }
    }

    public void DrawDivider(EntMut node)
    {
        var x = MathF.Round(node.PositionR.X);
        var y = MathF.Round(node.PositionR.Y + node.SizeR.Y * 0.5f);
        var w = MathF.Round(node.SizeR.X);

        if (w > 4f)
            sprites.Batch.Draw((x, y), (w, 2f), SuperRombadilTheme.DividerLine);
    }

    public void DrawErrorChrome(EntMut node)
    {
        var x = MathF.Round(node.PositionR.X);
        var y = MathF.Round(node.PositionR.Y);
        var w = MathF.Round(node.SizeR.X);
        var h = MathF.Round(node.SizeR.Y);

        if (w < 16f || h < 16f)
            return;

        var b = sprites.Batch;
        Stroke(b, x, y, w, h, 2f, SuperRombadilTheme.ErrorBorder);
        b.Draw((x + 2f, y + 2f), (5f, h - 4f), SuperRombadilTheme.ErrorStripe);
    }

    public void DrawOsdChrome(EntMut node, SuperRombadilOsdKind kind)
    {
        var x = MathF.Round(node.PositionR.X);
        var y = MathF.Round(node.PositionR.Y);
        var w = MathF.Round(node.SizeR.X);
        var h = MathF.Round(node.SizeR.Y);

        if (w < 16f || h < 16f)
            return;

        var b = sprites.Batch;
        var stripe = kind switch
        {
            SuperRombadilOsdKind.Error => SuperRombadilTheme.ErrorStripe,
            SuperRombadilOsdKind.Warning => SuperRombadilTheme.WarningStripe,
            _ => SuperRombadilTheme.SkyBright,
        };
        var border = kind == SuperRombadilOsdKind.Error ? SuperRombadilTheme.ErrorBorder : SuperRombadilTheme.Crimson;

        b.Draw((x + w, y + 4f), (4f, h), SuperRombadilTheme.DropShadow);
        b.Draw((x + 4f, y + h), (w, 4f), SuperRombadilTheme.DropShadow);
        Stroke(b, x, y, w, h, 2f, border);
        b.Draw((x + 2f, y + 2f), (5f, h - 4f), stripe);
    }

    public static Vec4 ButtonFill(EntMut node, bool primary, bool active, bool focused, bool gamepadTint)
    {
        if (primary)
            return node.IsPressedR ? SuperRombadilTheme.CrimsonPressed
                : (node.IsHoveredR || focused ? SuperRombadilTheme.CrimsonHover : SuperRombadilTheme.CrimsonFill);

        if (active)
            return node.IsHoveredR || focused ? SuperRombadilTheme.SkyHover : SuperRombadilTheme.SkyFocus;

        if (gamepadTint)
            return node.IsHoveredR || focused ? SuperRombadilTheme.GamepadPillHover : SuperRombadilTheme.GamepadPillBg;

        return node.IsPressedR ? SuperRombadilTheme.SurfacePressed
            : (focused ? SuperRombadilTheme.SkyFocus
                : (node.IsHoveredR ? SuperRombadilTheme.SurfaceHover : SuperRombadilTheme.Surface));
    }

    public static Vec4 RowFill(EntMut node, bool focused) =>
        focused ? SuperRombadilTheme.SkyFocus : (node.IsHoveredR ? SuperRombadilTheme.SurfaceHover : SuperRombadilTheme.Surface);

    public static void Stroke(SpriteBatchWriter batch, float x, float y, float w, float h, float thickness, Vec4 color)
    {
        batch.Draw((x, y), (w, thickness), color);
        batch.Draw((x, y + h - thickness), (w, thickness), color);
        batch.Draw((x, y), (thickness, h), color);
        batch.Draw((x + w - thickness, y), (thickness, h), color);
    }

    private static void DrawCornerStep(SpriteBatchWriter b, float x, float y, float w, float h, Vec4 color)
    {
        b.Draw((x + 2f, y + 2f), (3f, 3f), color);
        b.Draw((x + w - 5f, y + 2f), (3f, 3f), color);
        b.Draw((x + 2f, y + h - 5f), (3f, 3f), color);
        b.Draw((x + w - 5f, y + h - 5f), (3f, 3f), color);
    }

    private static void DrawCornerGem(SpriteBatchWriter b, float x, float y)
    {
        b.Draw((x, y), (4f, 4f), SuperRombadilTheme.SkyBright);
        b.Draw((x + 1f, y + 1f), (2f, 2f), SuperRombadilTheme.CrimsonBright);
    }

    private static void DrawPixelArrow(SpriteBatchWriter b, float x, float cy, Vec4 color)
    {
        b.Draw((x, cy - 6f), (2f, 12f), color);
        b.Draw((x + 2f, cy - 4f), (2f, 8f), color);
        b.Draw((x + 4f, cy - 2f), (2f, 4f), color);
        b.Draw((x + 6f, cy - 1f), (2f, 2f), color);
    }
}
