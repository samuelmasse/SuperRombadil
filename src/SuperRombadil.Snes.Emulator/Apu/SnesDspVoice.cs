namespace SuperRombadil;

public class SnesDspVoice
{
    public const int EnvRelease = 0;
    public const int EnvAttack = 1;
    public const int EnvDecay = 2;
    public const int EnvSustain = 3;

    private static readonly byte[] Wrap12 =
    [
        0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11,
        0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11,
    ];

    private readonly short[] buffer = new short[12];
    private VoiceState state;

    public int OutputSample => state.OutputSample;
    public byte EnvX => state.EnvX;
    public byte OutX => (byte)(state.OutputSample >> 8);
    public bool EndReached => state.EndReached;

    public void Reset()
    {
        buffer.AsSpan().Clear();
        state = default;
    }

    public void SaveState(BinaryWriter w)
    {
        SnesStateCodec.WriteArray(w, buffer);
        w.Write(state.BrrAddr);
        w.Write(state.BrrOffset);
        w.Write(state.BrrHeader);
        w.Write(state.BufPos);
        w.Write(state.PitchCounter);
        w.Write(state.EnvMode);
        w.Write(state.EnvLevel);
        w.Write(state.HiddenEnv);
        w.Write(state.KonDelay);
        w.Write(state.OutputSample);
        w.Write(state.EnvX);
        w.Write(state.EndReached);
    }

    public void LoadState(BinaryReader r)
    {
        SnesStateCodec.ReadArray(r, buffer);
        state.BrrAddr = r.ReadUInt16();
        state.BrrOffset = r.ReadInt32();
        state.BrrHeader = r.ReadByte();
        state.BufPos = r.ReadInt32();
        state.PitchCounter = r.ReadInt32();
        state.EnvMode = r.ReadInt32();
        state.EnvLevel = r.ReadInt32();
        state.HiddenEnv = r.ReadInt32();
        state.KonDelay = r.ReadInt32();
        state.OutputSample = r.ReadInt32();
        state.EnvX = r.ReadByte();
        state.EndReached = r.ReadBoolean();
    }

    public void KeyOn(byte[] aram, byte dirPage, byte srcn)
    {
        int entryAddr = ((dirPage << 8) + (srcn << 2)) & 0xFFFF;
        state.BrrAddr = (ushort)(aram[entryAddr] | (aram[(entryAddr + 1) & 0xFFFF] << 8));
        state.BrrOffset = 1;
        state.BrrHeader = 0;
        state.BufPos = 0;
        state.PitchCounter = 0;
        state.EnvMode = EnvAttack;
        state.EnvLevel = 0;
        state.HiddenEnv = 0;
        state.KonDelay = 5;
        state.EndReached = false;
        buffer.AsSpan().Clear();
        DecodeBrrGroup(aram);
        DecodeBrrGroup(aram);
        DecodeBrrGroup(aram);
    }

    public void KeyOff()
    {
        if (state.KonDelay == 0)
            state.EnvMode = EnvRelease;
    }

    public void ClearEnd() => state.EndReached = false;

    public int Step(
        byte[] aram,
        ReadOnlySpan<byte> voiceRegs,
        byte dirPage,
        int prevOut,
        bool pitchMod,
        bool noiseOn,
        int noiseSample,
        int globalCounter)
    {
        int pitch = (voiceRegs[2] | ((voiceRegs[3] & 0x3F) << 8));

        if (pitchMod)
            pitch = Math.Clamp(pitch + (((prevOut >> 5) * pitch) >> 10), 0, 0x3FFF);

        int output;

        if (state.EnvLevel == 0)
            output = 0;
        else
        {
            int rawSample = noiseOn ? noiseSample : InterpolateGaussian();
            output = (rawSample * state.EnvLevel) >> 11;
            output = Math.Clamp(output, -32768, 32767) & ~1;
        }

        state.OutputSample = output;
        state.EnvX = (byte)(state.EnvLevel >> 4);

        if (state.KonDelay > 0)
        {
            state.KonDelay--;
            state.EnvX = 0;
            state.OutputSample = 0;
            return 0;
        }

        StepEnvelope(voiceRegs[5], voiceRegs[6], voiceRegs[7], globalCounter);
        state.PitchCounter += pitch;

        while (state.PitchCounter >= 0x4000)
        {
            state.PitchCounter -= 0x4000;
            AdvanceBrrBlock(aram, dirPage, voiceRegs[4]);
            DecodeBrrGroup(aram);
        }

        return state.OutputSample;
    }

    private int InterpolateGaussian()
    {
        int i = (state.PitchCounter >> 4) & 0xFF;
        int pos = Wrap12[state.BufPos + (state.PitchCounter >> 12)];
        short s0 = buffer[pos];
        short s1 = buffer[Wrap12[pos + 1]];
        short s2 = buffer[Wrap12[pos + 2]];
        short s3 = buffer[Wrap12[pos + 3]];

        int result = (SnesDspTables.Gaussian[255 - i] * s0) >> 11;
        result += (SnesDspTables.Gaussian[511 - i] * s1) >> 11;
        result += (SnesDspTables.Gaussian[256 + i] * s2) >> 11;
        result = (short)result;
        result += (SnesDspTables.Gaussian[i] * s3) >> 11;
        return Math.Clamp(result, -32768, 32767) & ~1;
    }

    private void AdvanceBrrBlock(byte[] aram, byte dirPage, byte srcn)
    {
        if (state.BrrOffset < 9)
            return;

        bool endFlag = (state.BrrHeader & 0b0000_0001) != 0;
        bool loopFlag = (state.BrrHeader & 0b0000_0010) != 0;

        if (endFlag)
        {
            state.EndReached = true;

            if (loopFlag)
            {
                int entryAddr = ((dirPage << 8) + (srcn << 2) + 2) & 0xFFFF;
                state.BrrAddr = (ushort)(aram[entryAddr] | (aram[(entryAddr + 1) & 0xFFFF] << 8));
            }
            else
            {
                state.EnvMode = EnvRelease;
                state.EnvLevel = 0;
            }
        }
        else state.BrrAddr = (ushort)(state.BrrAddr + 9);

        state.BrrOffset = 1;
    }

    private void DecodeBrrGroup(byte[] aram)
    {
        if (state.BrrOffset == 1)
            state.BrrHeader = aram[state.BrrAddr];

        int shift = state.BrrHeader >> 4;
        int filter = (state.BrrHeader >> 2) & 3;

        for (int pair = 0; pair < 2; pair++)
        {
            byte packed = aram[(state.BrrAddr + state.BrrOffset) & 0xFFFF];
            state.BrrOffset++;
            DecodeNibble((packed >> 4) & 0x0F, shift, filter);
            DecodeNibble(packed & 0x0F, shift, filter);
        }
    }

    private void DecodeNibble(int nibble, int shift, int filter)
    {
        int s = nibble >= 8 ? nibble - 16 : nibble;
        s = shift <= 12 ? (s << shift) >> 1 : (s < 0 ? -2048 : 0);

        int bufPos = state.BufPos;
        int p1 = buffer[Wrap12[bufPos + 11]];
        int p2 = buffer[Wrap12[bufPos + 10]];

        s += filter switch
        {
            1 => p1 + ((-p1) >> 4),
            2 => (p1 << 1) + ((-p1 * 3) >> 5) - p2 + (p2 >> 4),
            3 => (p1 << 1) + ((-p1 * 13) >> 6) - p2 + ((p2 * 3) >> 4),
            _ => 0,
        };

        s = Math.Clamp(s, -32768, 32767);
        s = (short)(s << 1) >> 1;
        buffer[bufPos] = (short)s;
        state.BufPos = Wrap12[bufPos + 1];
    }

    private void StepEnvelope(byte adsr1, byte adsr2, byte gain, int globalCounter)
    {
        if (state.EnvMode == EnvRelease)
        {
            state.EnvLevel = Math.Max(0, state.EnvLevel - 8);
            return;
        }

        bool useAdsr = (adsr1 & 0b1000_0000) != 0;
        var (env, rate) = useAdsr
            ? ComputeAdsrTarget(adsr1, adsr2)
            : ComputeGainTarget(gain);

        byte envData = useAdsr ? adsr2 : gain;

        if ((env >> 8) == (envData >> 5) && state.EnvMode == EnvDecay)
            state.EnvMode = EnvSustain;

        state.HiddenEnv = env;

        if ((uint)env > 0x7FF)
        {
            env = env < 0 ? 0 : 0x7FF;

            if (state.EnvMode == EnvAttack)
                state.EnvMode = EnvDecay;
        }

        if (SnesDspTables.RateTick(globalCounter, rate))
            state.EnvLevel = env;
    }

    private (int Env, int Rate) ComputeAdsrTarget(byte adsr1, byte adsr2)
    {
        int env = state.EnvLevel;

        if (state.EnvMode >= EnvDecay)
        {
            env--;
            env -= env >> 8;
            int rate = state.EnvMode == EnvDecay ? (((adsr1 >> 4) & 0x07) * 2 + 16) : (adsr2 & 0x1F);
            return (env, rate);
        }

        int ar = adsr1 & 0x0F;
        return (env + (ar == 15 ? 0x400 : 0x20), ar * 2 + 1);
    }

    private (int Env, int Rate) ComputeGainTarget(byte gain)
    {
        int mode = gain >> 5;

        if (mode < 4)
            return ((gain & 0x7F) << 4, 31);

        int env = state.EnvLevel;
        int rate = gain & 0x1F;

        if (mode == 4)
            return (env - 0x20, rate);

        if (mode == 5)
        {
            env--;
            env -= env >> 8;
            return (env, rate);
        }

        env += 0x20;

        if (mode == 7 && (uint)state.HiddenEnv >= 0x600)
            env += 0x08 - 0x20;

        return (env, rate);
    }

    private struct VoiceState
    {
        public ushort BrrAddr;
        public int BrrOffset;
        public byte BrrHeader;
        public int BufPos;
        public int PitchCounter;
        public int EnvMode;
        public int EnvLevel;
        public int HiddenEnv;
        public int KonDelay;
        public int OutputSample;
        public byte EnvX;
        public bool EndReached;
    }
}
