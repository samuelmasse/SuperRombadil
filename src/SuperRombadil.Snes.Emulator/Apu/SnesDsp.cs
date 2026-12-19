namespace SuperRombadil;

public class SnesDsp
{
    private readonly byte[] regs = new byte[128];
    private readonly SnesDspVoice[] voices = new SnesDspVoice[8];
    private readonly short[] echoHistoryL = new short[8];
    private readonly short[] echoHistoryR = new short[8];
    private DspState state;

    public SnesDsp()
    {
        for (int i = 0; i < 8; i++)
            voices[i] = new SnesDspVoice();
    }

    public void Reset()
    {
        regs.AsSpan().Clear();
        regs[0x6C] = 0b1110_0000;
        echoHistoryL.AsSpan().Clear();
        echoHistoryR.AsSpan().Clear();
        state = new() { Noise = 0x4000 };

        for (int i = 0; i < 8; i++)
            voices[i].Reset();
    }

    public void SaveState(BinaryWriter w)
    {
        w.Write(regs);
        SnesStateCodec.WriteArray(w, echoHistoryL);
        SnesStateCodec.WriteArray(w, echoHistoryR);
        w.Write(state.GlobalCounter);
        w.Write(state.Noise);
        w.Write(state.EchoOffset);
        w.Write(state.EchoLength);
        w.Write(state.EchoHistoryPos);
        w.Write(state.PendingKon);
        w.Write(state.PendingKof);

        for (int i = 0; i < 8; i++)
            voices[i].SaveState(w);
    }

    public void LoadState(BinaryReader r)
    {
        SnesStateCodec.ReadBytes(r, regs);
        SnesStateCodec.ReadArray(r, echoHistoryL);
        SnesStateCodec.ReadArray(r, echoHistoryR);
        state.GlobalCounter = r.ReadInt32();
        state.Noise = r.ReadInt16();
        state.EchoOffset = r.ReadInt32();
        state.EchoLength = r.ReadInt32();
        state.EchoHistoryPos = r.ReadInt32();
        state.PendingKon = r.ReadByte();
        state.PendingKof = r.ReadByte();

        for (int i = 0; i < 8; i++)
            voices[i].LoadState(r);
    }

    public byte Read(byte addr) => regs[addr & 0x7F];

    public void Write(byte addr, byte value)
    {
        if (addr >= 0x80)
            return;

        regs[addr] = value;

        if (addr == 0x7C)
        {
            regs[0x7C] = 0;

            for (int i = 0; i < 8; i++)
                voices[i].ClearEnd();
        }
        else if (addr == 0x4C)
            state.PendingKon |= value;
        else if (addr == 0x5C)
            state.PendingKof = value;
    }

    public (short Left, short Right) StepSample(byte[] aram)
    {
        byte flg = regs[0x6C];
        bool softReset = (flg & 0b1000_0000) != 0;
        bool mute = (flg & 0b0100_0000) != 0;

        StepNoise(flg & 0x1F);
        ApplyKeyEvents(aram, softReset);

        int mainL = 0;
        int mainR = 0;
        int echoInL = 0;
        int echoInR = 0;
        MixVoices(aram, ref mainL, ref mainR, ref echoInL, ref echoInR);

        var (outL, outR) = ProcessEcho(aram, mainL, mainR, echoInL, echoInR, flg);
        state.GlobalCounter = state.GlobalCounter == 0 ? 30719 : state.GlobalCounter - 1;
        return mute || softReset ? ((short)0, (short)0) : (outL, outR);
    }

    private void MixVoices(byte[] aram, ref int mainL, ref int mainR, ref int echoInL, ref int echoInR)
    {
        int prevOut = 0;
        byte pmon = regs[0x2D];
        byte non = regs[0x3D];
        byte eon = regs[0x4D];
        byte dir = regs[0x5D];
        byte endx = regs[0x7C];

        for (int v = 0; v < 8; v++)
        {
            int regBase = v << 4;
            bool usePmon = v > 0 && (pmon & (1 << v)) != 0;
            bool useNoise = (non & (1 << v)) != 0;
            int sample = voices[v].Step(
                aram, regs.AsSpan(regBase, 8), dir, prevOut, usePmon, useNoise, state.Noise, state.GlobalCounter);

            prevOut = sample;
            regs[regBase + 8] = voices[v].EnvX;
            regs[regBase + 9] = voices[v].OutX;

            if (voices[v].EndReached)
                endx |= (byte)(1 << v);

            if (sample != 0)
            {
                int vl = (sample * (sbyte)regs[regBase]) >> 7;
                int vr = (sample * (sbyte)regs[regBase + 1]) >> 7;
                mainL = Math.Clamp(mainL + vl, -32768, 32767);
                mainR = Math.Clamp(mainR + vr, -32768, 32767);

                if ((eon & (1 << v)) != 0)
                {
                    echoInL = Math.Clamp(echoInL + vl, -32768, 32767);
                    echoInR = Math.Clamp(echoInR + vr, -32768, 32767);
                }
            }
        }

        regs[0x7C] = endx;
    }

    private void ApplyKeyEvents(byte[] aram, bool softReset)
    {
        if (softReset)
        {
            for (int i = 0; i < 8; i++)
                voices[i].KeyOff();

            state.PendingKon = 0;
            return;
        }

        byte kon = 0;

        if ((state.GlobalCounter & 1) == 0)
        {
            kon = state.PendingKon;
            state.PendingKon = 0;
        }

        byte kof = state.PendingKof;

        if ((kon | kof) == 0)
            return;

        for (int i = 0; i < 8; i++)
        {
            int bit = 1 << i;

            if ((kof & bit) != 0)
                voices[i].KeyOff();

            if ((kon & bit) != 0)
            {
                regs[0x7C] &= (byte)~bit;
                voices[i].KeyOn(aram, regs[0x5D], regs[(i << 4) + 4]);
            }
        }
    }

    private void StepNoise(int rate)
    {
        if (!SnesDspTables.RateTick(state.GlobalCounter, rate))
            return;

        int feedback = ((state.Noise & 1) ^ ((state.Noise >> 1) & 1)) << 14;
        state.Noise = (short)(((state.Noise >> 1) & 0x3FFF) | feedback);
    }

    private (short Left, short Right) ProcessEcho(byte[] aram, int mainL, int mainR, int echoInL, int echoInR, byte flg)
    {
        int echoAddr = ((regs[0x6D] << 8) + state.EchoOffset) & 0xFFFF;
        short rawL = (short)(aram[echoAddr] | (aram[(echoAddr + 1) & 0xFFFF] << 8));
        short rawR = (short)(aram[(echoAddr + 2) & 0xFFFF] << 0 | (aram[(echoAddr + 3) & 0xFFFF] << 8));

        echoHistoryL[state.EchoHistoryPos] = (short)(rawL >> 1);
        echoHistoryR[state.EchoHistoryPos] = (short)(rawR >> 1);

        bool echoWriteDisabled = (flg & 0b0010_0000) != 0;
        sbyte evolL = (sbyte)regs[0x2C];
        sbyte evolR = (sbyte)regs[0x3C];
        int firL = 0;
        int firR = 0;

        if (!echoWriteDisabled || (evolL | evolR) != 0)
        {
            for (int i = 0; i < 7; i++)
            {
                int idx = (state.EchoHistoryPos + 1 + i) & 7;
                sbyte coeff = (sbyte)regs[(i << 4) + 0x0F];
                firL += (echoHistoryL[idx] * coeff) >> 6;
                firR += (echoHistoryR[idx] * coeff) >> 6;
            }

            firL = (short)firL + ((echoHistoryL[state.EchoHistoryPos] * (sbyte)regs[0x7F]) >> 6);
            firR = (short)firR + ((echoHistoryR[state.EchoHistoryPos] * (sbyte)regs[0x7F]) >> 6);
            firL = Math.Clamp(firL, -32768, 32767) & ~1;
            firR = Math.Clamp(firR, -32768, 32767) & ~1;
        }

        state.EchoHistoryPos = (state.EchoHistoryPos + 1) & 7;

        int outL = ((mainL * (sbyte)regs[0x0C]) >> 7) + ((firL * evolL) >> 7);
        int outR = ((mainR * (sbyte)regs[0x1C]) >> 7) + ((firR * evolR) >> 7);

        if (!echoWriteDisabled)
        {
            int fb = (sbyte)regs[0x0D];
            int writeL = Math.Clamp(echoInL + ((firL * fb) >> 7), -32768, 32767) & ~1;
            int writeR = Math.Clamp(echoInR + ((firR * fb) >> 7), -32768, 32767) & ~1;
            aram[echoAddr] = (byte)writeL;
            aram[(echoAddr + 1) & 0xFFFF] = (byte)(writeL >> 8);
            aram[(echoAddr + 2) & 0xFFFF] = (byte)writeR;
            aram[(echoAddr + 3) & 0xFFFF] = (byte)(writeR >> 8);
        }

        if (state.EchoOffset == 0)
            state.EchoLength = (regs[0x7D] & 0x0F) << 11;

        state.EchoOffset += 4;

        if (state.EchoOffset >= state.EchoLength)
            state.EchoOffset = 0;

        return ((short)Math.Clamp(outL, -32768, 32767), (short)Math.Clamp(outR, -32768, 32767));
    }

    private struct DspState
    {
        public int GlobalCounter;
        public short Noise;
        public int EchoOffset;
        public int EchoLength;
        public int EchoHistoryPos;
        public byte PendingKon;
        public byte PendingKof;
    }
}
