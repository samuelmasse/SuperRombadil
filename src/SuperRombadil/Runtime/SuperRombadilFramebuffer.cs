namespace SuperRombadil;

[SuperRombadil]
public class SuperRombadilFramebuffer
{
    private readonly byte[] pixels = new byte[SnesPpu.ScreenWidth * SnesPpu.ScreenHeight * 4];

    public byte[] Pixels => pixels;
}
