namespace SuperRombadil;

/// <summary>Double-buffered nearest-filtered SNES framebuffer texture backed by the active graphics API.</summary>
[SuperRombadil]
public class SuperRombadilScreenTexture(IGraphics2DBackend graphics) : IDisposable
{
    private readonly Texture2D[] textures = [CreateTexture(graphics), CreateTexture(graphics)];
    private int index;

    public Texture2D Texture => textures[index];

    public void Upload(ReadOnlySpan<byte> pixels)
    {
        index ^= 1;
        textures[index].SetPixels(pixels);
    }

    public void Dispose()
    {
        for (var i = 0; i < textures.Length; i++)
            textures[i].Dispose();
    }

    private static Texture2D CreateTexture(IGraphics2DBackend graphics) => new(graphics, (SnesPpu.ScreenWidth, SnesPpu.ScreenHeight))
    {
        MinFilter = TextureFilter.Nearest,
        MagFilter = TextureFilter.Nearest,
        WrapS = TextureWrap.ClampToEdge,
        WrapT = TextureWrap.ClampToEdge,
    };
}
