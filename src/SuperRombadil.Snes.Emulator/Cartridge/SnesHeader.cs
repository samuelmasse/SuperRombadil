namespace SuperRombadil;

public readonly struct SnesHeader(
    string title,
    SnesMappingMode mappingMode,
    byte romType,
    int sramSize,
    bool hasBattery,
    bool fastRom)
{
    private const int HeaderSize = 0x40;
    private const int SmcHeaderSize = 0x200;

    public string Title => title;
    public SnesMappingMode MappingMode => mappingMode;
    public byte RomType => romType;
    public int SramSize => sramSize;
    public bool HasBattery => hasBattery;
    public bool FastRom => fastRom;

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
            return (romOffset, new(string.Empty, SnesMappingMode.LoRom, 0, 0, false, false));

        return (romOffset, ReadHeader(rom.Slice(offset, HeaderSize), mode));
    }

    private static SnesHeader ReadHeader(ReadOnlySpan<byte> header, SnesMappingMode mode)
    {
        string title = Encoding.ASCII.GetString(header[..21]).TrimEnd();
        byte mapByte = header[0x15];
        byte romType = header[0x16];
        byte ramSizeCode = header[0x18];
        int sramSize = ramSizeCode == 0 || ramSizeCode > 12 ? 0 : 1024 << ramSizeCode;
        bool hasBattery = IsBatteryBacked(romType) && sramSize > 0;
        bool fastRom = (mapByte & 0x10) != 0;

        return new(title, mode, romType, sramSize, hasBattery, fastRom);
    }

    private static bool IsBatteryBacked(byte romType) => romType is
        0x02 or 0x05 or 0x06 or 0x09 or 0x0A or 0x15 or 0x1A or 0x25 or 0x35 or 0x36 or 0xE5 or 0xF5;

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
        byte expectedLow = mode switch
        {
            SnesMappingMode.LoRom => 0x00,
            SnesMappingMode.HiRom => 0x01,
            SnesMappingMode.ExHiRom => 0x05,
            _ => 0x00,
        };

        if ((mapByte & 0x20) != 0)
            score += 2;

        if ((mapByte & 0x0F) == expectedLow)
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
