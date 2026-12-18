namespace SuperRombadil;

[TestClass]
public class TimingDmaIrqRomTest
{
    [TestMethod]
    [DataRow("timing_dma_irq/mul_behavior.smc")]
    [DataRow("timing_dma_irq/div_behavior.smc")]
    [DataRow("timing_dma_irq/mul_timing.smc")]
    [DataRow("timing_dma_irq/div_timing.smc")]
    public void HardwareAluTimingAndBehaviorPasses(string relativePath)
    {
        var runner = SnesTestRomRunner.Load(relativePath);

        for (int frame = 0; frame < 60; frame++)
        {
            runner.StepFrame();
            string text = runner.ExtractVramAscii(0, 0x2000);
            Assert.IsFalse(text.Contains("Failed", StringComparison.Ordinal), $"{relativePath} failed on frame {frame + 1}.");

            if (text.Contains("Passed", StringComparison.Ordinal))
                return;
        }

        Assert.Fail($"{relativePath} timed out waiting for Passed.");
    }

    [TestMethod]
    [DataRow("timing_dma_irq/test_nmi.smc")]
    [DataRow("timing_dma_irq/test_irq.smc")]
    [DataRow("timing_dma_irq/test_irq4200.smc")]
    [DataRow("timing_dma_irq/test_irq4209.smc")]
    [DataRow("timing_dma_irq/test_dma.smc")]
    [DataRow("timing_dma_irq/test_dmavalid.smc")]
    public void ByuuTimingDmaIrqNmiBlueScreenPasses(string relativePath)
    {
        var runner = SnesTestRomRunner.Load(relativePath);

        for (int frame = 0; frame < 120; frame++)
        {
            runner.StepFrame();
            Assert.AreNotEqual((ushort)0x001F, runner.BackdropColor, $"{relativePath} reported RED failure on frame {frame + 1}.");

            if (runner.BackdropColor == 0x7C00)
                return;
        }

        Assert.Fail($"{relativePath} timed out waiting for BLUE backdrop (0x7C00).");
    }

    [TestMethod]
    public void BlarggSpcTimerPasses()
    {
        var runner = SnesTestRomRunner.Load("blargg_spc/spc_timer.sfc");

        for (int frame = 0; frame < 60; frame++)
        {
            runner.StepFrame();
            Assert.AreNotEqual((ushort)0x001C, runner.BackdropColor, $"spc_timer.sfc failed on frame {frame + 1}.");

            if (runner.BackdropColor == 0x3800)
                return;
        }

        Assert.Fail("spc_timer.sfc timed out waiting for PASSED backdrop (0x3800).");
    }
}
