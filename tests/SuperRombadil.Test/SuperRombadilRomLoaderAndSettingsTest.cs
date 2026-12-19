using AlvorKit;
using System.IO.Compression;

namespace SuperRombadil;

[TestClass]
public class SuperRombadilRomLoaderAndSettingsTest
{
    private string tempDir = null!;

    [TestInitialize]
    public void Initialize()
    {
        tempDir = Path.Combine(Path.GetTempPath(), "SuperRombadil.Test", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (Directory.Exists(tempDir))
            Directory.Delete(tempDir, recursive: true);
    }

    [TestMethod]
    public void RomLoaderLoadsValidSfcSmcAndSingleEntryZipAndChecksDspFirmware()
    {
        var loader = new SuperRombadilRomLoader();
        byte[] validRom = CreateValidLoRom("SUPER TEST", 0x00);

        string sfcPath = Path.Combine(tempDir, "DemoGame.sfc");
        File.WriteAllBytes(sfcPath, validRom);
        Assert.IsTrue(loader.TryLoadFromPath(sfcPath, out var rom, out var err), err);
        Assert.AreEqual("DemoGame", rom.DisplayName);
        Assert.AreEqual(SnesMappingMode.LoRom, rom.Header.MappingMode);

        string zipPath = Path.Combine(tempDir, "Bundle.zip");
        CreateZip(zipPath, [("__MACOSX/._DemoGame.sfc", [1, 2, 3]), ("DemoGame.sfc", validRom)]);
        Assert.IsTrue(loader.TryLoadFromPath(zipPath, out var zipRom, out var zipErr), zipErr);
        Assert.AreEqual("DemoGame", zipRom.DisplayName);
        Assert.AreEqual(rom.Sha256Hex, zipRom.Sha256Hex);

        string emptyZip = Path.Combine(tempDir, "NoRom.zip");
        CreateZip(emptyZip, [("readme.txt", [65, 66])]);
        Assert.IsFalse(loader.TryLoadFromPath(emptyZip, out _, out var noSnesErr));
        Assert.Contains("no .sfc or .smc", noSnesErr);

        string multiZip = Path.Combine(tempDir, "Multi.zip");
        CreateZip(multiZip, [("A.sfc", validRom), ("B.smc", validRom)]);
        Assert.IsFalse(loader.TryLoadFromPath(multiZip, out _, out var multiErr));
        Assert.Contains("2 SNES ROM files", multiErr);

        string corruptZip = Path.Combine(tempDir, "Corrupt.zip");
        File.WriteAllBytes(corruptZip, [0x01, 0x02, 0x03, 0x04]);
        Assert.IsFalse(loader.TryLoadFromPath(corruptZip, out _, out var corruptErr));
        Assert.Contains("valid ZIP", corruptErr);

        // DSP-1B ROM without dsp1b.rom fails cleanly upfront.
        string dspPath = Path.Combine(tempDir, "Kart.sfc");
        File.WriteAllBytes(dspPath, CreateValidLoRom("SUPER MARIO KART", 0x05));
        Assert.IsFalse(loader.TryLoadFromPath(dspPath, out _, out var dspErr));
        Assert.Contains("dsp1b.rom", dspErr);

        File.WriteAllBytes(Path.Combine(tempDir, "dsp1b.rom"), new byte[8192]);
        Assert.IsTrue(loader.TryLoadFromPath(dspPath, out var dspRom, out var dspOkErr), dspOkErr);
        Assert.AreEqual(SnesChipType.Dsp1B, dspRom.Header.ChipType);
    }

    [TestMethod]
    public void SettingsPersistsAndReloadsAllPreferencesAndRecentRoms()
    {
        var paths = GameUserPaths.FromRoot(tempDir);
        var options = new SuperRombadilAppOptions(paths, PersistSettings: true, InitialRomPath: null, ApplyDefaultWindowSize: false);
        var settings = new SuperRombadilSettings(options);

        settings.MasterVolume = 65;
        settings.Muted = true;
        settings.OverscanCrop = true;
        settings.AspectMode = SuperRombadilAspectMode.Square;
        settings.IntegerScaling = true;
        settings.ActiveSaveSlot = 4;

        for (int i = 0; i < 12; i++)
            settings.RecordRecentRom(Path.Combine(tempDir, $"Game{i}.sfc"));

        var reloaded = new SuperRombadilSettings(options);
        Assert.AreEqual(65, reloaded.MasterVolume);
        Assert.IsTrue(reloaded.Muted);
        Assert.AreEqual(0f, reloaded.EffectiveAudioGain);
        Assert.IsTrue(reloaded.OverscanCrop);
        Assert.AreEqual(SuperRombadilAspectMode.Square, reloaded.AspectMode);
        Assert.IsTrue(reloaded.IntegerScaling);
        Assert.AreEqual(4, reloaded.ActiveSaveSlot);
        Assert.AreEqual(SuperRombadilSettings.MaxRecentRoms, reloaded.RecentRoms.Count);
        Assert.EndsWith("Game11.sfc", reloaded.RecentRoms[0]);
    }

    [TestMethod]
    public void StateStoreSavesLoadsDeletesAndReportsEmptySlots()
    {
        var paths = GameUserPaths.FromRoot(tempDir);
        var store = new SuperRombadilStateStore(new(paths, true, null, false));
        const string hash = "deadbeef";

        Assert.IsFalse(store.GetSlotInfo(hash, 1).Exists);
        Assert.IsFalse(store.TryLoadSlot(hash, 1, out _, out var emptyErr));
        Assert.Contains("empty", emptyErr);

        store.SaveSlot(hash, 2, [10, 20, 30]);
        var info = store.GetSlotInfo(hash, 2);
        Assert.IsTrue(info.Exists);
        Assert.IsNotNull(info.SavedLocalTime);
        Assert.IsTrue(store.TryLoadSlot(hash, 2, out var loaded, out _));
        CollectionAssert.AreEqual(new byte[] { 10, 20, 30 }, loaded);

        Assert.IsTrue(store.DeleteSlot(hash, 2));
        Assert.IsFalse(store.GetSlotInfo(hash, 2).Exists);
    }

    [TestMethod]
    public void LibraryFoldersPersistNavigateSubfoldersAndStepUpCleanly()
    {
        string sourceA = Path.Combine(tempDir, "SNES");
        string subHacks = Path.Combine(sourceA, "Hacks");
        string sourceB = Path.Combine(tempDir, "Homebrew");
        Directory.CreateDirectory(subHacks);
        Directory.CreateDirectory(sourceB);
        File.WriteAllBytes(Path.Combine(sourceA, "SMW.sfc"), CreateValidLoRom("SUPER MARIO WORLD", 0x02));
        File.WriteAllBytes(Path.Combine(sourceA, "Notes.txt"), [1, 2]);
        File.WriteAllBytes(Path.Combine(subHacks, "RomHack.zip"), [1, 2]);

        var paths = GameUserPaths.FromRoot(Path.Combine(tempDir, "cfg"));
        var options = new SuperRombadilAppOptions(paths, PersistSettings: true, InitialRomPath: null, ApplyDefaultWindowSize: false);
        var settings = new SuperRombadilSettings(options);

        Assert.IsTrue(settings.AddLibraryFolder(sourceA));
        Assert.IsFalse(settings.AddLibraryFolder(sourceA));
        Assert.IsTrue(settings.AddLibraryFolder(sourceB));

        var reloaded = new SuperRombadilSettings(options);
        Assert.AreEqual(2, reloaded.LibraryFolders.Count);

        var entries = new List<SuperRombadilLibraryEntry>();
        SuperRombadilLibraryFs.ListDirectory(sourceA, true, entries);
        Assert.AreEqual(2, entries.Count);
        Assert.AreEqual(SuperRombadilLibraryEntryKind.Folder, entries[0].Kind);
        Assert.AreEqual("Hacks", entries[0].Name);
        Assert.AreEqual(SuperRombadilLibraryEntryKind.Rom, entries[1].Kind);
        Assert.AreEqual("SMW", entries[1].Name);
        Assert.AreEqual("SNES  ›  Hacks", SuperRombadilLibraryFs.FormatBreadcrumb(sourceA, subHacks));

        var nav = new SuperRombadilLibraryNavState(reloaded);
        nav.OpenLibrarySource(sourceA);
        nav.OpenLibrarySubfolder(subHacks);
        Assert.IsTrue(nav.TryStepLibraryUp());
        Assert.AreEqual(SuperRombadilLibraryFs.NormalizeFolderPath(sourceA), nav.CurrentLibraryPath);
        Assert.IsTrue(nav.TryStepLibraryUp());
        Assert.IsNull(nav.CurrentLibraryPath);
        Assert.IsFalse(nav.TryStepLibraryUp());
    }

    private static byte[] CreateValidLoRom(string title, byte romType)
    {
        var rom = new byte[0x8000];
        Encoding.ASCII.GetBytes(title.PadRight(21).AsSpan(0, 21), rom.AsSpan(0x7FC0, 21));
        rom[0x7FD5] = 0x20;
        rom[0x7FD6] = romType;
        rom[0x7FD7] = 0x05;
        rom[0x7FD8] = 0x01;
        rom[0x7FDA] = 0x33;
        rom[0x7FDC] = 0x00;
        rom[0x7FDD] = 0xFF;
        rom[0x7FDE] = 0xFF;
        rom[0x7FDF] = 0x00;
        rom[0x7FFC] = 0x00;
        rom[0x7FFD] = 0x80;
        return rom;
    }

    private static void CreateZip(string path, (string Name, byte[] Data)[] entries)
    {
        using var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
        using var zip = new ZipArchive(fs, ZipArchiveMode.Create);

        foreach (var (name, data) in entries)
        {
            var entry = zip.CreateEntry(name);
            using var s = entry.Open();
            s.Write(data);
        }
    }
}
