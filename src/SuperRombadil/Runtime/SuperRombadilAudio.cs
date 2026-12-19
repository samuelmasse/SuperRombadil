namespace SuperRombadil;

[SuperRombadil]
public unsafe class SuperRombadilAudio : IDisposable
{
    private const int SampleRate = SnesTiming.ApuSampleRate;
    private const int RingFrames = 8192;
    private const int RingMask = RingFrames - 1;
    private const int TargetBufferedFrames = 1536;
    private const int MaxBufferedFrames = 3072;

    private readonly Ma ma;
    private readonly Lock audioLock = new();
    private readonly MaDeviceDataProc dataCallback;
    private readonly List<short> samples = [];
    private readonly short[] ring = new short[RingFrames * 2];
    private MaDevice* device;
    private RingState ringState;
    private float outputGain = 1f;

    public List<short> Samples => samples;

    public SuperRombadilAudio(Ma ma)
    {
        this.ma = ma;
        dataCallback = DataCallback;
    }

    public void SetOutputGain(float gain) => Volatile.Write(ref outputGain, Math.Clamp(gain, 0f, 1f));

    public void Start()
    {
        if (device != null)
            return;

        device = (MaDevice*)NativeMemory.AllocZeroed((nuint)sizeof(MaDevice));

        var config = ma.DeviceConfigInit(MaDeviceType.DeviceTypePlayback);
        config.Playback.Format = MaFormat.FormatS16;
        config.Playback.Channels = 2;
        config.SampleRate = SampleRate;
        config.DataCallback = Marshal.GetFunctionPointerForDelegate(dataCallback);
        config.PerformanceProfile = MaPerformanceProfile.PerformanceProfileLowLatency;

        var initResult = ma.DeviceInit(null, &config, device);

        if (initResult != MaResult.Success)
        {
            NativeMemory.Free(device);
            device = null;
            ThrowMaError("ma_device_init", initResult);
        }

        var startResult = ma.DeviceStart(device);

        if (startResult != MaResult.Success)
        {
            ma.DeviceUninit(device);
            NativeMemory.Free(device);
            device = null;
            ThrowMaError("ma_device_start", startResult);
        }
    }

    public void Pump(double effectiveSpeed)
    {
        if (device == null)
        {
            samples.Clear();
            return;
        }

        int frameCount = samples.Count >> 1;

        if (frameCount == 0)
            return;

        if (effectiveSpeed <= 0)
            effectiveSpeed = 1.0;

        lock (audioLock)
        {
            if (ringState.Count > MaxBufferedFrames)
                ClearRingLocked();

            double fillDelta = (ringState.Count - TargetBufferedFrames) / (double)TargetBufferedFrames;
            double rateAdjust = 1.0 + Math.Clamp(fillDelta, -1.0, 1.0) * 0.005;
            double step = effectiveSpeed * rateAdjust;
            EnqueueResampledLocked(frameCount, step);
        }

        samples.Clear();
    }

    public void Drop()
    {
        lock (audioLock)
            ClearRingLocked();

        samples.Clear();
    }

    public void Dispose()
    {
        if (device == null)
            return;

        ma.DeviceUninit(device);
        NativeMemory.Free(device);
        device = null;
        Drop();
    }

    private void EnqueueResampledLocked(int frameCount, double step)
    {
        double pos = ringState.Fraction;

        while (pos < frameCount)
        {
            int idx0 = (int)pos;
            int idx1 = Math.Min(idx0 + 1, frameCount - 1);
            double frac = pos - idx0;

            short l0 = idx0 == 0 && pos < 1.0 ? ringState.PrevL : samples[idx0 * 2];
            short r0 = idx0 == 0 && pos < 1.0 ? ringState.PrevR : samples[idx0 * 2 + 1];
            short l1 = samples[idx1 * 2];
            short r1 = samples[idx1 * 2 + 1];

            short outL = (short)(l0 + (l1 - l0) * frac);
            short outR = (short)(r0 + (r1 - r0) * frac);

            if (ringState.Count < RingFrames)
            {
                int w = ringState.WritePos * 2;
                ring[w] = outL;
                ring[w + 1] = outR;
                ringState.WritePos = (ringState.WritePos + 1) & RingMask;
                ringState.Count++;
            }

            pos += step;
        }

        ringState.PrevL = samples[(frameCount - 1) * 2];
        ringState.PrevR = samples[(frameCount - 1) * 2 + 1];
        ringState.Fraction = pos - frameCount;
    }

    private void DataCallback(MaDevice* pDevice, nint pOutput, nint pInput, uint frameCount)
    {
        if (pOutput == 0 || frameCount == 0)
            return;

        var output = new Span<short>((void*)pOutput, (int)frameCount * 2);
        float gain = Volatile.Read(ref outputGain);
        int writtenFrames = 0;

        lock (audioLock)
        {
            int available = Math.Min(ringState.Count, (int)frameCount);

            for (int i = 0; i < available; i++)
            {
                int r = ringState.ReadPos * 2;
                output[i * 2] = (short)Math.Clamp((int)(ring[r] * gain), -32768, 32767);
                output[i * 2 + 1] = (short)Math.Clamp((int)(ring[r + 1] * gain), -32768, 32767);
                ringState.ReadPos = (ringState.ReadPos + 1) & RingMask;
            }

            ringState.Count -= available;
            writtenFrames = available;
        }

        if (writtenFrames < (int)frameCount)
            output.Slice(writtenFrames * 2).Clear();
    }

    private void ClearRingLocked()
    {
        ringState.ReadPos = 0;
        ringState.WritePos = 0;
        ringState.Count = 0;
        ringState.Fraction = 0;
    }

    private void ThrowMaError(string name, MaResult result)
    {
        ma.ResultDescription(result, out var description);
        throw new InvalidOperationException($"{name} failed: {description ?? result.ToString()}.");
    }

    private struct RingState
    {
        public int ReadPos;
        public int WritePos;
        public int Count;
        public double Fraction;
        public short PrevL;
        public short PrevR;
    }
}
