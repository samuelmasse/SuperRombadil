namespace SuperRombadil;

internal class SnesTestRomRunner
{
    private readonly byte[] framebuffer = new byte[SnesPpu.ScreenWidth * SnesPpu.ScreenHeight * 4];
    private readonly List<short> samples = [];
    private readonly SnesEmulator emulator;

    private SnesTestRomRunner(byte[] rom) => emulator = new SnesEmulator(rom, framebuffer, samples);

    public SnesEmulator Emulator => emulator;
    public byte[] Framebuffer => framebuffer;
    public ushort BackdropColor => emulator.Ppu.Memory.Cgram[0];

    public static SnesTestRomRunner Load(string relativePath)
    {
        string path = Path.Join(AppContext.BaseDirectory, "roms", relativePath);
        return new SnesTestRomRunner(File.ReadAllBytes(path));
    }

    public void StepFrame()
    {
        emulator.StepFrame();
        samples.Clear();
    }

    public void StepFrames(int count)
    {
        for (int i = 0; i < count; i++)
            StepFrame();
    }

    public byte ReadStat77() => emulator.Ppu.ReadRegister(0x3E, 0, 0, 0);

    public string ExtractBgAscii(int bg)
    {
        int mapBase = emulator.Ppu.State.Bgs[bg].TilemapBase & 0x7FFF;
        ushort[] vram = emulator.Ppu.Memory.Vram;
        char[] chars = new char[1024];

        for (int i = 0; i < chars.Length; i++)
        {
            int c = vram[(mapBase + i) & 0x7FFF] & 0xFF;
            chars[i] = c is >= 32 and < 127 ? (char)c : ' ';
        }

        return new string(chars);
    }

    public string ExtractVramAscii(int start, int length)
    {
        ushort[] vram = emulator.Ppu.Memory.Vram;
        char[] chars = new char[length];

        for (int i = 0; i < length; i++)
        {
            int c = vram[(start + i) & 0x7FFF] & 0xFF;
            chars[i] = c is >= 32 and < 127 ? (char)c : ' ';
        }

        return new string(chars);
    }

    public int CountNonBlackPixels(int xStart, int xEnd, int yStart, int yEnd)
    {
        int count = 0;

        for (int y = yStart; y < yEnd; y++)
        {
            for (int x = xStart; x < xEnd; x++)
            {
                int i = (y * SnesPpu.ScreenWidth + x) * 4;

                if (framebuffer[i] != 0 || framebuffer[i + 1] != 0 || framebuffer[i + 2] != 0)
                    count++;
            }
        }

        return count;
    }
}
