namespace SuperRombadil;

[TestClass]
public class SuperRombadilSaveFileTest
{
    private string root = null!;
    private SuperRombadilRom rom = null!;

    [TestInitialize]
    public void Initialize()
    {
        root = Path.Combine(Path.GetTempPath(), "SuperRombadil.Test", Guid.NewGuid().ToString("N"));
        rom = SuperRombadilRom.FromBytes("Test", null, [1, 2, 3, 4], default);
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (Directory.Exists(root))
            Directory.Delete(root, recursive: true);
    }

    [TestMethod]
    public void DefaultRootIsDocumentsMyGamesSuperRombadilSaves()
    {
        var rootPath = SuperRombadilSaveFile.DefaultRoot();
        Assert.IsTrue(Path.IsPathRooted(rootPath));
        Assert.EndsWith(Path.Combine("My Games", "SuperRombadil", "Saves"), rootPath);
    }

    [TestMethod]
    public void MissingSaveReturnsNullWithoutCreatingDirectory()
    {
        var file = new SuperRombadilSaveFile(rom, root);

        Assert.IsNull(file.Load(4));
        Assert.IsFalse(Directory.Exists(root));
    }

    [TestMethod]
    public void WriteReplacesSaveForSameRomContent()
    {
        var file = new SuperRombadilSaveFile(rom, root);
        file.Write([1, 1]);
        file.Write([2, 2]);

        var sameRom = new SuperRombadilSaveFile(SuperRombadilRom.FromBytes("Test", null, [1, 2, 3, 4], default), root);

        CollectionAssert.AreEqual(new byte[] { 2, 2 }, sameRom.Load(2));
        Assert.AreEqual(1, Directory.GetFiles(root, "*.sav").Length);
        Assert.AreEqual(0, Directory.GetFiles(root, "*.tmp").Length);
    }

    [TestMethod]
    public void LoadRejectsUnexpectedLength()
    {
        var file = new SuperRombadilSaveFile(rom, root);
        file.Write([1]);

        Assert.ThrowsExactly<InvalidDataException>(() => file.Load(2));
    }
}
