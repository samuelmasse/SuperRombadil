namespace SuperRombadil;

public class SnesDspVoice
{
    public const int EnvRelease = 0;
    public const int EnvAttack = 1;
    public const int EnvDecay = 2;
    public const int EnvSustain = 3;

    private readonly short[] buffer = new short[12];
    private VoiceState state;

    public int OutputSample => state.OutputSample;
    public byte EnvX => (byte)(state.EnvLevel >> 4);
    public byte OutX => (byte)(state.OutputSample >> 8);
    public bool EndReached => state.EndReached;

    public void Reset()
    {
        buffer.AsSpan().Clear();
        state = default;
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

        int rawSample = noiseOn ? noiseSample : InterpolateGaussian();
        int output = (rawSample * state.EnvLevel) >> 11;
        output = Math.Clamp(output, -32768, 32767) & ~1;
        state.OutputSample = output;

        if (state.KonDelay > 0)
        {
            state.KonDelay--;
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
        int pos = (state.BufPos + (state.PitchCounter >> 12)) % 12;
        short s0 = buffer[pos];
        short s1 = buffer[(pos + 1) % 12];
        short s2 = buffer[(pos + 2) % 12];
        short s3 = buffer[(pos + 3) % 12];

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

        int p1 = buffer[(state.BufPos + 11) % 12];
        int p2 = buffer[(state.BufPos + 10) % 12];

        s += filter switch
        {
            1 => p1 + ((-p1) >> 4),
            2 => (p1 << 1) + ((-p1 * 3) >> 5) - p2 + (p2 >> 4),
            3 => (p1 << 1) + ((-p1 * 13) >> 6) - p2 + ((p2 * 3) >> 4),
            _ => 0,
        };

        s = Math.Clamp(s, -32768, 32767);
        s = (short)(s << 1) >> 1;
        buffer[state.BufPos] = (short)s;
        state.BufPos = (state.BufPos + 1) % 12;
    }

    private void StepEnvelope(byte adsr1, byte adsr2, byte gain, int globalCounter)
    {
        if (state.EnvMode == EnvRelease)
        {
            state.EnvLevel = Math.Max(0, state.EnvLevel - 8);
            return;
        }

        if ((adsr1 & 0b1000_0000) != 0)
            StepAdsr(adsr1, adsr2, globalCounter);
        else StepGain(gain, globalCounter);
    }

    private void StepAdsr(byte adsr1, byte adsr2, int globalCounter)
    {
        int env = state.EnvLevel;

        if (state.EnvMode == EnvAttack)
        {
            int ar = adsr1 & 0x0F;
            int rate = ar * 2 + 1;

            if (!SnesDspTables.RateTick(globalCounter, rate))
                return;

            env += ar == 15 ? 1024 : 32;

            if (env >= 0x7E0)
                state.EnvMode = EnvDecay;
        }
        else if (state.EnvMode == EnvDecay)
        {
            int rate = ((adsr1 >> 4) & 0x07) * 2 + 16;

            if (!SnesDspTables.RateTick(globalCounter, rate))
                return;

            env -= ((env - 1) >> 8) + 1;

            if ((env >> 8) <= (adsr2 >> 5))
                state.EnvMode = EnvSustain;
        }
        else
        {
            int rate = adsr2 & 0x1F;

            if (!SnesDspTables.RateTick(globalCounter, rate))
                return;

            env -= ((env - 1) >> 8) + 1;
        }

        state.EnvLevel = Math.Clamp(env, 0, 0x7FF);
    }

    private void StepGain(byte gain, int globalCounter)
    {
        if ((gain & 0b1000_0000) == 0)
        {
            state.EnvLevel = (gain & 0x7F) << 4;
            return;
        }

        int rate = gain & 0x1F;

        if (!SnesDspTables.RateTick(globalCounter, rate))
            return;

        int env = state.EnvLevel;
        int mode = (gain >> 5) & 3;

        env = mode switch
        {
            0 => env - 32,
            1 => env - (((env - 1) >> 8) + 1),
            2 => env + 32,
            _ => env + (env < 0x600 ? 32 : 8),
        };

        state.EnvLevel = Math.Clamp(env, 0, 0x7FF);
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
        public int KonDelay;
        public int OutputSample;
        public bool EndReached;
    }
}
