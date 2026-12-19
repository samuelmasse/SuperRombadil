namespace SuperRombadil;

[SuperRombadilLoader]
public class SuperRombadilRuntimeLoader(
    SuperRombadilAudio audio,
    SuperRombadilBatterySave batterySave,
    SuperRombadilSettings settings)
{
    public void Run()
    {
        audio.SetOutputGain(settings.EffectiveAudioGain);
        batterySave.Load();
        audio.Start();
    }
}
