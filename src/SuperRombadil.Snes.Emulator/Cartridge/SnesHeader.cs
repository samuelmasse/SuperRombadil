namespace SuperRombadil;

public readonly struct SnesHeader(
    string title,
    SnesMappingMode mappingMode,
    SnesChipType chipType,
    byte romType,
    int sramSize,
    bool hasBattery,
    bool fastRom)
{
    private const int HeaderSize = 0x40;
    private const int SmcHeaderSize = 0x200;

    public string Title => title;
    public SnesMappingMode MappingMode => mappingMode;
    public SnesChipType ChipType => chipType;
    public byte RomType => romType;
    public int SramSize => sramSize;
    public bool HasBattery => hasBattery;
    public bool FastRom => fastRom;

    public string FormatHardwareSummary()
    {
        string map = mappingMode switch
        {
            SnesMappingMode.HiRom => "HiROM",
            SnesMappingMode.ExHiRom => "ExHiROM",
            _ => "LoROM",
        };
        string? chip = chipType switch
        {
            SnesChipType.Obc1 => "OBC1",
            SnesChipType.Cx4 => "CX4",
            SnesChipType.Dsp1 => "DSP-1",
            SnesChipType.Dsp1B => "DSP-1B",
            SnesChipType.Dsp2 => "DSP-2",
            SnesChipType.Dsp4 => "DSP-4",
            SnesChipType.Sdd1 => "S-DD1",
            SnesChipType.SuperFx => "Super FX",
            SnesChipType.Sa1 => "SA-1",
            SnesChipType.Spc7110 => "SPC7110",
            _ => null,
        };
        return chip != null ? $"{map} · {chip}" : map;
    }

    public static string? GetRequiredFirmwareName(SnesChipType chipType) => chipType switch
    {
        SnesChipType.Dsp1 => "dsp1.rom",
        SnesChipType.Dsp1B => "dsp1b.rom",
        SnesChipType.Dsp2 => "dsp2.rom",
        SnesChipType.Dsp4 => "dsp4.rom",
        _ => null,
    };

    public static bool TryValidate(ReadOnlySpan<byte> data, out SnesHeader header, [NotNullWhen(false)] out string? error)
    {
        int romOffset = (data.Length & 0x3FF) == SmcHeaderSize ? SmcHeaderSize : 0;

        if (data.Length - romOffset < 0x8000)
        {
            header = default;
            error = "SNES ROM image is too small (minimum 32 KB).";
            return false;
        }

        (_, header) = Parse(data);
        error = null;
        return true;
    }

    public static (int RomOffset, SnesHeader Header) Parse(ReadOnlySpan<byte> data)
    {
        int romOffset = (data.Length & 0x3FF) == SmcHeaderSize ? SmcHeaderSize : 0;
        ReadOnlySpan<byte> rom = data[romOffset..];

        int loScore = ScoreHeader(rom, 0x7FC0, SnesMappingMode.LoRom);
        int hiScore = ScoreHeader(rom, 0xFFC0, SnesMappingMode.HiRom);
        int exHiScore = ScoreHeader(rom, 0x40FFC0, SnesMappingMode.ExHiRom);

        SnesMappingMode mode = SnesMappingMode.LoRom;
        int offset = 0x7FC0;
        int bestScore = loScore;

        if (hiScore > bestScore)
        {
            bestScore = hiScore;
            mode = SnesMappingMode.HiRom;
            offset = 0xFFC0;
        }

        if (exHiScore > bestScore)
        {
            mode = SnesMappingMode.ExHiRom;
            offset = 0x40FFC0;
        }

        if (offset + HeaderSize > rom.Length)
            return (romOffset, new(string.Empty, SnesMappingMode.LoRom, SnesChipType.None, 0, 0, false, false));

        return (romOffset, ReadHeader(rom, offset, mode));
    }

    private static SnesHeader ReadHeader(ReadOnlySpan<byte> rom, int offset, SnesMappingMode mode)
    {
        ReadOnlySpan<byte> header = rom.Slice(offset, HeaderSize);
        string title = Encoding.ASCII.GetString(header[..21]).TrimEnd();
        byte mapByte = header[0x15];
        byte romType = header[0x16];
        byte ramSizeCode = header[0x18];
        byte makerCode = header[0x1A];
        byte extRamCode = makerCode == 0x33 && offset >= 3 ? rom[offset - 3] : (byte)0;
        byte chipSubType = makerCode == 0x33 && offset >= 1 ? rom[offset - 1] : (byte)0;

        SnesChipType chipType = DetectChip(title, mode, mapByte, romType, chipSubType);
        int sramSize = ComputeSramSize(chipType, ramSizeCode, extRamCode);
        bool hasBattery = IsBatteryBacked(romType) && sramSize > 0;
        bool fastRom = (mapByte & 0x10) != 0;

        return new(title, mode, chipType, romType, sramSize, hasBattery, fastRom);
    }

    private static SnesChipType DetectChip(string title, SnesMappingMode mode, byte mapByte, byte romType, byte subType)
    {
        if (romType == 0xF3 && (subType == 0x10 || subType == 0x00))
            return SnesChipType.Cx4;

        if (romType is 0xF5 or 0xF9 && mapByte == 0x3A)
            return SnesChipType.Spc7110;

        if (romType == 0x25)
            return SnesChipType.Obc1;

        if (romType is 0x43 or 0x45)
            return SnesChipType.Sdd1;

        if (romType is 0x13 or 0x14 or 0x15 or 0x1A)
            return SnesChipType.SuperFx;

        if (romType is 0x32 or 0x34 or 0x35)
            return SnesChipType.Sa1;

        if (romType is 0x03 or 0x04 or 0x05)
        {
            if (title.Equals("DUNGEON MASTER", StringComparison.OrdinalIgnoreCase))
                return SnesChipType.Dsp2;

            if (title.Equals("TOP GEAR 3000", StringComparison.OrdinalIgnoreCase))
                return SnesChipType.Dsp4;

            if (mode == SnesMappingMode.LoRom && title.Equals("PILOTWINGS", StringComparison.OrdinalIgnoreCase))
                return SnesChipType.Dsp1;

            return SnesChipType.Dsp1B;
        }

        return SnesChipType.None;
    }

    private static int ComputeSramSize(SnesChipType chipType, byte ramSizeCode, byte extRamCode)
    {
        if (chipType == SnesChipType.SuperFx)
        {
            int expSize = extRamCode is >= 1 and <= 12 ? 1024 << extRamCode : 0;
            return expSize > 0 ? expSize : 32768;
        }

        return ramSizeCode == 0 || ramSizeCode > 12 ? 0 : 1024 << ramSizeCode;
    }

    private static bool IsBatteryBacked(byte romType) => romType is
        0x02 or 0x05 or 0x06 or 0x09 or 0x0A or 0x15 or 0x1A or 0x25 or 0x35 or 0x36 or 0x45 or 0xE5 or 0xF5 or 0xF9;

    private static int ScoreHeader(ReadOnlySpan<byte> rom, int offset, SnesMappingMode mode)
    {
        if (offset + HeaderSize > rom.Length)
            return int.MinValue;

        ReadOnlySpan<byte> h = rom.Slice(offset, HeaderSize);
        int score = 0;
        ushort resetVector = (ushort)(h[0x3C] | (h[0x3D] << 8));

        if (resetVector < 0x8000)
            return -1000;

        byte mapByte = h[0x15];
        byte mapLow = (byte)(mapByte & 0x0F);

        if ((mapByte & 0x20) != 0)
            score += 2;

        bool mapMatches = mode switch
        {
            SnesMappingMode.LoRom => mapLow is 0x00 or 0x02 or 0x03,
            SnesMappingMode.HiRom => mapLow is 0x01 or 0x0A,
            SnesMappingMode.ExHiRom => mapLow == 0x05,
            _ => false,
        };

        if (mapMatches)
            score += 4;

        ushort complement = (ushort)(h[0x1C] | (h[0x1D] << 8));
        ushort checksum = (ushort)(h[0x1E] | (h[0x1F] << 8));

        if ((ushort)(complement + checksum) == 0xFFFF && checksum != 0)
            score += 8;

        if (h[0x1A] == 0x33)
            score += 2;

        if (h[0x17] <= 0x0D)
            score += 1;

        if (h[0x18] <= 0x08)
            score += 1;

        score += CountPrintableTitleBytes(h[..21]) >= 16 ? 2 : -2;
        return score;
    }

    private static int CountPrintableTitleBytes(ReadOnlySpan<byte> title)
    {
        int count = 0;

        for (int i = 0; i < title.Length; i++)
        {
            if (title[i] is >= 0x20 and <= 0x7E)
                count++;
        }

        return count;
    }
}
