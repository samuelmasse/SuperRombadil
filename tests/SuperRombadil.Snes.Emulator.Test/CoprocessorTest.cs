namespace SuperRombadil;

[TestClass]
public class CoprocessorTest
{
    private const string Spc7110ExpectedText =
        "Test123.ABCDABCDAAAAAAAAaaaabbbbccccdddd7654321076543210.Test123";

    [TestMethod]
    public void Cx4TestRomPassesAllSevenChecks()
    {
        var runner = SnesTestRomRunner.Load("chips/cx4test.sfc");
        runner.StepFrames(40);
        string text = runner.ExtractBgAscii(2);

        Assert.Contains("MEMORY TEST", text);
        Assert.DoesNotContain("FAIL", text);
        Assert.AreEqual(7, text.Split("PASS").Length - 1);
    }

    [TestMethod]
    public void Obc1MapsSpriteTableAndWritesOamBits()
    {
        byte[] rom = CreateHeaderedRom(0x8000, 0x7FC0, "OBC1 TEST", 0x20, 0x25, 0x03, 0x8000);
        var cart = new SnesCartridge(rom);
        Assert.AreEqual(SnesChipType.Obc1, cart.Header.ChipType);

        cart.Write(0x00, 0x7FF5, 0x01); // base 0x1800
        cart.Write(0x00, 0x7FF6, 0x05); // sprite index 5
        cart.Write(0x00, 0x7FF0, 0x42); // X
        cart.Write(0x00, 0x7FF1, 0x77); // Y
        cart.Write(0x00, 0x7FF2, 0x19); // Tile
        cart.Write(0x00, 0x7FF3, 0x3A); // Attr
        cart.Write(0x00, 0x7FF4, 0x03); // X-MSB=1, Size=1

        Assert.AreEqual(0x42, cart.Read(0x00, 0x7800 + (5 * 4) + 0, 0));
        Assert.AreEqual(0x77, cart.Read(0x00, 0x7800 + (5 * 4) + 1, 0));
        Assert.AreEqual(0x19, cart.Read(0x00, 0x7800 + (5 * 4) + 2, 0));
        Assert.AreEqual(0x3A, cart.Read(0x00, 0x7800 + (5 * 4) + 3, 0));
        Assert.AreEqual(0x0C, cart.Read(0x00, 0x7FF4, 0));
        Assert.AreEqual(0x0C, cart.Read(0x00, 0x7A01, 0));
    }

    [TestMethod]
    public void Upd77C25ExecutesLoadAluJumpAndDrHandshake()
    {
        byte[] rom = CreateHeaderedRom(0x8000, 0x7FC0, "PILOTWINGS", 0x20, 0x03, 0x00, 0x8000);
        byte[] fw = BuildUpd77C25MultiplyFirmware();
        var cart = new SnesCartridge(rom, name => name == "dsp1.rom" ? fw : null);
        Assert.AreEqual(SnesChipType.Dsp1, cart.Header.ChipType);

        cart.StepCoprocessor(500);
        Assert.AreEqual(0x80, cart.Read(0x30, 0xC000, 0) & 0x80); // RQM=1, DRC=0 (16-bit)

        cart.Write(0x30, 0x8000, 0x00); // DR low = 0x00 (K = 0x4000 = 0.5)
        cart.Write(0x30, 0x8000, 0x40); // DR high = 0x40
        cart.StepCoprocessor(500);

        byte lo = cart.Read(0x30, 0x8000, 0);
        byte hi = cart.Read(0x30, 0x8000, 0);
        ushort result = (ushort)(lo | (hi << 8));
        Assert.AreEqual(0x2000, result); // 0.5 * 0.5 = 0.25 in Q1.15
    }

    [TestMethod]
    public void Sdd1SwitchesBanksAndDecompressesRawStream()
    {
        byte[] rom = new byte[0x400000];
        WriteHeader(rom, 0x7FC0, "SDD1 TEST", 0x32, 0x43, 0x00, 0x8000);
        rom[0x100000] = 0x5A;
        rom[0x200000] = 0xA5;
        // Raw (num_planes=0) all-zeros Golomb stream: header 0xC0 followed by 0x00 bytes
        rom[0x001000] = 0xC0;

        var cart = new SnesCartridge(rom);
        Assert.AreEqual(SnesChipType.Sdd1, cart.Header.ChipType);

        cart.Write(0x00, 0x4804, 0x01);
        cart.Write(0x00, 0x4805, 0x02);
        Assert.AreEqual(0x5A, cart.Read(0xC0, 0x0000, 0));
        Assert.AreEqual(0xA5, cart.Read(0xD0, 0x0000, 0));

        cart.Write(0x00, 0x4804, 0x00);
        cart.ObserveDmaRegister(0x4302, 0x00);
        cart.ObserveDmaRegister(0x4303, 0x10);
        cart.ObserveDmaRegister(0x4304, 0xC0);
        cart.ObserveDmaRegister(0x4305, 0x04);
        cart.ObserveDmaRegister(0x4306, 0x00);
        cart.Write(0x00, 0x4800, 0x01);
        cart.Write(0x00, 0x4801, 0x01);

        for (int i = 0; i < 4; i++)
            Assert.AreEqual(0x00, cart.ReadDma(0xC0, (ushort)(0x1000 + i), 0));

        Assert.AreEqual(0x00, cart.Read(0x00, 0x4801, 0));
    }

    [TestMethod]
    public void SuperFxExecutesProgramPlotsPixelsAndRaisesStopIrq()
    {
        byte[] rom = CreateHeaderedRom(0x8000, 0x7FC0, "STAR FOX", 0x20, 0x13, 0x00, 0x8000);
        var cart = new SnesCartridge(rom);
        Assert.AreEqual(SnesChipType.SuperFx, cart.Header.ChipType);

        cart.Write(0x00, 0x3030, 0x00); // GO=0, clear cache
        cart.Write(0x00, 0x3037, 0x00); // CFGR: IRQ enabled (bit 7 = 0)
        cart.Write(0x00, 0x3038, 0x00); // SCBR = 0
        cart.Write(0x00, 0x303A, 0x18); // SCMR: 4-color, 128px, RAN=1, RON=1

        byte[] program =
        [
            0xA1, 0x00,       // IBT R1, #0
            0xA2, 0x00,       // IBT R2, #0
            0xA0, 0x03,       // IBT R0, #3
            0x4E,             // COLOR
            0x4C,             // PLOT (writes color 3 at (0,0), increments R1)
            0xA1, 0x00,       // IBT R1, #0
            0x3D, 0x4C,       // RPIX (flushes cache, reads pixel (0,0) into R0)
            0x00,             // STOP
            0x01, 0x01, 0x01, // pad to 16-byte cache line
        ];

        for (int i = 0; i < program.Length; i++)
            cart.Write(0x00, (ushort)(0x3100 + i), program[i]);

        cart.Write(0x00, 0x301E, 0x00); // R15 low
        cart.Write(0x00, 0x301F, 0x00); // R15 high -> GO=1

        // While running with RON=1, SNES sees GSU hardware NMI vector override ($0108).
        Assert.AreEqual(0x08, cart.Read(0x00, 0xFFEA, 0));
        Assert.AreEqual(0x01, cart.Read(0x00, 0xFFEB, 0));

        cart.StepCoprocessor(500);
        Assert.IsTrue(cart.IrqPending);
        Assert.AreEqual(0x03, cart.Read(0x00, 0x3000, 0)); // R0 == 3 from RPIX
        Assert.AreEqual(0x80, cart.Read(0x00, 0x3031, 0) & 0x80); // clears IRQ
        Assert.IsFalse(cart.IrqPending);
        Assert.AreEqual(0x80, cart.Sram[0]); // plane 0 bit 7 set
        Assert.AreEqual(0x80, cart.Sram[1]); // plane 1 bit 7 set
    }

    [TestMethod]
    public void Sa1ExecutesSecondaryCpuMathAndBwRamProtection()
    {
        byte[] rom = CreateHeaderedRom(0x10000, 0x7FC0, "SA1 TEST", 0x23, 0x35, 0x05, 0x8000);
        // SA-1 code at $00:8000: compute -7 / 3 via SA-1 divider, write quotient/rem to I-RAM $3000-$3003,
        // write $42 to BW-RAM $40:01A2, then STP ($DB).
        byte[] sa1Code =
        [
            0x18, 0xFB,             // CLC; XCE
            0xE2, 0x30,             // SEP #$30
            0xA9, 0xFF, 0x8D, 0x2A, 0x22, // CIWP = $FF
            0xA9, 0x00, 0x8D, 0x27, 0x22, // CBWE = $00 (KDL3 case: SBWE=$80 still unlocks BW-RAM!)
            0xA9, 0x01, 0x8D, 0x50, 0x22, // MCNT = Divide
            0xA9, 0xF9, 0x8D, 0x51, 0x22, // MA = -7 (0xFFF9)
            0xA9, 0xFF, 0x8D, 0x52, 0x22,
            0xA9, 0x03, 0x8D, 0x53, 0x22, // MB = 3
            0xA9, 0x00, 0x8D, 0x54, 0x22,
            0xAD, 0x06, 0x23, 0x8D, 0x00, 0x30, // I-RAM[0] = quot low (-3 = 0xFD)
            0xAD, 0x08, 0x23, 0x8D, 0x01, 0x30, // I-RAM[1] = rem low (+2 unsigned!)
            0xA9, 0x42, 0x8F, 0xA2, 0x01, 0x40, // STA $40:01A2
            0xDB,                               // STP
        ];
        sa1Code.CopyTo(rom, 0x0000);

        var cart = new SnesCartridge(rom);
        Assert.AreEqual(SnesChipType.Sa1, cart.Header.ChipType);

        cart.Write(0x00, 0x2228, 0x02); // BWPA = 0x400 bytes
        cart.Write(0x00, 0x2226, 0x80); // SBWE = $80
        cart.Write(0x00, 0x2203, 0x00); // CRV = $8000
        cart.Write(0x00, 0x2204, 0x80);
        cart.Write(0x00, 0x2200, 0x00); // release SA-1 reset

        cart.StepCoprocessor(500);
        Assert.AreEqual(0xFD, cart.Read(0x00, 0x3000, 0)); // -3
        Assert.AreEqual(0x02, cart.Read(0x00, 0x3001, 0)); // +2 unsigned remainder
        Assert.AreEqual(0x42, cart.Read(0x40, 0x01A2, 0)); // allowed because SBWE=$80
    }

    [TestMethod]
    public void Spc7110DecompressesAllThreeOfficialModes()
    {
        byte[] mode0 =
        [
            0x68, 0x91, 0x36, 0x15, 0xF8, 0xBF, 0x42, 0x35, 0x2F, 0x67, 0x3D, 0xB7, 0xAA, 0x05, 0xB4, 0xF7,
            0x70, 0x7A, 0x26, 0x20, 0xEA, 0x58, 0x2C, 0x09, 0x61, 0x00, 0xC5, 0x00, 0x8C, 0x6F, 0xFF, 0xD1,
            0x42, 0x9D, 0xEE, 0x7F, 0x72, 0x87, 0xDF, 0xD6, 0x5F, 0x92, 0x65, 0x00, 0x00,
        ];
        byte[] mode1 =
        [
            0x4B, 0xF6, 0x80, 0x1E, 0x3A, 0x4C, 0x42, 0x6C, 0xDA, 0x16, 0x0F, 0xC6, 0x44, 0xED, 0x64, 0x10,
            0x77, 0xAF, 0x50, 0x00, 0x05, 0xC0, 0x01, 0x27, 0x22, 0xB0, 0x83, 0x51, 0x05, 0x32, 0x4A, 0x1E,
            0x74, 0x93, 0x08, 0x76, 0x07, 0xE5, 0x32, 0x12, 0xB4, 0x99, 0x9E, 0x55, 0xA3, 0xF8, 0x00,
        ];
        byte[] mode2 =
        [
            0x13, 0xB3, 0x27, 0xA6, 0xF4, 0x5C, 0xD8, 0xED, 0x6C, 0x6D, 0xF8, 0x76, 0x80, 0xA7, 0x87, 0x20,
            0x39, 0x4B, 0x37, 0x1A, 0xCC, 0x3F, 0xE4, 0x3D, 0xBE, 0x65, 0x2D, 0x89, 0x7E, 0x0B, 0x0A, 0xD3,
            0x46, 0xD5, 0x0C, 0x1F, 0xD3, 0x81, 0xF3, 0xAD, 0xDD, 0xE8, 0x5C, 0xC0, 0xBD, 0x62, 0xAA, 0xCB,
            0xF8, 0xB5, 0x38, 0x00,
        ];

        byte[] rom = new byte[0x200000];
        WriteHeader(rom, 0xFFC0, "SPC7110 TEST", 0x3A, 0xF9, 0x03, 0x8000);
        // Directory at DROM 0x000000: entries 0, 1, 2
        WriteDcuEntry(rom, 0x100000 + 0, 0, 0x000100);
        WriteDcuEntry(rom, 0x100000 + 4, 1, 0x000200);
        WriteDcuEntry(rom, 0x100000 + 8, 2, 0x000300);
        mode0.CopyTo(rom, 0x100100);
        mode1.CopyTo(rom, 0x100200);
        mode2.CopyTo(rom, 0x100300);

        var cart = new SnesCartridge(rom);
        Assert.AreEqual(SnesChipType.Spc7110, cart.Header.ChipType);

        for (byte idx = 0; idx < 3; idx++)
        {
            cart.Write(0x00, 0x4801, 0x00);
            cart.Write(0x00, 0x4802, 0x00);
            cart.Write(0x00, 0x4803, 0x00);
            cart.Write(0x00, 0x4804, idx);
            cart.Write(0x00, 0x4805, 0x00);
            cart.Write(0x00, 0x4806, 0x00);
            Assert.AreEqual(0x80, cart.Read(0x00, 0x480C, 0) & 0x80);

            byte[] output = new byte[64];

            for (int i = 0; i < 64; i++)
                output[i] = cart.Read(0x00, 0x4800, 0);

            Assert.AreEqual(Spc7110ExpectedText, Encoding.ASCII.GetString(output), $"Mode {idx} mismatch.");
        }
    }

    [TestMethod]
    public void Spc7110RunsSignedMultiplyAndRtc4513()
    {
        byte[] rom = new byte[0x200000];
        WriteHeader(rom, 0xFFC0, "SPC7110 TEST", 0x3A, 0xF9, 0x03, 0x8000);
        var cart = new SnesCartridge(rom);

        // Signed 16x16 multiply: -100 * 25 = -2500
        cart.Write(0x00, 0x482E, 0x01);
        cart.Write(0x00, 0x4820, unchecked((byte)-100));
        cart.Write(0x00, 0x4821, 0xFF);
        cart.Write(0x00, 0x4824, 25);
        cart.Write(0x00, 0x4825, 0x00);
        int mul = cart.Read(0x00, 0x4828, 0)
            | (cart.Read(0x00, 0x4829, 0) << 8)
            | (cart.Read(0x00, 0x482A, 0) << 16)
            | (cart.Read(0x00, 0x482B, 0) << 24);
        Assert.AreEqual(-2500, mul);

        // RTC-4513 write/read register 0x0E
        cart.Write(0x00, 0x4840, 0x01);
        cart.Write(0x00, 0x4841, 0x03); // Write mode
        cart.StepCoprocessor(200);
        cart.Write(0x00, 0x4841, 0x0E); // Reg E
        cart.StepCoprocessor(200);
        cart.Write(0x00, 0x4841, 0x0A); // Value 0xA
        cart.StepCoprocessor(200);
        cart.Write(0x00, 0x4840, 0x00);
        cart.Write(0x00, 0x4840, 0x01);
        cart.Write(0x00, 0x4841, 0x0C); // Read mode
        cart.StepCoprocessor(200);
        cart.Write(0x00, 0x4841, 0x0E);
        cart.StepCoprocessor(200);
        Assert.AreEqual(0x0A, cart.Read(0x00, 0x4841, 0));
    }

    private static byte[] BuildUpd77C25MultiplyFirmware()
    {
        // Program:
        // 0: LD @SR, 0x0000 (16-bit DR)
        // 1: LD @DR, 0x0000 (sets RQM=1 so host can write K)
        // 2: JRQM 2 (wait for host to write 16-bit DR)
        // 3: ALU NOP, SRC=DRNF(9), DST=@K(0xA)
        // 4: ALU NOP, SRC=DRNF(9), DST=@L(0xD)
        // 5: ALU OR AccA, P=M(2) -> AccA = K*L*2 >> 16
        // 6: ALU NOP, SRC=A(1), DST=@DR(6) (sets RQM=1)
        // 7: JRQM 7 (loop forever)
        uint[] prog =
        [
            0xC00007u,             // LD @SR, 0x0000
            0xC00006u,             // LD @DR, 0x0000
            0x97C008u,             // JRQM 2
            0x00009Au,             // MOV @K, DRNF
            0x00009Du,             // MOV @L, DRNF
            0x210000u,             // OR AccA, M
            0x000016u,             // MOV @DR, A
            0x97C01Cu,             // JRQM 7
        ];

        byte[] fw = new byte[8192];

        for (int i = 0; i < prog.Length; i++)
        {
            fw[(i * 3) + 0] = (byte)prog[i];
            fw[(i * 3) + 1] = (byte)(prog[i] >> 8);
            fw[(i * 3) + 2] = (byte)(prog[i] >> 16);
        }

        return fw;
    }

    private static void WriteDcuEntry(byte[] rom, int offset, byte mode, int ptr)
    {
        rom[offset + 0] = mode;
        rom[offset + 1] = (byte)(ptr >> 16);
        rom[offset + 2] = (byte)(ptr >> 8);
        rom[offset + 3] = (byte)ptr;
    }

    private static byte[] CreateHeaderedRom(
        int size, int headerOffset, string title, byte mapByte, byte romType, byte ramCode, ushort reset)
    {
        byte[] rom = new byte[size];
        WriteHeader(rom, headerOffset, title, mapByte, romType, ramCode, reset);
        return rom;
    }

    private static void WriteHeader(
        byte[] buf, int offset, string title, byte mapByte, byte romType, byte ramCode, ushort reset)
    {
        Encoding.ASCII.GetBytes(title.PadRight(21).AsSpan(0, 21), buf.AsSpan(offset, 21));
        buf[offset + 0x15] = mapByte;
        buf[offset + 0x16] = romType;
        buf[offset + 0x17] = 0x05;
        buf[offset + 0x18] = ramCode;
        buf[offset + 0x1A] = 0x33;
        buf[offset + 0x1C] = 0x00;
        buf[offset + 0x1D] = 0xFF;
        buf[offset + 0x1E] = 0xFF;
        buf[offset + 0x1F] = 0x00;
        buf[offset + 0x3C] = (byte)reset;
        buf[offset + 0x3D] = (byte)(reset >> 8);
    }
}
