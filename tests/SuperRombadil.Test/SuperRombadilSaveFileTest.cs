namespace SuperRombadil;

[TestClass]
public class SuperRombadilSaveFileTest
{
    [TestMethod]
    public void WriteAndLoadPersistsBatterySramAtomically()
    {
        string root = Path.Combine(Path.GetTempPath(), "SuperRombadilSaveTest-" + Guid.NewGuid().ToString("N"));
        var rom = new SuperRombadilRom([0x01, 0x02, 0x03, 0x04], null);
        var saveFile = new SuperRombadilSaveFile(rom, root);

        Assert.IsNull(saveFile.Load(2048));

        byte[] sram = new byte[2048];
        sram[0] = 0x5A;
        sram[2047] = 0xA5;
        saveFile.Write(sram);

        byte[]? reloaded = saveFile.Load(2048);
        Assert.IsNotNull(reloaded);
        CollectionAssert.AreEqual(sram, reloaded);

        Directory.Delete(root, recursive: true);
    }
}
