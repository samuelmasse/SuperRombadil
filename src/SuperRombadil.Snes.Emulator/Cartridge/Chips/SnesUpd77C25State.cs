namespace SuperRombadil;

public struct SnesUpd77C25Flags
{
    private const byte CarryBit = 0x01;
    private const byte ZeroBit = 0x02;
    private const byte Ov0Bit = 0x04;
    private const byte Ov1Bit = 0x08;
    private const byte S0Bit = 0x10;
    private const byte S1Bit = 0x20;

    private byte bits;

    public byte RawBits { readonly get => bits; set => bits = value; }
    public bool C { readonly get => (bits & CarryBit) != 0; set => SetBit(CarryBit, value); }
    public bool Z { readonly get => (bits & ZeroBit) != 0; set => SetBit(ZeroBit, value); }
    public bool Ov0 { readonly get => (bits & Ov0Bit) != 0; set => SetBit(Ov0Bit, value); }
    public bool Ov1 { readonly get => (bits & Ov1Bit) != 0; set => SetBit(Ov1Bit, value); }
    public bool S0 { readonly get => (bits & S0Bit) != 0; set => SetBit(S0Bit, value); }
    public bool S1 { readonly get => (bits & S1Bit) != 0; set => SetBit(S1Bit, value); }

    public void Clear() => bits = 0;

    public void SetLogicResult(ushort result, bool carry)
    {
        bool sign = (result & 0x8000) != 0;
        bits = (byte)(
            (carry ? CarryBit : 0) |
            (result == 0 ? ZeroBit : 0) |
            (sign ? S0Bit | S1Bit : 0));
    }

    public void SetArithResult(ushort result, bool carry, bool overflow)
    {
        bool sign = (result & 0x8000) != 0;
        C = carry;
        Z = result == 0;
        S0 = sign;
        Ov0 = overflow;

        if (overflow)
        {
            S1 = sign;
            Ov1 = !Ov1;
        }
    }

    private void SetBit(byte mask, bool value) =>
        bits = value ? (byte)(bits | mask) : (byte)(bits & ~mask);
}

public class SnesUpd77C25Memory
{
    public uint[] ProgRom = new uint[2048];
    public ushort[] DataRom = new ushort[1024];
    public ushort[] DataRam = new ushort[256];
    public ushort[] Stack = new ushort[4];
    public ushort Pc;
    public ushort Rp;
    public byte Dp;
    public byte Sp;

    public void SaveState(BinaryWriter w)
    {
        SnesStateCodec.WriteArray(w, DataRam);
        SnesStateCodec.WriteArray(w, Stack);
        w.Write(Pc);
        w.Write(Rp);
        w.Write(Dp);
        w.Write(Sp);
    }

    public void LoadState(BinaryReader r)
    {
        SnesStateCodec.ReadArray(r, DataRam);
        SnesStateCodec.ReadArray(r, Stack);
        Pc = r.ReadUInt16();
        Rp = r.ReadUInt16();
        Dp = r.ReadByte();
        Sp = r.ReadByte();
    }
}

public class SnesUpd77C25Registers
{
    public ushort AccA;
    public ushort AccB;
    public ushort Tr;
    public ushort Trb;
    public ushort K;
    public ushort L;
    public ushort Sr;
    public ushort Dr;

    public void SaveState(BinaryWriter w)
    {
        w.Write(AccA);
        w.Write(AccB);
        w.Write(Tr);
        w.Write(Trb);
        w.Write(K);
        w.Write(L);
        w.Write(Sr);
        w.Write(Dr);
    }

    public void LoadState(BinaryReader r)
    {
        AccA = r.ReadUInt16();
        AccB = r.ReadUInt16();
        Tr = r.ReadUInt16();
        Trb = r.ReadUInt16();
        K = r.ReadUInt16();
        L = r.ReadUInt16();
        Sr = r.ReadUInt16();
        Dr = r.ReadUInt16();
    }
}

public enum SnesUpd77C25Map
{
    HiRom,
    LoRomNoSram,
    LoRomSram,
    LoRom2M,
}
