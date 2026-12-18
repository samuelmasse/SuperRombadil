namespace SuperRombadil;

[SuperRombadil]
public class SuperRombadilScreenTexture(SuperRombadilGl gl)
{
    private readonly Texture2D texture = new(new OpenGLTextureBackend(gl, (SnesPpu.ScreenWidth, SnesPpu.ScreenHeight)))
    {
        MinFilter = TextureFilter.Nearest,
        MagFilter = TextureFilter.Nearest,
        WrapS = TextureWrap.ClampToEdge,
        WrapT = TextureWrap.ClampToEdge,
    };

    public Texture2D Texture => texture;

    public void Upload(ReadOnlySpan<byte> pixels) => texture.SetPixels(pixels);
}
