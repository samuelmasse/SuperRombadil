namespace SuperRombadil;

/// <summary>Registers 2-player 12-button SNES controller and emulator actions onto <see cref="RootInputActions"/>.</summary>
[Root]
public partial class SuperRombadilControls
{
    private const float StickThreshold = 0.4f;
    private const int AnyPlayer = InputPlayerRouting.AnyPlayer;

    private readonly RootInputActions actions;
    private readonly RootInputPrompts prompts;
    private readonly InputRebindCapture capture;
    private readonly Contexts ctx;
    private readonly EmulatorHandles emulator;
    private readonly PadHandles player1;
    private readonly PadHandles player2;
    private RebindState rebind;

    public InputContext PauseMenuContext => ctx.PauseMenu;
    public InputContext BridgeContext => ctx.Bridge;
    public DigitalAction Bridge => emulator.Bridge;
    public DigitalAction Pause => emulator.Pause;
    public DigitalAction FastForward => emulator.FastForward;
    public DigitalAction Reset => emulator.Reset;
    public DigitalAction QuickSave => emulator.QuickSave;
    public DigitalAction QuickLoad => emulator.QuickLoad;
    public DigitalAction Mute => emulator.Mute;
    public AxisAction Speed => emulator.Speed;
    public AxisAction Volume => emulator.Volume;

    public long Revision => actions.Revision;
    public int DefinitionCount => actions.Definitions.Count;
    public bool IsCapturingRebind => capture.IsCapturing;
    public InputActionId CapturingAction => rebind.ActionId;
    public int CapturingStep => rebind.CompositeStep;
    public int CapturingBindingIndex => rebind.BindingIndex;
    public string RebindPreview => capture.LivePreview;

    public SuperRombadilControls(RootInputActions actions, RootInputPrompts prompts)
    {
        this.actions = actions;
        this.prompts = prompts;
        capture = new(actions, prompts);
        rebind.CompositeStep = -1;
        rebind.BindingIndex = -1;

        actions.SetPlayerRouting(0, InputPlayerRouting.KeyboardAndGamepad(0));
        actions.SetPlayerRouting(1, InputPlayerRouting.KeyboardAndGamepad(1));

        ctx = DefineContexts(actions);
        emulator = DefineEmulatorActions(actions);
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
            R = Keys.Comma,
            Start = Keys.Backslash,
            Select = Keys.Backspace,
        }, InputBinding.Vec2(Keys.I, Keys.K, Keys.J, Keys.L));
    }

    public static EngineShortcutsSetup CreateEngineShortcutsSetup() => new(new()
    {
        FullscreenBindings =
        [
            InputBinding.Key(Keys.F11),
            InputBinding.Gamepad(GamepadButtons.Y),
        ],
        VSyncBindings = [InputBinding.Key(Keys.F12)],
    });

    public static PerfOverlaySetup CreatePerfOverlaySetup() => new(new()
    {
        CycleBindings =
        [
            InputBinding.Key(Keys.F3),
            InputBinding.Gamepad(GamepadButtons.LeftThumb),
        ],
    });

    public void EnsureRegistered() { }

    public void SetGameplayContextsEnabled(bool enabled)
    {
        ctx.Player1.SetEnabled(enabled);
        ctx.Player2.SetEnabled(enabled);
    }

    public SnesButtons ReadPlayer1() => ReadPad(player1);

    public SnesButtons ReadPlayer2() => ReadPad(player2);

    /// <summary>Collects player-relevant controls in display order, excluding internal UI navigation actions.</summary>
    public void CollectRebindRows(List<SuperRombadilControlRebindRow> rows)
    {
        rows.Clear();
        ReadOnlySpan<string> contextOrder = ["Player1", "Player2", "BridgeTrigger", "Emulator", "Engine"];

        for (var c = 0; c < contextOrder.Length; c++)
        {
            var contextName = contextOrder[c];
            var defs = actions.Definitions;

            for (var i = 0; i < defs.Count; i++)
            {
                var def = defs[i];

                if (!def.Id.Context.Equals(contextName, StringComparison.Ordinal))
                    continue;

                AppendDefinitionRows(def, rows);
            }
        }
    }

    /// <summary>Collects active binding pills currently assigned to one control row.</summary>
    public void CollectRowBindings(InputActionId id, int compositeStep, List<SuperRombadilControlBindingSlot> slots)
    {
        slots.Clear();

        if (!actions.TryGetDefinition(id, out var def))
            return;

        var glyphStyle = actions.Devices.ResolveGlyphStyle(actions.Settings.Gamepad.GlyphPreference);
        var bindings = def.Bindings;

        if (compositeStep < 0)
        {
            for (var i = 0; i < bindings.Length; i++)
            {
                var label = FormatPillLabel(prompts.FormatBinding(bindings[i], glyphStyle), bindings[i].IsGamepad);

                if (label.Length > 0)
                    slots.Add(new(i, label, bindings[i].IsGamepad));
            }

            return;
        }

        for (var i = 0; i < bindings.Length; i++)
        {
            var b = bindings[i];

            if (b.Kind is not (InputBindingKind.AxisComposite or InputBindingKind.Vector2Composite)
                || (uint)compositeStep >= (uint)b.Steps.Length)
                continue;

            var step = b.Steps[compositeStep];

            if (!step.IsEmpty)
            {
                var label = FormatPillLabel(prompts.FormatStep(step, glyphStyle), step.IsGamepad);
                slots.Add(new(i, label, step.IsGamepad));
            }
        }
    }

    private static Contexts DefineContexts(RootInputActions actions)
    {
        var pauseMenu = actions.DefineContext("PauseMenu", InputPriority.PauseMenu, InputBlockPolicy.BlockAll, false);
        var bridge = actions.DefineContext("Bridge", InputPriority.CommandBar, InputBlockPolicy.PassThrough, false);
        actions.DefineContext("BridgeTrigger", InputPriority.CommandBar + 10, InputBlockPolicy.PassThrough, true);
        var emulatorContext = actions.DefineContext("Emulator", InputPriority.CommandBar + 5, InputBlockPolicy.PassThrough, true);
        emulatorContext.SetGamepadGate(bridge);
        var engineContext = actions.DefineContext(
            EngineShortcutsScript.ContextName, InputPriority.Engine, InputBlockPolicy.PassThrough, true);
        engineContext.SetGamepadGate(bridge);
        var p1 = actions.DefineContext("Player1", InputPriority.Gameplay, InputBlockPolicy.PassThrough, true);
        var p2 = actions.DefineContext("Player2", InputPriority.Gameplay, InputBlockPolicy.PassThrough, true);
        return new() { PauseMenu = pauseMenu, Bridge = bridge, Player1 = p1, Player2 = p2 };
    }

    private static EmulatorHandles DefineEmulatorActions(RootInputActions actions)
    {
        var exact = InputActionOptions.DefaultDigital;
        var hold = InputActionOptions.DefaultHold;
        var exactAxis = InputActionOptions.DefaultAxis with { ModifierMatch = InputModifierMatch.Exact };

        return new()
        {
            Bridge = actions.DefineDigital("BridgeTrigger", "Bridge", "Control Bridge (Hold)", "Emulator", AnyPlayer, hold,
                InputBinding.GamepadAxis(GamepadAxis.LeftTrigger)),
            Pause = actions.DefineDigital("Emulator", "Pause", "Pause / Menu", "Emulator", AnyPlayer, exact,
                InputBinding.Key(Keys.Escape),
                InputBinding.Gamepad(GamepadButtons.Start)),
            FastForward = actions.DefineDigital("Emulator", "FastForward", "Fast-Forward", "Emulator", AnyPlayer, exact,
                InputBinding.Key(Keys.P),
                InputBinding.GamepadAxis(GamepadAxis.RightTrigger)),
            QuickSave = actions.DefineDigital("Emulator", "QuickSave", "Quick Save", "Emulator", AnyPlayer, exact,
                InputBinding.Key(Keys.F5),
                InputBinding.Gamepad(GamepadButtons.RightBumper)),
            QuickLoad = actions.DefineDigital("Emulator", "QuickLoad", "Quick Load", "Emulator", AnyPlayer, exact,
                InputBinding.Key(Keys.F9),
                InputBinding.Gamepad(GamepadButtons.LeftBumper)),
            Mute = actions.DefineDigital("Emulator", "Mute", "Mute Audio", "Emulator", AnyPlayer, exact,
                InputBinding.Key(Keys.M),
                InputBinding.Gamepad(GamepadButtons.RightThumb)),
            Speed = actions.DefineAxis("Emulator", "Speed", "Speed", "Emulator", AnyPlayer, exactAxis,
                InputBinding.Axis(Keys.LeftBracket, Keys.RightBracket),
                InputBinding.Axis(
                    InputStep.GamepadAxisNegative(GamepadAxis.LeftX),
                    InputStep.GamepadAxisPositive(GamepadAxis.LeftX)))
                .WithLabels("slower", "faster"),
            Volume = actions.DefineAxis("Emulator", "Volume", "Volume", "Emulator", AnyPlayer, exactAxis,
                InputBinding.Axis(Keys.Minus, Keys.Equal),
                InputBinding.Axis(
                    InputStep.GamepadAxisPositive(GamepadAxis.LeftY),
                    InputStep.GamepadAxisNegative(GamepadAxis.LeftY)))
                .WithLabels("down", "up"),
            Reset = actions.DefineDigital("Emulator", "Reset", "Reset Console", "Emulator", AnyPlayer, exact,
                InputBinding.Key(Keys.R, InputModifierMask.Control)),
        };
    }

    private static string FormatPillLabel(string raw, bool isGamepad) =>
        raw.Length == 0 ? string.Empty : isGamepad ? $"Pad {raw}" : raw;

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
            DPad = actions.DefineVector2(context, "DPad", "D-Pad", category, playerIndex, move,
                dpadKeys, InputBinding.DPad(), InputBinding.Stick(GamepadStick.Left)),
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

    private struct Contexts
    {
        public InputContext PauseMenu;
        public InputContext Bridge;
        public InputContext Player1;
        public InputContext Player2;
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

    private struct EmulatorHandles
    {
        public DigitalAction Bridge;
        public DigitalAction Pause;
        public DigitalAction FastForward;
        public DigitalAction Reset;
        public DigitalAction QuickSave;
        public DigitalAction QuickLoad;
        public DigitalAction Mute;
        public AxisAction Speed;
        public AxisAction Volume;
    }

    private struct PadHandles
    {
        public Vector2Action DPad;
        public DigitalAction B;
        public DigitalAction A;
        public DigitalAction Y;
        public DigitalAction X;
        public DigitalAction L;
        public DigitalAction R;
        public DigitalAction Start;
        public DigitalAction Select;
    }

    private struct RebindState
    {
        public InputActionId ActionId;
        public int CompositeStep;
        public int BindingIndex;
    }
}
