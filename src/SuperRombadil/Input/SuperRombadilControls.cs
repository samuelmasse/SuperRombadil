namespace SuperRombadil;

/// <summary>Registers 2-player 12-button SNES controller and emulator actions onto <see cref="RootInputActions"/>.</summary>
[Root]
public class SuperRombadilControls
{
    private const float StickThreshold = 0.4f;
    private const int AnyPlayer = InputPlayerRouting.AnyPlayer;

    private readonly DigitalAction pause;
    private readonly DigitalAction fastForward;
    private readonly DigitalAction reset;
    private readonly AxisAction speed;
    private readonly PadHandles player1;
    private readonly PadHandles player2;

    public DigitalAction Pause => pause;
    public DigitalAction FastForward => fastForward;
    public DigitalAction Reset => reset;
    public AxisAction Speed => speed;

    public SuperRombadilControls(RootInputActions actions)
    {
        actions.SetPlayerRouting(0, InputPlayerRouting.KeyboardAndGamepad(0));
        actions.SetPlayerRouting(1, InputPlayerRouting.KeyboardAndGamepad(1));

        actions.DefineContext("Emulator", InputPriority.Gameplay + 5, InputBlockPolicy.PassThrough, true);
        actions.DefineContext("Player1", InputPriority.Gameplay, InputBlockPolicy.PassThrough, true);
        actions.DefineContext("Player2", InputPriority.Gameplay, InputBlockPolicy.PassThrough, true);

        var exact = InputActionOptions.DefaultDigital;
        var exactAxis = InputActionOptions.DefaultAxis with { ModifierMatch = InputModifierMatch.Exact };

        pause = actions.DefineDigital("Emulator", "Pause", "Pause / Resume", "Emulator", AnyPlayer, exact,
            InputBinding.Key(Keys.Escape));
        fastForward = actions.DefineDigital("Emulator", "FastForward", "Toggle Fast-Forward", "Emulator", AnyPlayer, exact,
            InputBinding.Key(Keys.P));
        reset = actions.DefineDigital("Emulator", "Reset", "Reset Console", "Emulator", AnyPlayer, exact,
            InputBinding.Key(Keys.R, InputModifierMask.Control));
        speed = actions.DefineAxis("Emulator", "Speed", "Emulation Speed", "Emulator", AnyPlayer, exactAxis,
            InputBinding.Axis(Keys.LeftBracket, Keys.RightBracket))
            .WithLabels("slower", "faster");

        player1 = DefinePad(actions, "Player1", "Player 1", 0, new PadKeys
        {
            B = Keys.Z,
            A = Keys.X,
            Y = Keys.A,
            X = Keys.S,
            L = Keys.Q,
            R = Keys.W,
            Start = Keys.Enter,
            Select = Keys.RightShift,
        }, InputBinding.Arrows());

        player2 = DefinePad(actions, "Player2", "Player 2", 1, new PadKeys
        {
            B = Keys.U,
            A = Keys.O,
            Y = Keys.H,
            X = Keys.N,
            L = Keys.Y,
            R = Keys.M,
            Start = Keys.Backslash,
            Select = Keys.Backspace,
        }, InputBinding.Vec2(Keys.I, Keys.K, Keys.J, Keys.L));
    }

    public SnesButtons ReadPlayer1() => ReadPad(player1);

    public SnesButtons ReadPlayer2() => ReadPad(player2);

    private static PadHandles DefinePad(
        RootInputActions actions,
        string context,
        string category,
        int playerIndex,
        PadKeys keys,
        InputBinding dpadKeys)
    {
        var hold = InputActionOptions.DefaultHold;
        var move = InputActionOptions.DefaultMove with { SocdMode = InputSocdMode.Cancel };

        return new()
        {
            B = actions.DefineDigital(context, "B", "B Button", category, playerIndex, hold,
                InputBinding.Key(keys.B), InputBinding.Gamepad(GamepadButtons.A)),
            A = actions.DefineDigital(context, "A", "A Button", category, playerIndex, hold,
                InputBinding.Key(keys.A), InputBinding.Gamepad(GamepadButtons.B)),
            Y = actions.DefineDigital(context, "Y", "Y Button", category, playerIndex, hold,
                InputBinding.Key(keys.Y), InputBinding.Gamepad(GamepadButtons.X)),
            X = actions.DefineDigital(context, "X", "X Button", category, playerIndex, hold,
                InputBinding.Key(keys.X), InputBinding.Gamepad(GamepadButtons.Y)),
            L = actions.DefineDigital(context, "L", "L Shoulder", category, playerIndex, hold,
                InputBinding.Key(keys.L), InputBinding.Gamepad(GamepadButtons.LeftBumper)),
            R = actions.DefineDigital(context, "R", "R Shoulder", category, playerIndex, hold,
                InputBinding.Key(keys.R), InputBinding.Gamepad(GamepadButtons.RightBumper)),
            Start = actions.DefineDigital(context, "Start", "Start", category, playerIndex, hold,
                InputBinding.Key(keys.Start), InputBinding.Gamepad(GamepadButtons.Start)),
            Select = actions.DefineDigital(context, "Select", "Select", category, playerIndex, hold,
                InputBinding.Key(keys.Select), InputBinding.Gamepad(GamepadButtons.Back)),
            DPad = actions.DefineVector2(context, "DPad", "D-Pad", category, playerIndex, move,
                dpadKeys, InputBinding.DPad(), InputBinding.Stick(GamepadStick.Left)),
        };
    }

    private static SnesButtons ReadPad(in PadHandles pad)
    {
        SnesButtons buttons = SnesButtons.None;

        if (pad.B.IsDown) buttons |= SnesButtons.B;
        if (pad.A.IsDown) buttons |= SnesButtons.A;
        if (pad.Y.IsDown) buttons |= SnesButtons.Y;
        if (pad.X.IsDown) buttons |= SnesButtons.X;
        if (pad.L.IsDown) buttons |= SnesButtons.L;
        if (pad.R.IsDown) buttons |= SnesButtons.R;
        if (pad.Start.IsDown) buttons |= SnesButtons.Start;
        if (pad.Select.IsDown) buttons |= SnesButtons.Select;

        var dpad = pad.DPad.Value;

        if (dpad.X < -StickThreshold) buttons |= SnesButtons.Left;
        else if (dpad.X > StickThreshold) buttons |= SnesButtons.Right;

        if (dpad.Y < -StickThreshold) buttons |= SnesButtons.Up;
        else if (dpad.Y > StickThreshold) buttons |= SnesButtons.Down;

        return buttons;
    }

    private struct PadKeys
    {
        public Keys B;
        public Keys A;
        public Keys Y;
        public Keys X;
        public Keys L;
        public Keys R;
        public Keys Start;
        public Keys Select;
    }

    private struct PadHandles
    {
        public DigitalAction B;
        public DigitalAction A;
        public DigitalAction Y;
        public DigitalAction X;
        public DigitalAction L;
        public DigitalAction R;
        public DigitalAction Start;
        public DigitalAction Select;
        public Vector2Action DPad;
    }
}
