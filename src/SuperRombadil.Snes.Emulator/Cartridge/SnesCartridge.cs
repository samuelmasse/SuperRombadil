namespace SuperRombadil;

public class SnesCartridge
{
    private readonly byte[] rom;
    private readonly byte[] sram;
    private readonly SnesHeader header;
    private readonly int romBasePow2;
    private readonly int romRemainder;
    private readonly ISnesCoprocessor? coprocessor;
    private bool batterySaveDirty;

    public SnesHeader Header => header;
    public byte[] Rom => rom;
    public byte[] Sram => sram;
    public bool RomIsPow2 => romRemainder == 0 && rom.Length > 0;
    public int RomMask => romBasePow2 - 1;
    public int BatterySaveSize => header.HasBattery ? sram.Length : 0;
    public bool BatterySaveDirty => batterySaveDirty;
    public bool HasCoprocessor => coprocessor != null;
    public bool IrqPending => coprocessor != null && coprocessor.IrqPending;
    public bool NmiPending => coprocessor != null && coprocessor.NmiPending;

    public SnesCartridge(ReadOnlySpan<byte> data)
        : this(data, null)
    {
    }

    public SnesCartridge(ReadOnlySpan<byte> data, Func<string, byte[]?>? firmwareLoader)
    {
        var (romOffset, parsed) = SnesHeader.Parse(data);
        rom = [.. data[romOffset..]];
        header = parsed;
        sram = parsed.SramSize > 0 ? new byte[parsed.SramSize] : [];
        romBasePow2 = rom.Length > 0 ? (int)BitOperations.RoundUpToPowerOf2((uint)rom.Length) >> 1 : 0;

        if (rom.Length > 0 && BitOperations.IsPow2(rom.Length))
            romBasePow2 = rom.Length;

        romRemainder = rom.Length - romBasePow2;
        coprocessor = CreateCoprocessor(parsed.ChipType, firmwareLoader);
    }

    public void Reset() => coprocessor?.Reset();

    public void StepCoprocessor(int masterCycles) => coprocessor?.Step(masterCycles);

    public void ObserveDmaRegister(ushort addr, byte value) => coprocessor?.ObserveDmaRegister(addr, value);

    public void ClearNmi() => coprocessor?.ClearNmi();

    public void MarkBatterySaveDirty()
    {
        if (header.HasBattery)
            batterySaveDirty = true;
    }

    public void LoadBatterySave(ReadOnlySpan<byte> source)
    {
        if (!header.HasBattery)
            return;

        if (source.Length != sram.Length)
            throw new InvalidDataException($"Battery save has {source.Length} bytes; expected {sram.Length}.");

        source.CopyTo(sram);
        batterySaveDirty = false;
    }

    public void CopyBatterySave(Span<byte> destination)
    {
        if (!header.HasBattery)
            return;

        sram.CopyTo(destination);
    }

    public void MarkBatterySaveClean() => batterySaveDirty = false;

    public void SaveState(BinaryWriter w)
    {
        w.Write(sram.Length);
        w.Write(sram);
        coprocessor?.SaveState(w);
    }

    public void LoadState(BinaryReader r)
    {
        int savedLen = r.ReadInt32();

        if (savedLen != sram.Length)
            throw new InvalidDataException($"Saved SRAM length {savedLen} does not match {sram.Length}.");

        SnesStateCodec.ReadBytes(r, sram);

        if (header.HasBattery)
            batterySaveDirty = true;

        coprocessor?.LoadState(r);
    }

    public byte Read(byte bank, ushort addr, byte openBus)
    {
        if (coprocessor != null && coprocessor.TryRead(bank, addr, openBus, out byte copValue))
            return copValue;

        return ReadBase(bank, addr, openBus);
    }

    public byte ReadDma(byte bank, ushort addr, byte openBus)
    {
        if (coprocessor != null && coprocessor.TryReadDma(bank, addr, openBus, out byte copValue))
            return copValue;

        return ReadBase(bank, addr, openBus);
    }

    public void Write(byte bank, ushort addr, byte value)
    {
        if (coprocessor != null && coprocessor.TryWrite(bank, addr, value))
            return;

        if (sram.Length == 0)
            return;

        switch (header.MappingMode)
        {
            case SnesMappingMode.LoRom:
                WriteLoRomSram(bank, addr, value);
                break;
            case SnesMappingMode.HiRom:
            case SnesMappingMode.ExHiRom:
                WriteHiRomSram(bank, addr, value);
                break;
        }
    }

    public byte ReadRomMirrored(int offset) => ReadRom(offset);

    private ISnesCoprocessor? CreateCoprocessor(SnesChipType chipType, Func<string, byte[]?>? firmwareLoader) =>
        chipType switch
        {
            SnesChipType.Obc1 => new SnesObc1(this),
            SnesChipType.Cx4 => new SnesCx4(this),
            SnesChipType.Dsp1 or SnesChipType.Dsp1B or SnesChipType.Dsp2 or SnesChipType.Dsp4 =>
                new SnesUpd77C25(this, chipType, firmwareLoader),
            SnesChipType.Sdd1 => new SnesSdd1(this),
            SnesChipType.SuperFx => new SnesSuperFx(this),
            SnesChipType.Sa1 => new SnesSa1(this),
            SnesChipType.Spc7110 => new SnesSpc7110(this),
            _ => null,
        };

    private byte ReadBase(byte bank, ushort addr, byte openBus) => header.MappingMode switch
    {
        SnesMappingMode.LoRom => ReadLoRom(bank, addr, openBus),
        SnesMappingMode.HiRom => ReadHiRom(bank, addr, openBus),
        SnesMappingMode.ExHiRom => ReadExHiRom(bank, addr, openBus),
        _ => openBus,
    };

    private byte ReadLoRom(byte bank, ushort addr, byte openBus)
    {
        if (addr >= 0x8000)
            return ReadRom(((bank & 0x7F) << 15) | (addr & 0x7FFF));

        if (IsLoRomSram(bank, addr))
            return ReadSram(((bank & 0x0F) << 15) | (addr & 0x7FFF));

        if ((bank is >= 0x40 and <= 0x7D) || bank >= 0xC0)
            return ReadRom(((bank & 0x7F) << 15) | (addr & 0x7FFF));

        return openBus;
    }

    private byte ReadHiRom(byte bank, ushort addr, byte openBus)
    {
        if (addr >= 0x8000 || (bank is >= 0x40 and <= 0x7D) || bank >= 0xC0)
            return ReadRom(((bank & 0x3F) << 16) | addr);

        if (IsHiRomSram(bank, addr))
            return ReadSram(((bank & 0x1F) << 13) | (addr & 0x1FFF));

        return openBus;
    }

    private byte ReadExHiRom(byte bank, ushort addr, byte openBus)
    {
        if (addr >= 0x8000 || (bank is >= 0x40 and <= 0x7D) || bank >= 0xC0)
        {
            int highBit = bank < 0xC0 ? 0x400000 : 0;
            return ReadRom(highBit | ((bank & 0x3F) << 16) | addr);
        }

        if (IsHiRomSram(bank, addr))
            return ReadSram(((bank & 0x1F) << 13) | (addr & 0x1FFF));

        return openBus;
    }

    private bool IsLoRomSram(byte bank, ushort addr)
    {
        if (sram.Length == 0)
            return false;

        bool sramBank = (bank is >= 0x70 and <= 0x7D) || bank >= 0xF0;
        return sramBank && addr < 0x8000;
    }

    private bool IsHiRomSram(byte bank, ushort addr)
    {
        if (sram.Length == 0)
            return false;

        bool sramBank = (bank is >= 0x20 and <= 0x3F) || (bank is >= 0xA0 and <= 0xBF);
        return sramBank && addr is >= 0x6000 and <= 0x7FFF;
    }

    private void WriteLoRomSram(byte bank, ushort addr, byte value)
    {
        if (!IsLoRomSram(bank, addr))
            return;

        WriteSram(((bank & 0x0F) << 15) | (addr & 0x7FFF), value);
    }

    private void WriteHiRomSram(byte bank, ushort addr, byte value)
    {
        if (!IsHiRomSram(bank, addr))
            return;

        WriteSram(((bank & 0x1F) << 13) | (addr & 0x1FFF), value);
    }

    private byte ReadRom(int offset)
    {
        if (rom.Length == 0)
            return 0;

        return rom[MirrorOffset(offset)];
    }

    private int MirrorOffset(int offset)
    {
        if (romRemainder == 0)
            return offset & (romBasePow2 - 1);

        int wrapped = offset & ((romBasePow2 << 1) - 1);
        return wrapped < romBasePow2 ? wrapped : romBasePow2 + ((wrapped - romBasePow2) % romRemainder);
    }

    private byte ReadSram(int offset) => sram[offset & (sram.Length - 1)];

    private void WriteSram(int offset, byte value)
    {
        int index = offset & (sram.Length - 1);

        if (sram[index] == value)
            return;

        sram[index] = value;

        if (header.HasBattery)
            batterySaveDirty = true;
    }
}
