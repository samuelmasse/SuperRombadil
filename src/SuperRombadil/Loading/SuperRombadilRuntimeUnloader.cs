namespace SuperRombadil;

[SuperRombadilLoader]
public class SuperRombadilRuntimeUnloader(
    SuperRombadilAudio audio,
    SuperRombadilBatterySave batterySave,
    SuperRombadilScreenTexture screenTexture)
{
    public void Run()
    {
        batterySave.Close();
        audio.Dispose();
        screenTexture.Dispose();
    }
}
