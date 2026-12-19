namespace SuperRombadil;

public class SnesObc1(SnesCartridge cartridge) : ISnesCoprocessor
{
    public bool IrqPending => false;
    public bool NmiPending => false;

    public void Reset()
    {
        byte[] sram = cartridge.Sram;

        if (sram.Length >= 0x2000)
        {
            sram[0x1FF5] = 0;
            sram[0x1FF6] = 0;
            sram[0x1FF7] = 0;
        }
    }

    public void ClearNmi()
    {
    }

    public void Step(int masterCycles)
    {
    }

    public void ObserveDmaRegister(ushort addr, byte value)
    {
    }

    public void SaveState(BinaryWriter w)
    {
    }

    public void LoadState(BinaryReader r)
    {
    }

    public bool TryReadDma(byte bank, ushort addr, byte openBus, out byte value) => TryRead(bank, addr, openBus, out value);

    public bool TryRead(byte bank, ushort addr, byte openBus, out byte value)
    {
        if (!IsObc1Range(bank, addr))
        {
            value = 0;
            return false;
        }

        byte[] sram = cartridge.Sram;
        int offset = addr & 0x1FFF;
        int baseAddr = (sram[0x1FF5] & 1) != 0 ? 0x1800 : 0x1C00;
        int index = sram[0x1FF6] & 0x7F;

        value = offset switch
        {
            0x1FF0 or 0x1FF1 or 0x1FF2 or 0x1FF3 => sram[baseAddr + (index << 2) + (offset & 3)],
            0x1FF4 => sram[baseAddr + 0x200 + (index >> 2)],
            _ => sram[offset],
        };

        return true;
    }

    public bool TryWrite(byte bank, ushort addr, byte value)
    {
        if (!IsObc1Range(bank, addr))
            return false;

        byte[] sram = cartridge.Sram;
        int offset = addr & 0x1FFF;
        int baseAddr = (sram[0x1FF5] & 1) != 0 ? 0x1800 : 0x1C00;
        int index = sram[0x1FF6] & 0x7F;

        switch (offset)
        {
            case 0x1FF0:
            case 0x1FF1:
            case 0x1FF2:
            case 0x1FF3:
                sram[baseAddr + (index << 2) + (offset & 3)] = value;
                break;
            case 0x1FF4:
                int hiAddr = baseAddr + 0x200 + (index >> 2);
                int shift = (index & 3) << 1;
                sram[hiAddr] = (byte)((sram[hiAddr] & ~(0b11 << shift)) | ((value & 0b11) << shift));
                break;
            default:
                sram[offset] = value;
                break;
        }

        cartridge.MarkBatterySaveDirty();
        return true;
    }

    private static bool IsObc1Range(byte bank, ushort addr) =>
        ((bank & 0x7F) < 0x40) && addr is >= 0x6000 and <= 0x7FFF;
}
