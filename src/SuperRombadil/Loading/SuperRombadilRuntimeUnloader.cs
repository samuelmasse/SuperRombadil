namespace SuperRombadil;

[SuperRombadilLoader]
public class SuperRombadilRuntimeUnloader(
    SuperRombadilAudio audio,
    SuperRombadilBatterySave batterySave,
    SuperRombadilGl gl)
{
    public void Run()
    {
        batterySave.Close();
        audio.Dispose();
        gl.Dispose();
    }
}
