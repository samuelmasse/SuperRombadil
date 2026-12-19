namespace SuperRombadil;

/// <summary>Floating top-center couch-readable status toast pill for quick-save, speed, volume, and errors.</summary>
[Root]
public class SuperRombadilOsdMenu(SuperRombadilStyle s, SuperRombadilOsd osd)
{
    public void Create(EntMut root)
    {
        Node(root)
            .Mutate(n => s.OsdPill(n, osd))
            .IsDisabledF(() => !osd.HasToast)
            .TextF(() => osd.ToastMessage);
    }
}
