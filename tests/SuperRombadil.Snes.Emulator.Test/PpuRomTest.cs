namespace SuperRombadil;

[TestClass]
public class PpuRomTest
{
    [TestMethod]
    public void VramTestPassesBlueScreen()
    {
        var runner = SnesTestRomRunner.Load("ppu/test_vram.smc");

        for (int frame = 0; frame < 30; frame++)
        {
            runner.StepFrame();
            Assert.AreNotEqual((ushort)0x001F, runner.BackdropColor, $"test_vram.smc reported RED failure on frame {frame + 1}.");

            if (runner.BackdropColor == 0x7C00)
                return;
        }

        Assert.Fail("test_vram.smc timed out waiting for BLUE backdrop (0x7C00).");
    }

    [TestMethod]
    public void HblankForceBlankSuppressesSpritesLikeHardware()
    {
        var runner = SnesTestRomRunner.Load("ppu/HblankEmuTest.sfc");
        runner.StepFrames(20);

        int bgTextPixels = runner.CountNonBlackPixels(64, 200, 88, 128);
        int spriteOnlyBandPixels = runner.CountNonBlackPixels(64, 200, 140, 170);

        Assert.IsGreaterThan(500, bgTextPixels, "Expected BG1 'THIS IS CORRECT BEHAVIOUR' text pixels.");
        Assert.AreEqual(0, spriteOnlyBandPixels, "Sprites should be suppressed during HBlank Force Blank.");
    }

    [TestMethod]
    public void SpriteRangeAndTimeOverFlagsAreSet()
    {
        var runner = SnesTestRomRunner.Load("ppu/rto.smc");

        for (int frame = 0; frame < 120; frame++)
        {
            runner.StepFrame();
            runner.Emulator.Step(SnesTiming.MasterCyclesPerScanline * 40);

            if ((runner.ReadStat77() & 0xC0) == 0xC0)
                return;
        }

        Assert.Fail($"Expected both RangeOver and TimeOver in STAT77 within 120 frames, got 0x{runner.ReadStat77():X2}.");
    }

    [TestMethod]
    public void SplitScreenMidScanlineModeSwitchRendersBothHalves()
    {
        var runner = SnesTestRomRunner.Load("ppu/SplitScreen.sfc");
        runner.StepFrames(20);

        int leftHalf = runner.CountNonBlackPixels(0, 128, 0, 224);
        int rightHalf = runner.CountNonBlackPixels(128, 256, 0, 224);

        Assert.IsGreaterThan(5000, leftHalf, "Expected left Mode 3 'High Color' region to render.");
        Assert.IsGreaterThan(2000, rightHalf, "Expected right Mode 5 'High Res' region to render.");
    }

    [TestMethod]
    [DataRow("ppu/Mode7HDMA.sfc", 40000)]
    [DataRow("ppu/WindowMultiHDMA.sfc", 40000)]
    [DataRow("ppu/HiColor64PerTileRowPseudoHiRes.sfc", 50000)]
    [DataRow("ppu/MosaicMode5.sfc", 40000)]
    [DataRow("ppu/InterlaceFont.sfc", 1500)]
    public void VisualPpuFeatureRomsRenderNonBlankOutput(string relativePath, int minNonBlackPixels)
    {
        var runner = SnesTestRomRunner.Load(relativePath);
        runner.StepFrames(6);

        int nonBlack = runner.CountNonBlackPixels(0, 256, 0, 224);
        Assert.IsGreaterThan(minNonBlackPixels, nonBlack, $"{relativePath} rendered too few non-black pixels ({nonBlack}).");
    }
}
