namespace SuperRombadil;

public class SnesSdd1Tables
{
    public readonly int[] BitCount = new int[8];
    public readonly bool[] BitIsMps = new bool[8];
    public readonly ushort[] PrevBits = new ushort[8];
    public readonly byte[] CtxState = new byte[32];
    public readonly byte[] CtxMps = new byte[32];

    public void Clear()
    {
        BitCount.AsSpan().Clear();
        BitIsMps.AsSpan().Clear();
        PrevBits.AsSpan().Clear();
        CtxState.AsSpan().Clear();
        CtxMps.AsSpan().Clear();
    }
}

public class SnesSdd1Decompressor(Func<int, byte> readRomByte)
{
    private static readonly byte[] EvoCodeSize =
    [
        0, 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3,
        4, 4, 5, 5, 6, 6, 7, 7, 0, 1, 2, 3, 4, 5, 6, 7,
    ];

    private static readonly byte[] EvoMpsNext =
    [
        25, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17,
        18, 19, 20, 21, 22, 23, 24, 24, 26, 27, 28, 29, 30, 31, 32, 24,
    ];

    private static readonly byte[] EvoLpsNext =
    [
        25, 1, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15,
        16, 17, 18, 19, 20, 21, 22, 23, 1, 2, 4, 8, 12, 16, 18, 22,
    ];

    private static readonly byte[] RunTable =
    [
        128, 64, 96, 32, 112, 48, 80, 16, 120, 56, 88, 24, 104, 40, 72, 8,
        124, 60, 92, 28, 108, 44, 76, 12, 116, 52, 84, 20, 100, 36, 68, 4,
        126, 62, 94, 30, 110, 46, 78, 14, 118, 54, 86, 22, 102, 38, 70, 6,
        122, 58, 90, 26, 106, 42, 74, 10, 114, 50, 82, 18, 98, 34, 66, 2,
        127, 63, 95, 31, 111, 47, 79, 15, 119, 55, 87, 23, 103, 39, 71, 7,
        123, 59, 91, 27, 107, 43, 75, 11, 115, 51, 83, 19, 99, 35, 67, 3,
        125, 61, 93, 29, 109, 45, 77, 13, 117, 53, 85, 21, 101, 37, 69, 5,
        121, 57, 89, 25, 105, 41, 73, 9, 113, 49, 81, 17, 97, 33, 65, 1,
    ];

    private readonly SnesSdd1Tables tables = new();
    private DecompState state;
    private int srcAddr;
    private ushort input;
    private int validBits;

    public void SaveState(BinaryWriter w)
    {
        SnesStateCodec.WriteArray(w, tables.BitCount);
        SnesStateCodec.WriteArray(w, tables.BitIsMps);
        SnesStateCodec.WriteArray(w, tables.PrevBits);
        w.Write(tables.CtxState);
        w.Write(tables.CtxMps);
        w.Write(state.NumPlanes);
        w.Write(state.HighMask);
        w.Write(state.LowMask);
        w.Write(state.Plane);
        w.Write(state.Yloc);
        w.Write(state.Raw);
        w.Write(srcAddr);
        w.Write(input);
        w.Write(validBits);
    }

    public void LoadState(BinaryReader r)
    {
        SnesStateCodec.ReadArray(r, tables.BitCount);
        SnesStateCodec.ReadArray(r, tables.BitIsMps);
        SnesStateCodec.ReadArray(r, tables.PrevBits);
        SnesStateCodec.ReadBytes(r, tables.CtxState);
        SnesStateCodec.ReadBytes(r, tables.CtxMps);
        state.NumPlanes = r.ReadInt32();
        state.HighMask = r.ReadInt32();
        state.LowMask = r.ReadInt32();
        state.Plane = r.ReadInt32();
        state.Yloc = r.ReadInt32();
        state.Raw = r.ReadByte();
        srcAddr = r.ReadInt32();
        input = r.ReadUInt16();
        validBits = r.ReadInt32();
    }

    public void Init(int startAddr24)
    {
        srcAddr = startAddr24;
        byte b0 = NextSrcByte();
        byte b1 = NextSrcByte();

        state = default;
        state.NumPlanes = (b0 & 0xC0) switch
        {
            0x00 => 2,
            0x40 => 8,
            0x80 => 4,
            _ => 0,
        };

        (state.HighMask, state.LowMask) = (b0 & 0x30) switch
        {
            0x00 => (0x01C0, 0x0001),
            0x10 => (0x0180, 0x0001),
            0x20 => (0x00C0, 0x0001),
            _ => (0x0180, 0x0003),
        };

        input = (ushort)((b0 << 11) | (b1 << 3));
        validBits = 5;
        tables.Clear();
    }

    public byte ReadByte()
    {
        if (state.NumPlanes == 0)
        {
            state.Raw = 0;

            for (int p = 0; p < 8; p++)
                GetBit(p);

            return state.Raw;
        }

        if ((state.Plane & 1) == 0)
        {
            for (int i = 0; i < 8; i++)
            {
                GetBit(state.Plane);
                GetBit(state.Plane + 1);
            }

            byte evenByte = (byte)tables.PrevBits[state.Plane];
            state.Plane++;
            return evenByte;
        }

        byte oddByte = (byte)tables.PrevBits[state.Plane];
        state.Plane--;
        state.Yloc++;

        if (state.Yloc == 8)
        {
            state.Yloc = 0;
            state.Plane = (state.Plane + 2) & (state.NumPlanes - 1);
        }

        return oddByte;
    }

    private void GetBit(int plane)
    {
        int prev = tables.PrevBits[plane];
        int ctx = ((plane & 1) << 4) | ((prev & state.HighMask) >> 5) | (prev & state.LowMask);
        int bit = ProbGetBit(ctx);
        tables.PrevBits[plane] = (ushort)((prev << 1) | bit);

        if (state.NumPlanes == 0)
            state.Raw = (byte)((state.Raw >> 1) | (bit << 7));
    }

    private int ProbGetBit(int ctx)
    {
        byte s = tables.CtxState[ctx];
        int codeSize = EvoCodeSize[s];

        if (tables.BitCount[codeSize] == 0)
            FetchCodeword(codeSize);

        byte bit = tables.CtxMps[ctx];
        tables.BitCount[codeSize]--;

        if (tables.BitCount[codeSize] == 0)
        {
            if (tables.BitIsMps[codeSize])
            {
                tables.CtxState[ctx] = EvoMpsNext[s];
            }
            else
            {
                tables.CtxState[ctx] = EvoLpsNext[s];
                bit ^= 1;

                if (s < 2)
                    tables.CtxMps[ctx] = bit;
            }
        }

        return bit;
    }

    private void FetchCodeword(int codeSize)
    {
        if (validBits == 0)
        {
            input |= NextSrcByte();
            validBits = 8;
        }

        input = (ushort)(input << 1);
        validBits--;

        if ((input & 0x8000) == 0)
        {
            tables.BitCount[codeSize] = 1 << codeSize;
            tables.BitIsMps[codeSize] = true;
            return;
        }

        int tmp = ((input >> 8) & 0x7F) | (0x7F >> codeSize);
        input = (ushort)(input << codeSize);
        validBits -= codeSize;

        if (validBits < 0)
        {
            input |= (ushort)(NextSrcByte() << -validBits);
            validBits += 8;
        }

        tables.BitCount[codeSize] = RunTable[tmp];
        tables.BitIsMps[codeSize] = false;
    }

    private byte NextSrcByte()
    {
        byte b = readRomByte(srcAddr);
        srcAddr = (srcAddr + 1) & 0xFFFFFF;
        return b;
    }

    private struct DecompState
    {
        public int NumPlanes;
        public int HighMask;
        public int LowMask;
        public int Plane;
        public int Yloc;
        public byte Raw;
    }
}
