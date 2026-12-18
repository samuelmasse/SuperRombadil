namespace SuperRombadil;

[Root]
public class RootSuperRombadilState(RootBackbuffer backbuffer, RootScreen screen) : State
{
    public override void Load() => screen.IsVisible = true;

    public override void Render() => backbuffer.Clear();
}
