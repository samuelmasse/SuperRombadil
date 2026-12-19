namespace SuperRombadil;

public struct SnesAlu
{
    public byte WrMpyA;
    public ushort WrDiv;
    public ushort RdDiv;
    public ushort RdMpy;
    private uint shift;
    private byte mpyCounter;
    private byte divCounter;

    public readonly bool IsBusy => (mpyCounter | divCounter) != 0;

    public void Reset()
    {
        this = default;
        WrMpyA = 0xFF;
        WrDiv = 0xFFFF;
    }

    public readonly void SaveState(BinaryWriter w)
    {
        w.Write(WrMpyA);
        w.Write(WrDiv);
        w.Write(RdDiv);
        w.Write(RdMpy);
        w.Write(shift);
        w.Write(mpyCounter);
        w.Write(divCounter);
    }

    public void LoadState(BinaryReader r)
    {
        WrMpyA = r.ReadByte();
        WrDiv = r.ReadUInt16();
        RdDiv = r.ReadUInt16();
        RdMpy = r.ReadUInt16();
        shift = r.ReadUInt32();
        mpyCounter = r.ReadByte();
        divCounter = r.ReadByte();
    }

    public void WriteMpyB(byte value)
    {
        RdMpy = 0;

        if (mpyCounter != 0 || divCounter != 0)
            return;

        RdDiv = (ushort)((value << 8) | WrMpyA);
        shift = value;
        mpyCounter = 8;
    }

    public void WriteDivB(byte value)
    {
        RdMpy = WrDiv;

        if (mpyCounter != 0 || divCounter != 0)
            return;

        shift = (uint)value << 16;
        divCounter = 16;
    }

    public void Step()
    {
        if ((mpyCounter | divCounter) == 0)
            return;

        if (mpyCounter != 0)
        {
            mpyCounter--;

            if ((RdDiv & 1) != 0)
                RdMpy += (ushort)shift;

            RdDiv >>= 1;
            shift <<= 1;
        }

        if (divCounter != 0)
        {
            divCounter--;
            RdDiv <<= 1;
            shift >>= 1;

            if (RdMpy >= shift)
            {
                RdMpy -= (ushort)shift;
                RdDiv |= 1;
            }
        }
    }
}
