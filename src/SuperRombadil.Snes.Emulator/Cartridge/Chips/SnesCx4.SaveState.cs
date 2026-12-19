namespace SuperRombadil;

public partial class SnesCx4
{
    public void SaveState(BinaryWriter w)
    {
        w.Write(ram);
        w.Write(vectors);
        SnesStateCodec.WriteArray(w, regs);
        SnesStateCodec.WriteArray(w, stackPage);
        w.Write(stackPc);
        w.Write(state.A);
        w.Write(state.MulHigh);
        w.Write(state.MulLow);
        w.Write(state.ExtData);
        w.Write(state.RomData);
        w.Write(state.RamData);
        w.Write(state.ExtPtr);
        w.Write(state.RamPtr);
        w.Write(state.RomBase);
        w.Write(state.DmaSource);
        w.Write(state.DmaLength);
        w.Write(state.DmaDest);
        w.Write(state.ProgramPage);
        w.Write(state.CurrentPage);
        w.Write(state.Pc);
        w.Write(state.Sp);
        w.Write(state.CachePage);
        w.Write(state.CacheLock);
        w.Write(state.WaitConfig);
        w.Write(state.IrqConfig);
        w.Write(state.RomConfig);
        w.Write(state.Zero);
        w.Write(state.Negative);
        w.Write(state.Carry);
        w.Write(state.Overflow);
        w.Write(state.Running);
    }

    public void LoadState(BinaryReader r)
    {
        SnesStateCodec.ReadBytes(r, ram);
        SnesStateCodec.ReadBytes(r, vectors);
        SnesStateCodec.ReadArray(r, regs);
        SnesStateCodec.ReadArray(r, stackPage);
        SnesStateCodec.ReadBytes(r, stackPc);
        state.A = r.ReadUInt32();
        state.MulHigh = r.ReadUInt32();
        state.MulLow = r.ReadUInt32();
        state.ExtData = r.ReadUInt32();
        state.RomData = r.ReadUInt32();
        state.RamData = r.ReadUInt32();
        state.ExtPtr = r.ReadUInt32();
        state.RamPtr = r.ReadUInt32();
        state.RomBase = r.ReadUInt32();
        state.DmaSource = r.ReadUInt32();
        state.DmaLength = r.ReadUInt16();
        state.DmaDest = r.ReadUInt16();
        state.ProgramPage = r.ReadUInt16();
        state.CurrentPage = r.ReadUInt16();
        state.Pc = r.ReadByte();
        state.Sp = r.ReadByte();
        state.CachePage = r.ReadByte();
        state.CacheLock = r.ReadByte();
        state.WaitConfig = r.ReadByte();
        state.IrqConfig = r.ReadByte();
        state.RomConfig = r.ReadByte();
        state.Zero = r.ReadBoolean();
        state.Negative = r.ReadBoolean();
        state.Carry = r.ReadBoolean();
        state.Overflow = r.ReadBoolean();
        state.Running = r.ReadBoolean();
    }
}
