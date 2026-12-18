namespace SuperRombadil;

[SuperRombadilLoader]
public class SuperRombadilWindowLoader(RootScreen screen, SuperRombadilWindowOptions options)
{
    private const float NtscPixelAspect = 8f / 7f;

    public void Run()
    {
        if (options.ApplyDefaultSize)
        {
            float correctedPixelWidth = SnesPpu.ScreenWidth * NtscPixelAspect;
            var monitorSize = screen.MonitorSize;
            float scale = MathF.Min(
                monitorSize.X * 4 / 5 / correctedPixelWidth,
                monitorSize.Y * 4 / 5 / (float)SnesPpu.ScreenHeight);

            screen.Size = ((uint)Math.Round(correctedPixelWidth * scale), (uint)Math.Round(SnesPpu.ScreenHeight * scale));
        }

        screen.IsVisible = true;
    }
}
