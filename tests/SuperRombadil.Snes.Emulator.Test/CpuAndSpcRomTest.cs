namespace SuperRombadil;

[TestClass]
public class CpuAndSpcRomTest
{
    [TestMethod]
    [DataRow("peterlemon_cpu/CPUADC.sfc")]
    [DataRow("peterlemon_cpu/CPUAND.sfc")]
    [DataRow("peterlemon_cpu/CPUASL.sfc")]
    [DataRow("peterlemon_cpu/CPUBIT.sfc")]
    [DataRow("peterlemon_cpu/CPUBRA.sfc")]
    [DataRow("peterlemon_cpu/CPUCMP.sfc")]
    [DataRow("peterlemon_cpu/CPUDEC.sfc")]
    [DataRow("peterlemon_cpu/CPUEOR.sfc")]
    [DataRow("peterlemon_cpu/CPUINC.sfc")]
    [DataRow("peterlemon_cpu/CPUJMP.sfc")]
    [DataRow("peterlemon_cpu/CPULDR.sfc")]
    [DataRow("peterlemon_cpu/CPULSR.sfc")]
    [DataRow("peterlemon_cpu/CPUMOV.sfc")]
    [DataRow("peterlemon_cpu/CPUMSC.sfc")]
    [DataRow("peterlemon_cpu/CPUORA.sfc")]
    [DataRow("peterlemon_cpu/CPUPHL.sfc")]
    [DataRow("peterlemon_cpu/CPUPSR.sfc")]
    [DataRow("peterlemon_cpu/CPURET.sfc")]
    [DataRow("peterlemon_cpu/CPUROL.sfc")]
    [DataRow("peterlemon_cpu/CPUROR.sfc")]
    [DataRow("peterlemon_cpu/CPUSBC.sfc")]
    [DataRow("peterlemon_cpu/CPUSTR.sfc")]
    [DataRow("peterlemon_cpu/CPUTRN.sfc")]
    [DataRow("ppu/BANKHiROMFastROM.sfc")]
    [DataRow("ppu/BANKLoROMFastROM.sfc")]
    public void PeterLemonCpuAndFastRomPasses(string relativePath) => AssertPeterLemonPass(relativePath, maxFrames: 15);

    [TestMethod]
    [DataRow("peterlemon_spc700/SPC700ADC.sfc")]
    [DataRow("peterlemon_spc700/SPC700AND.sfc")]
    [DataRow("peterlemon_spc700/SPC700DEC.sfc")]
    [DataRow("peterlemon_spc700/SPC700EOR.sfc")]
    [DataRow("peterlemon_spc700/SPC700INC.sfc")]
    [DataRow("peterlemon_spc700/SPC700ORA.sfc")]
    [DataRow("peterlemon_spc700/SPC700SBC.sfc")]
    public void PeterLemonSpc700Passes(string relativePath) => AssertPeterLemonPass(relativePath, maxFrames: 80);

    private static void AssertPeterLemonPass(string relativePath, int maxFrames)
    {
        var runner = SnesTestRomRunner.Load(relativePath);
        bool sawPass = false;

        for (int frame = 0; frame < maxFrames; frame++)
        {
            runner.StepFrame();
            string text = runner.ExtractBgAscii(0);
            Assert.IsFalse(text.Contains("FAIL", StringComparison.Ordinal), $"{relativePath} reported FAIL on frame {frame + 1}.");

            if (text.Contains("PASS", StringComparison.Ordinal))
                sawPass = true;
        }

        Assert.IsTrue(sawPass, $"{relativePath} never reported PASS within {maxFrames} frames.");
    }
}
