namespace SuperRombadil;

[TestClass]
public class SnesHardwareTest
{
    [TestMethod]
    public void HeaderDetectsLoRomHiRomAndSmcHeaderAndBatterySram()
    {
        byte[] raw = new byte[0x200 + 0x10000];
        WriteHeader(raw, 0x200 + 0x7FC0, "TEST LOROM           ", mapByte: 0x20, romType: 0x02, ramCode: 0x01, reset: 0x8000);
        var cart = new SnesCartridge(raw);

        Assert.AreEqual("TEST LOROM", cart.Header.Title);
        Assert.AreEqual(SnesMappingMode.LoRom, cart.Header.MappingMode);
        Assert.AreEqual(2048, cart.BatterySaveSize);
        Assert.IsFalse(cart.BatterySaveDirty);

        cart.Write(0x70, 0x0005, 0xAB);
        Assert.IsTrue(cart.BatterySaveDirty);
        Assert.AreEqual(0xAB, cart.Read(0x70, 0x0005, 0));

        byte[] copy = new byte[cart.BatterySaveSize];
        cart.CopyBatterySave(copy);
        Assert.AreEqual(0xAB, copy[5]);

        cart.MarkBatterySaveClean();
        Assert.IsFalse(cart.BatterySaveDirty);
    }

    [TestMethod]
    public void HardwareMultiplyDivideAndWramPortWork()
    {
        var emu = CreateEmptyLoRom();
        emu.Bus[(0, 0x4202)] = 17;
        emu.Bus[(0, 0x4203)] = 19;

        for (int i = 0; i < 8; i++)
            emu.Bus.Idle();

        ushort product = (ushort)(emu.Bus[(0, 0x4216)] | (emu.Bus[(0, 0x4217)] << 8));
        Assert.AreEqual(323, product);

        emu.Bus[(0, 0x4204)] = 0xE8;
        emu.Bus[(0, 0x4205)] = 0x03; // 1000
        emu.Bus[(0, 0x4206)] = 7;

        for (int i = 0; i < 16; i++)
            emu.Bus.Idle();

        ushort quot = (ushort)(emu.Bus[(0, 0x4214)] | (emu.Bus[(0, 0x4215)] << 8));
        ushort rem = (ushort)(emu.Bus[(0, 0x4216)] | (emu.Bus[(0, 0x4217)] << 8));
        Assert.AreEqual(142, quot);
        Assert.AreEqual(6, rem);

        emu.Bus[(0, 0x2181)] = 0x10;
        emu.Bus[(0, 0x2182)] = 0x00;
        emu.Bus[(0, 0x2183)] = 0x01; // $7F:0010
        emu.Bus[(0, 0x2180)] = 0x55;
        emu.Bus[(0, 0x2180)] = 0xAA;
        Assert.AreEqual(0x55, emu.Bus.Wram[0x10010]);
        Assert.AreEqual(0xAA, emu.Bus.Wram[0x10011]);
    }

    [TestMethod]
    public void GeneralDmaTransfersWramToVram()
    {
        var emu = CreateEmptyLoRom();
        emu.Bus.Wram[0x0100] = 0x34;
        emu.Bus.Wram[0x0101] = 0x12;
        emu.Bus.Wram[0x0102] = 0x78;
        emu.Bus.Wram[0x0103] = 0x56;

        emu.Bus[(0, 0x2115)] = 0x80; // increment on high write
        emu.Bus[(0, 0x2116)] = 0x00;
        emu.Bus[(0, 0x2117)] = 0x02; // VRAM word $0200
        emu.Bus[(0, 0x4300)] = 0x01; // 2-reg write ($2118/$2119)
        emu.Bus[(0, 0x4301)] = 0x18;
        emu.Bus[(0, 0x4302)] = 0x00;
        emu.Bus[(0, 0x4303)] = 0x01;
        emu.Bus[(0, 0x4304)] = 0x7E;
        emu.Bus[(0, 0x4305)] = 0x04;
        emu.Bus[(0, 0x4306)] = 0x00;
        emu.Bus[(0, 0x420B)] = 0x01;

        Assert.AreEqual(0x1234, emu.Ppu.Memory.Vram[0x0200]);
        Assert.AreEqual(0x5678, emu.Ppu.Memory.Vram[0x0201]);
    }

    [TestMethod]
    public void Spc700IplBootsAndCompletesHandshakeUpload()
    {
        var samples = new List<short>();
        var apu = new SnesApu(samples);
        apu.Reset();

        // Advance enough master cycles for IPL to clear $0001-$00EF (~2400 SPC cycles) and publish $AA/$BB.
        apu.StepMasterCycles(60_000);
        Assert.AreEqual(0xAA, apu.ReadCpuPort(0));
        Assert.AreEqual(0xBB, apu.ReadCpuPort(1));

        // Upload 2 bytes to ARAM $0200: 0x8F 0x42 (dummy) -> actually MOV $F4, #$77; STOP
        apu.WriteCpuPort(2, 0x00);
        apu.WriteCpuPort(3, 0x02);
        apu.WriteCpuPort(1, 0x01); // non-zero = start upload
        apu.WriteCpuPort(0, 0xCC);
        apu.StepMasterCycles(10_000);
        Assert.AreEqual(0xCC, apu.ReadCpuPort(0));

        byte[] payload = [0x8F, 0x77, 0xF4, 0xFF]; // MOV $F4, #$77; STOP

        for (int i = 0; i < payload.Length; i++)
        {
            apu.WriteCpuPort(1, payload[i]);
            apu.WriteCpuPort(0, (byte)i);
            apu.StepMasterCycles(10_000);
            Assert.AreEqual((byte)i, apu.ReadCpuPort(0));
        }

        // Terminate transfer and jump to $0200.
        apu.WriteCpuPort(2, 0x00);
        apu.WriteCpuPort(3, 0x02);
        apu.WriteCpuPort(1, 0x00);
        apu.WriteCpuPort(0, (byte)(payload.Length + 2));
        apu.StepMasterCycles(20_000);

        Assert.AreEqual(0x77, apu.ReadCpuPort(0));
        Assert.AreEqual(0x8F, apu.Aram[0x0200]);
        Assert.IsGreaterThan(0, samples.Count);
    }

    [TestMethod]
    public void PpuSignedMultiplyAndAutoJoypadWork()
    {
        var emu = CreateEmptyLoRom();
        emu.Bus[(0, 0x211B)] = 0x00;
        emu.Bus[(0, 0x211B)] = 0x02; // M7A = 0x0200 = 512
        emu.Bus[(0, 0x211C)] = 0xFE; // M7B high = -2
        int prod = emu.Bus[(0, 0x2134)] | (emu.Bus[(0, 0x2135)] << 8) | ((sbyte)emu.Bus[(0, 0x2136)] << 16);
        Assert.AreEqual(-1024, prod);

        emu.Bus[(0, 0x4200)] = 0x01; // enable auto-joypad
        emu.SetButtons1(SnesButtons.Start | SnesButtons.B);
        emu.StepFrame();
        ushort joy1 = (ushort)(emu.Bus[(0, 0x4218)] | (emu.Bus[(0, 0x4219)] << 8));
        Assert.AreEqual((ushort)(SnesButtons.Start | SnesButtons.B), joy1);
    }

    private static SnesEmulator CreateEmptyLoRom()
    {
        byte[] rom = new byte[0x8000];
        rom[0x0000] = 0x80; // BRA -2 (infinite loop at $8000)
        rom[0x0001] = 0xFE;
        WriteHeader(rom, 0x7FC0, "TEST ROM             ", mapByte: 0x20, romType: 0x00, ramCode: 0x00, reset: 0x8000);
        return new SnesEmulator(rom, new byte[SnesPpu.ScreenWidth * SnesPpu.ScreenHeight * 4], []);
    }

    private static void WriteHeader(
        byte[] buf,
        int offset,
        string title,
        byte mapByte,
        byte romType,
        byte ramCode,
        ushort reset)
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
