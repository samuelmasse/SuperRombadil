namespace SuperRombadil;

public class SnesSpc7110Decompressor(Func<uint, byte> readDataRom)
{
    private static readonly byte[] EvoProb =
    [
        0x5A, 0x25, 0x11, 0x08, 0x03, 0x01,
        0x5A, 0x3F, 0x2C, 0x20, 0x17, 0x11, 0x0C, 0x09, 0x07, 0x05, 0x04, 0x03, 0x02,
        0x5A, 0x48, 0x3A, 0x2E, 0x26, 0x1F, 0x19, 0x15, 0x11, 0x0E, 0x0B, 0x09, 0x08, 0x07, 0x05, 0x04, 0x04, 0x03, 0x02, 0x02,
        0x58, 0x4D, 0x43, 0x3B, 0x34, 0x2E, 0x29, 0x25,
        0x56, 0x4F, 0x47, 0x41, 0x3C, 0x37,
    ];

    private static readonly byte[] EvoMps =
    [
        1, 2, 3, 4, 5, 5,
        7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 5,
        20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36, 37, 38, 5,
        40, 41, 42, 43, 44, 45, 46, 24,
        48, 49, 50, 51, 52, 43,
    ];

    private static readonly byte[] EvoLps =
    [
        1, 6, 8, 10, 12, 15,
        7, 19, 21, 22, 23, 25, 26, 28, 29, 31, 32, 34, 35,
        20, 39, 40, 42, 44, 45, 46, 25, 26, 26, 27, 28, 29, 30, 31, 33, 33, 34, 35, 36,
        39, 47, 48, 49, 50, 51, 44, 45,
        47, 47, 48, 49, 50, 51,
    ];

    private readonly byte[] ctxPred = new byte[75];
    private readonly byte[] ctxSwap = new byte[75];
    private DecompState state;
    private uint result;

    public int Bpp => state.Bpp;
    public uint Result => result;

    public void SaveState(BinaryWriter w)
    {
        w.Write(ctxPred);
        w.Write(ctxSwap);
        w.Write(state.Bpp);
        w.Write(state.Offset);
        w.Write(state.Bits);
        w.Write(state.Range);
        w.Write(state.Input);
        w.Write(state.Output);
        w.Write(state.Pixels);
        w.Write(state.Colormap);
        w.Write(result);
    }

    public void LoadState(BinaryReader r)
    {
        SnesStateCodec.ReadBytes(r, ctxPred);
        SnesStateCodec.ReadBytes(r, ctxSwap);
        state.Bpp = r.ReadInt32();
        state.Offset = r.ReadUInt32();
        state.Bits = r.ReadInt32();
        state.Range = r.ReadUInt16();
        state.Input = r.ReadUInt16();
        state.Output = r.ReadByte();
        state.Pixels = r.ReadUInt64();
        state.Colormap = r.ReadUInt64();
        result = r.ReadUInt32();
    }

    public void Initialize(int mode, uint origin)
    {
        ctxPred.AsSpan().Clear();
        ctxSwap.AsSpan().Clear();
        state = default;
        state.Bpp = 1 << mode;
        state.Offset = origin;
        state.Bits = 8;
        state.Range = 0x100;
        byte b0 = readDataRom(state.Offset++);
        byte b1 = readDataRom(state.Offset++);
        state.Input = (ushort)((b0 << 8) | b1);
        state.Colormap = 0xFEDCBA9876543210UL;
        result = 0;
    }

    public void Decode()
    {
        for (int pixel = 0; pixel < 8; pixel++)
            DecodePixel(pixel);

        result = state.Bpp switch
        {
            1 => (uint)state.Pixels,
            2 => Deinterleave(state.Pixels, 16),
            _ => Deinterleave(Deinterleave(state.Pixels, 32), 32),
        };
    }

    private void DecodePixel(int pixel)
    {
        ulong map = state.Colormap;
        int diff = 0;

        if (state.Bpp > 1)
            (map, diff) = PrepareColorMap();

        for (int plane = 0; plane < state.Bpp; plane++)
            DecodeBit(pixel, plane, diff);

        int index = state.Output & ((1 << state.Bpp) - 1);

        if (state.Bpp == 1)
            index ^= (int)((state.Pixels >> 15) & 1);

        state.Pixels = (state.Pixels << state.Bpp) | ((map >> (4 * index)) & 0x0F);
    }

    private (ulong Map, int Diff) PrepareColorMap()
    {
        uint pa = state.Bpp == 2 ? (uint)((state.Pixels >> 2) & 3) : (uint)(state.Pixels & 15);
        uint pb = state.Bpp == 2 ? (uint)((state.Pixels >> 14) & 3) : (uint)((state.Pixels >> 28) & 15);
        uint pc = state.Bpp == 2 ? (uint)((state.Pixels >> 16) & 3) : (uint)((state.Pixels >> 32) & 15);

        int diff = 0;

        if (pa != pb || pb != pc)
        {
            uint match = pa ^ pb ^ pc;
            diff = 4;

            if ((match ^ pc) == 0) diff = 3;
            if ((match ^ pb) == 0) diff = 2;
            if ((match ^ pa) == 0) diff = 1;
        }

        state.Colormap = MoveToFront(state.Colormap, pa);
        ulong map = MoveToFront(state.Colormap, pc);
        map = MoveToFront(map, pb);
        map = MoveToFront(map, pa);
        return (map, diff);
    }

    private void DecodeBit(int pixel, int plane, int diff)
    {
        int bit = state.Bpp > 1 ? 1 << plane : 1 << (pixel & 3);
        int history = (bit - 1) & state.Output;
        int set = 0;

        if (state.Bpp == 1)
            set = pixel >= 4 ? 1 : 0;
        else if (state.Bpp == 2 || (plane >= 2 && history <= 1))
            set = diff;

        int ctxIndex = (set * 15) + bit + history - 1;
        byte pred = ctxPred[ctxIndex];
        byte prob = EvoProb[pred];
        byte lpsOffset = (byte)(state.Range - prob);
        bool isLps = state.Input >= (ushort)(lpsOffset << 8);

        state.Output = (byte)((state.Output << 1) | ((isLps ? 1 : 0) ^ ctxSwap[ctxIndex]));

        if (!isLps)
        {
            state.Range = lpsOffset;
        }
        else
        {
            state.Range = (ushort)(state.Range - lpsOffset);
            state.Input = (ushort)(state.Input - (lpsOffset << 8));
        }

        while (state.Range <= 0x7F)
        {
            ctxPred[ctxIndex] = isLps ? EvoLps[pred] : EvoMps[pred];
            state.Range <<= 1;
            state.Input <<= 1;

            if (--state.Bits == 0)
            {
                state.Bits = 8;
                state.Input |= readDataRom(state.Offset++);
            }
        }

        if (isLps && prob > 0x55)
            ctxSwap[ctxIndex] ^= 1;
    }

    private static ulong MoveToFront(ulong list, uint nibble)
    {
        ulong mask = ~0x0FUL;

        for (int n = 0; n < 64; n += 4, mask <<= 4)
        {
            if (((list >> n) & 0x0F) == nibble)
                return (list & mask) + ((list << 4) & ~mask) + nibble;
        }

        return list;
    }

    private static uint Deinterleave(ulong data, int bits)
    {
        data &= (1UL << bits) - 1;
        data = 0x5555555555555555UL & ((data << bits) | (data >> 1));
        data = 0x3333333333333333UL & (data | (data >> 1));
        data = 0x0F0F0F0F0F0F0F0FUL & (data | (data >> 2));
        data = 0x00FF00FF00FF00FFUL & (data | (data >> 4));
        data = 0x0000FFFF0000FFFFUL & (data | (data >> 8));
        return (uint)(data | (data >> 16));
    }

    private struct DecompState
    {
        public int Bpp;
        public uint Offset;
        public int Bits;
        public ushort Range;
        public ushort Input;
        public byte Output;
        public ulong Pixels;
        public ulong Colormap;
    }
}
