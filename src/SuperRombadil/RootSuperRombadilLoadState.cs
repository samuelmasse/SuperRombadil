namespace SuperRombadil;

[Root]
public class RootSuperRombadilLoadState(
    RootState state,
    RootScope root,
    RootScreen screen,
    RootFileDialogs dialogs,
    SuperRombadilStartupRom startupRom) : State
{
    public override void Load()
    {
        byte[]? bytes = startupRom.Bytes;

        if (bytes == null)
        {
            string? selected = dialogs.OpenFile([new("SNES ROM", "sfc,smc")]);

            if (selected == null || !File.Exists(selected))
            {
                screen.Close();
                return;
            }

            bytes = File.ReadAllBytes(selected);
        }

        root.Scope<SuperRombadilScope>()
            .With(new SuperRombadilRom(bytes))
            .Run(x => x.Scope<SuperRombadilLoaderScope>()
                .Run(l => l.Get<SuperRombadilWindowLoader>().Run())
                .Run(l => l.Get<SuperRombadilRuntimeLoader>().Run()))
            .Run(x => state.Current = x.New<SuperRombadilRunState>());
    }
}
