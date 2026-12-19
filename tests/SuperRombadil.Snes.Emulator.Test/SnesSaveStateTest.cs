namespace SuperRombadil;

[TestClass]
public class SnesSaveStateTest
{
    [TestMethod]
    public void SaveAndLoadRestoresExactExecutionAndFramebuffer()
    {
        var runner = SnesTestRomRunner.Load("chips/cx4test.sfc");
        runner.StepFrames(15);
        byte[] state = runner.Emulator.SaveState();

        // Advance and compare a reference run from frame 15 -> 40.
        runner.StepFrames(25);
        byte[] expectedFb = [.. runner.Framebuffer];
        string expectedText = runner.ExtractBgAscii(2);
        Assert.AreEqual(7, expectedText.Split("PASS").Length - 1);

        // Reset, restore state at frame 15, and advance 25 frames again -> must match bit-for-bit.
        runner.Emulator.Reset();
        Assert.IsTrue(runner.Emulator.TryLoadState(state, out var error), error);
        runner.StepFrames(25);

        CollectionAssert.AreEqual(expectedFb, runner.Framebuffer);
        Assert.AreEqual(expectedText, runner.ExtractBgAscii(2));
    }

    [TestMethod]
    public void TryLoadStateRejectsTruncatedCorruptWrongVersionAndWrongRom()
    {
        var runner = SnesTestRomRunner.Load("peterlemon_cpu/CPUADC.sfc");
        runner.StepFrames(5);
        byte[] valid = runner.Emulator.SaveState();

        Assert.IsFalse(runner.Emulator.TryLoadState(valid.AsSpan(0, 10), out var truncErr));
        Assert.Contains("too small", truncErr);

        byte[] badMagic = [.. valid];
        badMagic[0] = (byte)'X';
        Assert.IsFalse(runner.Emulator.TryLoadState(badMagic, out var magicErr));
        Assert.Contains("not a valid", magicErr);

        byte[] badVersion = [.. valid];
        badVersion[4] = 99;
        Assert.IsFalse(runner.Emulator.TryLoadState(badVersion, out var verErr));
        Assert.Contains("version", verErr);

        byte[] corrupt = [.. valid];
        corrupt[^1] ^= 0xFF;
        Assert.IsFalse(runner.Emulator.TryLoadState(corrupt, out var crcErr));
        Assert.Contains("checksum", crcErr);

        var otherRom = SnesTestRomRunner.Load("peterlemon_cpu/CPUAND.sfc");
        Assert.IsFalse(otherRom.Emulator.TryLoadState(valid, out var romErr));
        Assert.Contains("different ROM", romErr);
    }
}
