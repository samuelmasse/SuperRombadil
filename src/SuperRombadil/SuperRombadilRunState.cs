namespace SuperRombadil;

[SuperRombadil]
public class SuperRombadilRunState(
    RootBackbuffer backbuffer,
    RootCanvas canvas,
    RootInput input,
    RootMouse mouse,
    RootSprites sprites,
    SuperRombadilControls controls,
    SuperRombadilScope scope,
    SuperRombadilAudio audio,
    SuperRombadilBatterySave batterySave,
    SuperRombadilEmulator emulator,
    SuperRombadilFramebuffer framebuffer,
    SuperRombadilScreenTexture screenTexture) : State
{
    private const double CursorHideDelay = 1.0;

    private RunState run = new() { Speed = 1.0, SmoothedEffectiveSpeed = 1.0 };

    public override void Unload() =>
        scope.Scope<SuperRombadilLoaderScope>()
            .Run(x => x.Get<SuperRombadilRuntimeUnloader>().Run());

    public override void Update(double delta)
    {
        UpdateCursor(delta);

        long cycles = TimeStep(delta, out double effectiveSpeed);
        EmulatorInput();

        var c1 = controls.ReadPlayer1();
        var c2 = controls.ReadPlayer2();

        if (!run.Paused && cycles > 0)
        {
            emulator.SetButtons1(c1);
            emulator.SetButtons2(c2);

            long overshoot = emulator.Step(cycles);
            run.CycleAccumulator -= overshoot;
        }

        audio.Pump(effectiveSpeed);
        batterySave.Update(delta);
    }

    public override void Render()
    {
        backbuffer.Clear();
        screenTexture.Upload(framebuffer.Pixels);
    }

    public override void Draw()
    {
        Vec2 size = canvas.Size;

        if (size.X <= 0 || size.Y <= 0)
            return;

        float targetAspect = (SnesPpu.ScreenWidth * 8f / 7f) / SnesPpu.ScreenHeight;
        float windowAspect = size.X / size.Y;

        Vec2 drawSize = windowAspect > targetAspect
            ? new(size.Y * targetAspect, size.Y)
            : new(size.X, size.X / targetAspect);

        var texture = screenTexture.Texture;
        sprites.Batch.Draw(
            texture,
            (size - drawSize) / 2,
            drawSize,
            Vec2.Zero,
            texture.Size,
            (1f, 1f, 1f, 1f),
            SpriteBatchRotation.None,
            SpriteBatchFlip.None);
    }

    private long TimeStep(double dt, out double effectiveSpeed)
    {
        if (run.FullSpeed)
        {
            run.CycleAccumulator = 0;
            double instant = dt > 0 ? SnesTiming.MasterCyclesPerFrame / (dt * SnesTiming.MasterHz) : 1.0;
            run.SmoothedEffectiveSpeed = 0.95 * run.SmoothedEffectiveSpeed + 0.05 * instant;
            effectiveSpeed = run.SmoothedEffectiveSpeed;
            return SnesTiming.MasterCyclesPerFrame;
        }

        run.CycleAccumulator += dt * SnesTiming.MasterHz * run.Speed;

        double maxCycles = SnesTiming.MasterCyclesPerFrame * 2 * run.Speed;

        if (run.CycleAccumulator > maxCycles)
            run.CycleAccumulator = maxCycles;

        long cycles = (long)run.CycleAccumulator;
        run.CycleAccumulator -= cycles;
        run.SmoothedEffectiveSpeed = run.Speed;
        effectiveSpeed = run.Speed;
        return cycles;
    }

    private void EmulatorInput()
    {
        if (controls.FastForward.WasPressed)
            run.FullSpeed = !run.FullSpeed;

        if (controls.Pause.WasPressed)
            run.Paused = !run.Paused;

        if (controls.Reset.WasPressed)
        {
            emulator.Reset();
            audio.Drop();
        }

        if (!run.FullSpeed)
        {
            var speedStep = controls.Speed.DigitalStep;

            if (speedStep < 0 && run.Speed > 0.25)
                run.Speed /= 2;
            else if (speedStep > 0 && run.Speed < 8.0)
                run.Speed *= 2;
        }
    }

    private void UpdateCursor(double delta)
    {
        if (mouse.Position != run.CursorPosition)
        {
            run.CursorPosition = mouse.Position;
            run.CursorIdleSeconds = 0;
            ShowCursor();
            return;
        }

        run.CursorIdleSeconds += delta;

        if (run.CursorIdleSeconds >= CursorHideDelay)
            HideCursor();
    }

    private void ShowCursor()
    {
        if (!run.CursorHidden)
            return;

        run.CursorHidden = false;
        input.CursorMode = CursorMode.Normal;
    }

    private void HideCursor()
    {
        if (run.CursorHidden)
            return;

        run.CursorHidden = true;
        input.CursorMode = CursorMode.Hidden;
    }

    private struct RunState
    {
        public double CycleAccumulator;
        public double Speed;
        public double SmoothedEffectiveSpeed;
        public bool Paused;
        public bool FullSpeed;
        public double CursorIdleSeconds;
        public Vec2 CursorPosition;
        public bool CursorHidden;
    }
}
