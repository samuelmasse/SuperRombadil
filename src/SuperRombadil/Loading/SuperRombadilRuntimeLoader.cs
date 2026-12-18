namespace SuperRombadil;

[SuperRombadilLoader]
public class SuperRombadilRuntimeLoader(SuperRombadilAudio audio, SuperRombadilBatterySave batterySave)
{
    public void Run()
    {
        batterySave.Load();
        audio.Start();
    }
}
