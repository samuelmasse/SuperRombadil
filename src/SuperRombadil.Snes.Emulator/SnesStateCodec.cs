namespace SuperRombadil;

public static class SnesStateCodec
{
    public static void WriteArray(BinaryWriter w, ReadOnlySpan<ushort> data)
    {
        for (int i = 0; i < data.Length; i++)
            w.Write(data[i]);
    }

    public static void ReadArray(BinaryReader r, Span<ushort> data)
    {
        for (int i = 0; i < data.Length; i++)
            data[i] = r.ReadUInt16();
    }

    public static void WriteArray(BinaryWriter w, ReadOnlySpan<short> data)
    {
        for (int i = 0; i < data.Length; i++)
            w.Write(data[i]);
    }

    public static void ReadArray(BinaryReader r, Span<short> data)
    {
        for (int i = 0; i < data.Length; i++)
            data[i] = r.ReadInt16();
    }

    public static void WriteArray(BinaryWriter w, ReadOnlySpan<int> data)
    {
        for (int i = 0; i < data.Length; i++)
            w.Write(data[i]);
    }

    public static void ReadArray(BinaryReader r, Span<int> data)
    {
        for (int i = 0; i < data.Length; i++)
            data[i] = r.ReadInt32();
    }

    public static void WriteArray(BinaryWriter w, ReadOnlySpan<uint> data)
    {
        for (int i = 0; i < data.Length; i++)
            w.Write(data[i]);
    }

    public static void ReadArray(BinaryReader r, Span<uint> data)
    {
        for (int i = 0; i < data.Length; i++)
            data[i] = r.ReadUInt32();
    }

    public static void WriteArray(BinaryWriter w, ReadOnlySpan<bool> data)
    {
        for (int i = 0; i < data.Length; i++)
            w.Write(data[i]);
    }

    public static void ReadArray(BinaryReader r, Span<bool> data)
    {
        for (int i = 0; i < data.Length; i++)
            data[i] = r.ReadBoolean();
    }

    public static void ReadBytes(BinaryReader r, Span<byte> data)
    {
        int offset = 0;

        while (offset < data.Length)
        {
            int read = r.Read(data[offset..]);

            if (read <= 0)
                throw new EndOfStreamException();

            offset += read;
        }
    }
}
