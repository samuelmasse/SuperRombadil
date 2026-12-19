namespace SuperRombadil;

public partial class SnesIo
{
    public byte ReadRegister(ushort addr, byte openBus, SnesPpu ppu)
    {
        return addr switch
        {
            0x4016 => (byte)((openBus & 0b1111_1100) | controller1.ReadSerial()),
            0x4017 => (byte)((openBus & 0b1110_0000) | 0b0001_1100 | controller2.ReadSerial()),
            0x4210 => ReadRdnmi(openBus, ppu),
            0x4211 => ReadTimeup(openBus),
            0x4212 => ReadHvbjoy(openBus),
            0x4213 => regs.WrIo,
            0x4214 => (byte)alu.RdDiv,
            0x4215 => (byte)(alu.RdDiv >> 8),
            0x4216 => (byte)alu.RdMpy,
            0x4217 => (byte)(alu.RdMpy >> 8),
            0x4218 => (byte)regs.Joy1,
            0x4219 => (byte)(regs.Joy1 >> 8),
            0x421A => (byte)regs.Joy2,
            0x421B => (byte)(regs.Joy2 >> 8),
            0x421C or 0x421D or 0x421E or 0x421F => 0,
            _ => openBus,
        };
    }

    public byte WriteRegister(ushort addr, byte value, SnesPpu ppu)
    {
        switch (addr)
        {
            case 0x4016:
                bool strobe = (value & 1) != 0;
                controller1.WriteStrobe(strobe);
                controller2.WriteStrobe(strobe);
                return 0;
            case 0x4200:
                WriteNmitimen(value);
                return 0;
            case 0x4201:
                if ((regs.WrIo & 0b1000_0000) != 0 && (value & 0b1000_0000) == 0)
                    ppu.LatchCounters(Dot, timing.Scanline);

                regs.WrIo = value;
                return 0;
            case 0x4202: alu.WrMpyA = value; return 0;
            case 0x4203: alu.WriteMpyB(value); return 0;
            case 0x4204: alu.WrDiv = (ushort)((alu.WrDiv & 0xFF00) | value); return 0;
            case 0x4205: alu.WrDiv = (ushort)((alu.WrDiv & 0x00FF) | (value << 8)); return 0;
            case 0x4206: alu.WriteDivB(value); return 0;
            case 0x4207:
                regs.HTime = (ushort)((regs.HTime & 0x100) | value);
                EvaluateIrq(immediate: true);
                timing.FastLimitHClock = 0;
                return 0;
            case 0x4208:
                regs.HTime = (ushort)((regs.HTime & 0x0FF) | ((value & 1) << 8));
                EvaluateIrq(immediate: true);
                timing.FastLimitHClock = 0;
                return 0;
            case 0x4209:
                regs.VTime = (ushort)((regs.VTime & 0x100) | value);
                EvaluateIrq(immediate: true);
                timing.FastLimitHClock = 0;
                return 0;
            case 0x420A:
                regs.VTime = (ushort)((regs.VTime & 0x0FF) | ((value & 1) << 8));
                EvaluateIrq(immediate: true);
                timing.FastLimitHClock = 0;
                return 0;
            case 0x420B: return value;
            case 0x420C: regs.HdmaEnable = value; return 0;
            case 0x420D: regs.FastRom = (value & 1) != 0; return 0;
            default: return 0;
        }
    }

    private void WriteNmitimen(byte value)
    {
        regs.NmiEnabled = (value & 0b1000_0000) != 0;
        regs.IrqMode = (byte)((value >> 4) & 0b11);
        regs.AutoJoypad = (value & 0b0000_0001) != 0;
        UpdateNmiEdge(6);

        if (regs.IrqMode == 0)
        {
            regs.IrqFlag = false;
            regs.IrqPrevTest = false;
            timing.IrqFlagDelay = 0;
            timing.IrqLineDelay = 0;
            cpuState.IrqPending = false;
        }
        else EvaluateIrq(immediate: true);

        timing.FastLimitHClock = 0;
    }

    private byte ReadRdnmi(byte openBus, SnesPpu ppu)
    {
        byte result = (byte)((regs.NmiFlag ? 0b1000_0000 : 0) | (openBus & 0b0111_0000) | 0x02);
        int vBlankStart = ppu.Overscan ? 240 : 225;

        if (timing.Scanline != vBlankStart || timing.HClock > 4)
        {
            regs.NmiFlag = false;
            regs.NmiPrevLine = false;
        }

        return result;
    }

    private byte ReadTimeup(byte openBus)
    {
        byte result = (byte)((regs.IrqFlag ? 0b1000_0000 : 0) | (openBus & 0b0111_1111));

        if (timing.IrqLineDelay == 0)
        {
            regs.IrqFlag = false;
            cpuState.IrqPending = false;
        }

        return result;
    }

    private byte ReadHvbjoy(byte openBus)
    {
        byte value = (byte)(openBus & 0b0011_1110);
        if (timing.InVBlank) value |= 0b1000_0000;
        if (InHBlank) value |= 0b0100_0000;
        if (timing.AutoJoypadRemaining > 0) value |= 0b0000_0001;
        return value;
    }
}
