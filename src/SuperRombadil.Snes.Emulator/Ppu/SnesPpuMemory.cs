namespace SuperRombadil;

public class SnesPpuMemory
{
    private readonly ushort[] vram = new ushort[0x8000];
    private readonly ushort[] cgram = new ushort[0x100];
    private readonly byte[] oam = new byte[544];
    private MemoryState state;

    public ushort[] Vram => vram;
    public ushort[] Cgram => cgram;
    public byte[] Oam => oam;
    public bool OamPriorityRotation => state.OamPriorityRotation;
    public int OamFirstSprite => state.OamPriorityRotation ? ((state.OamReloadAddr >> 1) & 0x7F) : 0;

    public void Reset()
    {
        vram.AsSpan().Clear();
        cgram.AsSpan().Clear();
        oam.AsSpan().Clear();
        state = new() { VramStep = 1 };
    }

    public void SaveState(BinaryWriter w)
    {
        SnesStateCodec.WriteArray(w, vram);
        SnesStateCodec.WriteArray(w, cgram);
        w.Write(oam);
        w.Write(state.VramAddr);
        w.Write(state.VramPrefetch);
        w.Write(state.VramStep);
        w.Write(state.VramRemap);
        w.Write(state.VramIncOnHigh);
        w.Write(state.OamReloadAddr);
        w.Write(state.OamAddr);
        w.Write(state.OamLatch);
        w.Write(state.OamPriorityRotation);
        w.Write(state.CgramAddr);
        w.Write(state.CgramLatch);
        w.Write(state.CgramHigh);
    }

    public void LoadState(BinaryReader r)
    {
        SnesStateCodec.ReadArray(r, vram);
        SnesStateCodec.ReadArray(r, cgram);
        SnesStateCodec.ReadBytes(r, oam);
        state.VramAddr = r.ReadUInt16();
        state.VramPrefetch = r.ReadUInt16();
        state.VramStep = r.ReadInt32();
        state.VramRemap = r.ReadByte();
        state.VramIncOnHigh = r.ReadBoolean();
        state.OamReloadAddr = r.ReadUInt16();
        state.OamAddr = r.ReadUInt16();
        state.OamLatch = r.ReadByte();
        state.OamPriorityRotation = r.ReadBoolean();
        state.CgramAddr = r.ReadByte();
        state.CgramLatch = r.ReadByte();
        state.CgramHigh = r.ReadBoolean();
    }

    public void WriteOamAddrLow(byte value)
    {
        state.OamReloadAddr = (ushort)((state.OamReloadAddr & 0x0100) | value);
        state.OamAddr = (ushort)(state.OamReloadAddr << 1);
    }

    public void WriteOamAddrHigh(byte value)
    {
        state.OamReloadAddr = (ushort)((state.OamReloadAddr & 0x00FF) | ((value & 1) << 8));
        state.OamPriorityRotation = (value & 0b1000_0000) != 0;
        state.OamAddr = (ushort)(state.OamReloadAddr << 1);
    }

    public void ReloadOamAddress() => state.OamAddr = (ushort)(state.OamReloadAddr << 1);

    public void WriteOamData(byte value)
    {
        int addr = state.OamAddr & 0x3FF;

        if (addr < 0x200)
        {
            if ((addr & 1) == 0)
                state.OamLatch = value;
            else
            {
                oam[addr - 1] = state.OamLatch;
                oam[addr] = value;
            }
        }
        else oam[0x200 + (addr & 0x1F)] = value;

        state.OamAddr = (ushort)((state.OamAddr + 1) & 0x3FF);
    }

    public byte ReadOamData()
    {
        int addr = state.OamAddr & 0x3FF;
        byte value = addr < 0x200 ? oam[addr] : oam[0x200 + (addr & 0x1F)];
        state.OamAddr = (ushort)((state.OamAddr + 1) & 0x3FF);
        return value;
    }

    public void WriteVramControl(byte value)
    {
        state.VramIncOnHigh = (value & 0b1000_0000) != 0;
        state.VramRemap = (byte)((value >> 2) & 0b11);
        state.VramStep = (value & 0b11) switch
        {
            0 => 1,
            1 => 32,
            _ => 128,
        };
    }

    public void WriteVramAddrLow(byte value)
    {
        state.VramAddr = (ushort)((state.VramAddr & 0xFF00) | value);
        state.VramPrefetch = vram[RemapVramAddr(state.VramAddr)];
    }

    public void WriteVramAddrHigh(byte value)
    {
        state.VramAddr = (ushort)((state.VramAddr & 0x00FF) | (value << 8));
        state.VramPrefetch = vram[RemapVramAddr(state.VramAddr)];
    }

    public void WriteVramDataLow(byte value)
    {
        int mapped = RemapVramAddr(state.VramAddr);
        vram[mapped] = (ushort)((vram[mapped] & 0xFF00) | value);

        if (!state.VramIncOnHigh)
            state.VramAddr = (ushort)(state.VramAddr + state.VramStep);
    }

    public void WriteVramDataHigh(byte value)
    {
        int mapped = RemapVramAddr(state.VramAddr);
        vram[mapped] = (ushort)((vram[mapped] & 0x00FF) | (value << 8));

        if (state.VramIncOnHigh)
            state.VramAddr = (ushort)(state.VramAddr + state.VramStep);
    }

    public byte ReadVramDataLow()
    {
        byte result = (byte)state.VramPrefetch;

        if (!state.VramIncOnHigh)
        {
            state.VramPrefetch = vram[RemapVramAddr(state.VramAddr)];
            state.VramAddr = (ushort)(state.VramAddr + state.VramStep);
        }

        return result;
    }

    public byte ReadVramDataHigh()
    {
        byte result = (byte)(state.VramPrefetch >> 8);

        if (state.VramIncOnHigh)
        {
            state.VramPrefetch = vram[RemapVramAddr(state.VramAddr)];
            state.VramAddr = (ushort)(state.VramAddr + state.VramStep);
        }

        return result;
    }

    public void WriteCgramAddr(byte value)
    {
        state.CgramAddr = value;
        state.CgramHigh = false;
    }

    public void WriteCgramData(byte value)
    {
        if (!state.CgramHigh)
        {
            state.CgramLatch = value;
            state.CgramHigh = true;
            return;
        }

        cgram[state.CgramAddr] = (ushort)(state.CgramLatch | ((value & 0x7F) << 8));
        state.CgramAddr++;
        state.CgramHigh = false;
    }

    public byte ReadCgramData(byte ppu2OpenBus)
    {
        ushort color = cgram[state.CgramAddr];

        if (!state.CgramHigh)
        {
            state.CgramHigh = true;
            return (byte)color;
        }

        state.CgramAddr++;
        state.CgramHigh = false;
        return (byte)((ppu2OpenBus & 0b1000_0000) | ((color >> 8) & 0x7F));
    }

    private int RemapVramAddr(ushort addr)
    {
        int a = addr & 0x7FFF;
        return state.VramRemap switch
        {
            1 => (a & 0x7F00) | ((a & 0x00E0) >> 5) | ((a & 0x001F) << 3),
            2 => (a & 0x7E00) | ((a & 0x01C0) >> 6) | ((a & 0x003F) << 3),
            3 => (a & 0x7C00) | ((a & 0x0380) >> 7) | ((a & 0x007F) << 3),
            _ => a,
        };
    }

    private struct MemoryState
    {
        public ushort VramAddr;
        public ushort VramPrefetch;
        public int VramStep;
        public byte VramRemap;
        public bool VramIncOnHigh;
        public ushort OamReloadAddr;
        public ushort OamAddr;
        public byte OamLatch;
        public bool OamPriorityRotation;
        public byte CgramAddr;
        public byte CgramLatch;
        public bool CgramHigh;
    }
}
