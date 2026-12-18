namespace SuperRombadil;

[TestClass]
public class CpuHardeningTest
{
    [TestMethod]
    public void EightBitRmwInstructionsOnlyModifySingleByte()
    {
        var (state, bus, cpu) = CreateNativeCpu(acc8: true, idx8: true);
        bus[(0, 0x0010)] = 0xFF;
        bus[(0, 0x0011)] = 0x5A;
        bus[(0, 0x0020)] = 0x00;
        bus[(0, 0x0021)] = 0xA5;
        bus[(0, 0x0030)] = 0x0F;
        bus[(0, 0x0031)] = 0x77;
        bus[(0, 0x0040)] = 0xF0;
        bus[(0, 0x0041)] = 0x88;

        LoadProgram(bus, 0x8000,
            0xE6, 0x10, // INC $10 -> 0x00 (must not touch $11)
            0xC6, 0x20, // DEC $20 -> 0xFF (must not touch $21)
            0xA9, 0xF0, // LDA #$F0
            0x04, 0x30, // TSB $30 -> 0xFF (must not touch $31)
            0x14, 0x40); // TRB $40 -> 0x00 (must not touch $41)

        for (int i = 0; i < 5; i++)
            cpu.Step();

        Assert.AreEqual(0x00, bus.Peek((0, 0x0010)));
        Assert.AreEqual(0x5A, bus.Peek((0, 0x0011)));
        Assert.AreEqual(0xFF, bus.Peek((0, 0x0020)));
        Assert.AreEqual(0xA5, bus.Peek((0, 0x0021)));
        Assert.AreEqual(0xFF, bus.Peek((0, 0x0030)));
        Assert.AreEqual(0x77, bus.Peek((0, 0x0031)));
        Assert.AreEqual(0x00, bus.Peek((0, 0x0040)));
        Assert.AreEqual(0x88, bus.Peek((0, 0x0041)));
    }

    [TestMethod]
    public void CompareIndexUsesIndexWidthWhenAccumulatorWidthDiffers()
    {
        var (state, bus, cpu) = CreateNativeCpu(acc8: true, idx8: false);
        state.X = 0x0000;
        state.Y = 0x8000;
        LoadProgram(bus, 0x8000,
            0xE0, 0x80, 0x00, // CPX #$0080 -> 0x0000 - 0x0080 = 0xFF80 (N=1)
            0xC0, 0x01, 0x00); // CPY #$0001 -> 0x8000 - 0x0001 = 0x7FFF (N=0, even though low byte 0xFF has bit 7 set!)

        cpu.Step();
        Assert.IsTrue(state.Negative);
        Assert.IsFalse(state.Carry);

        cpu.Step();
        Assert.IsFalse(state.Negative);
        Assert.IsTrue(state.Carry);
    }

    [TestMethod]
    public void DirectIndirectXWrapsBank0InNativeModeNotPage()
    {
        var (state, bus, cpu) = CreateNativeCpu(acc8: true, idx8: false);
        state.D = 0x0000;
        state.X = 0x00FF;
        bus[(0, 0x00FF)] = 0x34;
        bus[(0, 0x0100)] = 0x12; // native mode must read $0100, NOT $0000
        bus[(0, 0x0000)] = 0x99;
        bus[(0, 0x1234)] = 0x42;

        LoadProgram(bus, 0x8000, 0xA1, 0x00); // LDA ($00,X)
        cpu.Step();

        Assert.AreEqual(0x42, state.ACL);
    }

    [TestMethod]
    public void NmiIrqWaiStpAndCyclesWorkAccurately()
    {
        var (state, bus, cpu) = CreateNativeCpu(acc8: true, idx8: true);
        bus.Memory[0xFFEA] = 0x00;
        bus.Memory[0xFFEB] = 0x90;
        bus.Memory[0xFFEE] = 0x00;
        bus.Memory[0xFFEF] = 0xA0;

        LoadProgram(bus, 0x8000,
            0xEA, // NOP (2 cycles)
            0xCB, // WAI (3 cycles entry, waits until interrupt)
            0xDB); // STP
        LoadProgram(bus, 0x9000, 0x40); // RTI (7 cycles)
        LoadProgram(bus, 0xA000, 0x40); // RTI

        cpu.Step();
        Assert.AreEqual(2, state.Cycles);

        cpu.Step(); // enters WAI
        Assert.IsTrue(state.Waiting);
        long cyclesAtWai = state.Cycles;

        cpu.Step(); // stays waiting
        Assert.IsTrue(state.Waiting);
        Assert.AreEqual(cyclesAtWai + 1, state.Cycles);

        cpu.TriggerNmi();
        cpu.Step(); // wakes and vectors to NMI ($9000)
        Assert.IsFalse(state.Waiting);
        Assert.AreEqual(0x9000, state.PC);

        cpu.Step(); // RTI back to $8002 (STP)
        Assert.AreEqual(0x8002, state.PC);

        cpu.Step(); // STP
        Assert.IsTrue(state.Stopped);
        ushort pcAtStop = state.PC;
        cpu.TriggerNmi();
        cpu.Step(); // stays stopped despite NMI
        Assert.AreEqual(pcAtStop, state.PC);
    }

    [TestMethod]
    public void DoesNotFetchPastInstructionEndAndReadsLowBeforeHigh()
    {
        var state = new CpuEmulatorState();
        var bus = new RecordingBus();
        var cpu = new CpuEmulator65C816(state, bus);
        cpu.Reset(0x8000);
        state.Emulation = false;
        state.AccumulatorWidth = false;

        bus.Memory[0x8000] = 0xEA; // NOP (1 byte)
        bus.Memory[0x8001] = 0xAD; // LDA $2000 (16-bit)
        bus.Memory[0x8002] = 0x00;
        bus.Memory[0x8003] = 0x20;
        bus.Memory[0x2000] = 0x34;
        bus.Memory[0x2001] = 0x12;

        cpu.Step();
        CollectionAssert.AreEqual(new uint[] { 0x008000 }, bus.Reads);

        bus.Reads.Clear();
        cpu.Step();
        CollectionAssert.AreEqual(new uint[] { 0x008001, 0x008002, 0x008003, 0x002000, 0x002001 }, bus.Reads);
        Assert.AreEqual(0x1234, state.AC);
    }

    private static (CpuEmulatorState State, FlatCpuEmulatorBus Bus, CpuEmulator65C816 Cpu) CreateNativeCpu(
        bool acc8,
        bool idx8)
    {
        var state = new CpuEmulatorState();
        var bus = new FlatCpuEmulatorBus();
        var cpu = new CpuEmulator65C816(state, bus);
        cpu.Reset(0x8000);
        state.Emulation = false;
        state.AccumulatorWidth = acc8;
        state.IndexWidth = idx8;
        state.Interrupt = false;
        return (state, bus, cpu);
    }

    private static void LoadProgram(FlatCpuEmulatorBus bus, ushort start, params byte[] bytes)
    {
        for (int i = 0; i < bytes.Length; i++)
            bus.Memory[start + i] = bytes[i];
    }

    private class RecordingBus : FlatCpuEmulatorBus
    {
        private readonly List<uint> reads = [];

        public List<uint> Reads => reads;

        protected override byte ReadCore(CpuTriple addr)
        {
            reads.Add(addr);
            return base.ReadCore(addr);
        }
    }
}
