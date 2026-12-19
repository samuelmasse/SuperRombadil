using AlvorKit;

namespace SuperRombadil;

[TestClass]
public class SuperRombadilControlsTest
{
    [TestMethod]
    public void PlayersRouteTwelveButtonsIndependentlyAndSocdNeutralCancelsOpposites()
    {
        var host = new FakeWindowHost();
        var loop = new WindowLoop(host);
        var actions = new RootInputActions(loop);
        var controls = new SuperRombadilControls(actions, new(actions));

        SnesButtons p1 = 0;
        SnesButtons p2 = 0;
        var resetHit = false;
        loop.Update += dt =>
        {
            actions.Update(dt);
            p1 = controls.ReadPlayer1();
            p2 = controls.ReadPlayer2();
            resetHit |= controls.Reset.WasPressed;
        };

        // Player 1 keyboard B + L + Right while Player 2 uses gamepad 2 X + R + Up.
        host.RaiseKeyDown(Keys.Z);
        host.RaiseKeyDown(Keys.Q);
        host.RaiseKeyDown(Keys.Right);
        host.Gamepads[0] = new(GamepadButtons.None, default, default, 0f, 0f);
        host.Gamepads[1] = new(GamepadButtons.Y | GamepadButtons.RightBumper | GamepadButtons.DPadUp, default, default, 0f, 0f);
        host.RaiseUpdate();

        Assert.AreEqual(SnesButtons.B | SnesButtons.L | SnesButtons.Right, p1);
        Assert.AreEqual(SnesButtons.X | SnesButtons.R | SnesButtons.Up, p2);
        Assert.IsFalse(resetHit);

        host.RaiseKeyDown(Keys.Left);
        host.RaiseUpdate();
        Assert.AreEqual(SnesButtons.B | SnesButtons.L, p1);
        host.RaiseKeyUp(Keys.Left);
        host.RaiseKeyUp(Keys.Right);
        host.RaiseKeyUp(Keys.Q);
        host.RaiseKeyUp(Keys.Z);
        host.Gamepads[1] = null;

        host.RaiseKeyDown(Keys.LeftControl);
        host.RaiseKeyDown(Keys.R);
        host.RaiseUpdate();

        Assert.IsTrue(resetHit);
        Assert.AreEqual(SnesButtons.None, p2);
    }

    [TestMethod]
    public void ControlsTomlExportsBothSnesPlayersAndEmulatorSections()
    {
        var host = new FakeWindowHost();
        var loop = new WindowLoop(host);
        var actions = new RootInputActions(loop);
        var controls = new SuperRombadilControls(actions, new(actions));
        controls.EnsureRegistered();

        var toml = InputConfigStore.Serialize(actions.ExportDocument());

        Assert.Contains("[Players]", toml);
        Assert.Contains("Player1 = \"KeyboardAndGamepad1\"", toml);
        Assert.Contains("Player2 = \"KeyboardAndGamepad2\"", toml);
        Assert.Contains("[Actions.BridgeTrigger]", toml);
        Assert.Contains("Bridge = [\"Pad.LT\"]", toml);
        Assert.Contains("[Actions.Emulator]", toml);
        Assert.Contains("[Actions.Player1]", toml);
        Assert.Contains("[Actions.Player2]", toml);
        Assert.Contains("Reset = [\"Ctrl+Key.R\"]", toml);
        Assert.Contains("QuickSave = [\"Key.F5\", \"Pad.RB\"]", toml);
        Assert.Contains("QuickLoad = [\"Key.F9\", \"Pad.LB\"]", toml);
        Assert.Contains("Mute = [\"Key.M\", \"Pad.R3\"]", toml);

        var diagnostics = new List<InputConfigDiagnostic>();
        Assert.IsTrue(InputConfigStore.TryParse(toml, diagnostics, out _));
        Assert.AreEqual(0, diagnostics.Count);
    }

    [TestMethod]
    public void RebindCollectsPlayerControlsInOrderAndRebindsCleanly()
    {
        var host = new FakeWindowHost();
        var loop = new WindowLoop(host);
        var actions = new RootInputActions(loop);
        var controls = new SuperRombadilControls(actions, new(actions));
        var pollResult = 0;
        loop.Update += dt =>
        {
            actions.Update(dt);
            pollResult = controls.PollRebind();
        };

        var rows = new List<SuperRombadilControlRebindRow>();
        controls.CollectRebindRows(rows);

        Assert.IsTrue(rows.Count > 20);
        Assert.AreEqual("Player 1", rows[0].Category);
        Assert.AreEqual("D-Pad Up", rows[0].DisplayName);
        Assert.IsFalse(rows.Any(r => r.Category == "Ui"));
        Assert.AreEqual("Control Bridge (Hold)", rows.First(r => r.Category == "Emulator").DisplayName);

        var aRow = rows.First(r => r.Category == "Player 1" && r.DisplayName == "A Button");
        var slots = new List<SuperRombadilControlBindingSlot>();
        controls.CollectRowBindings(aRow.ActionId, aRow.CompositeStep, slots);
        Assert.AreEqual(2, slots.Count);
        Assert.IsFalse(slots[0].IsGamepad);
        Assert.IsTrue(slots[1].IsGamepad);
        Assert.StartsWith("Pad ", slots[1].Label);

        controls.BeginRebind(aRow.ActionId, aRow.CompositeStep, 0);
        Assert.IsTrue(controls.IsCapturingRebind);
        host.RaiseUpdate();
        Assert.AreEqual(0, pollResult);

        host.RaiseKeyDown(Keys.C);
        host.RaiseUpdate();
        Assert.AreEqual(1, pollResult);
        Assert.IsFalse(controls.IsCapturingRebind);

        controls.CollectRowBindings(aRow.ActionId, aRow.CompositeStep, slots);
        Assert.AreEqual("C", slots[0].Label);

        controls.ClearBinding(aRow.ActionId, aRow.CompositeStep, 0);
        controls.CollectRowBindings(aRow.ActionId, aRow.CompositeStep, slots);
        Assert.AreEqual(1, slots.Count);
        Assert.IsTrue(slots[0].IsGamepad);
    }

    [TestMethod]
    public void ContextualBridgeSeparatesSnesShouldersFromQuickSaveAndQuickLoad()
    {
        var host = new FakeWindowHost();
        var loop = new WindowLoop(host);
        var actions = new RootInputActions(loop);
        var controls = new SuperRombadilControls(actions, new(actions));

        InputContextLease bridgeLease = default;
        var bridgeDown = false;
        var saveHit = false;
        var loadHit = false;
        var pauseHit = false;
        SnesButtons p1 = 0;

        loop.Update += dt =>
        {
            actions.Update(dt);
            bridgeDown = controls.Bridge.IsDown;
            saveHit = controls.QuickSave.WasPressed;
            loadHit = controls.QuickLoad.WasPressed;
            pauseHit = controls.Pause.WasPressed;
            p1 = controls.ReadPlayer1();

            if (bridgeDown && !bridgeLease.IsActive)
            {
                bridgeLease = controls.BridgeContext.Acquire();
                controls.SetGameplayContextsEnabled(false);
            }
            else if (!bridgeDown && bridgeLease.IsActive)
            {
                bridgeLease.Dispose();
                controls.SetGameplayContextsEnabled(true);
            }
        };

        // Bare LB + RB press SNES L + R during gameplay without triggering QuickLoad/QuickSave.
        host.Gamepads[0] = new(GamepadButtons.LeftBumper | GamepadButtons.RightBumper, default, default, 0f, 0f);
        host.RaiseUpdate();
        Assert.IsFalse(bridgeDown);
        Assert.IsFalse(saveHit);
        Assert.IsFalse(loadHit);
        Assert.AreEqual(SnesButtons.L | SnesButtons.R, p1);

        // Hold Bridge (LT): LB/RB/Start trigger QuickLoad/QuickSave/Pause while SNES gameplay buttons stay suppressed.
        host.Gamepads[0] = new(GamepadButtons.None, default, default, 0.9f, 0f);
        host.RaiseUpdate();
        Assert.IsTrue(bridgeDown);

        host.Gamepads[0] = new(GamepadButtons.LeftBumper | GamepadButtons.RightBumper | GamepadButtons.Start, default, default, 0.9f, 0f);
        host.RaiseUpdate();
        Assert.IsTrue(saveHit);
        Assert.IsTrue(loadHit);
        Assert.IsTrue(pauseHit);
        Assert.AreEqual(SnesButtons.None, p1);

        bridgeLease.Dispose();
    }

    private class FakeWindowHost : IWindowHost
    {
        private bool isExiting;
        private bool isFocused = true;
        private bool isFullscreen;
        private bool isVisible = true;
        private Vec2u clientSize = new(1280u, 720u);
        private Vec2u monitorSize = new(1920u, 1080u);
        private float monitorScale = 1f;
        private int monitorIndex;
        private Vec2 mousePosition;
        private WindowState windowState;
        private CursorMode cursorMode;
        private CursorShape cursorShape;
        private VSyncMode vsyncMode;
        private int maxFps;
        private int backgroundMaxFps = 30;
        private string title = string.Empty;
        private string clipboard = string.Empty;
        private readonly GamepadState?[] gamepads = new GamepadState?[16];

        public event Action? Closing { add { } remove { } }
        public event Action<WindowFrameEvent>? UpdateFrame;
        public event Action<WindowFrameEvent>? RenderFrame { add { } remove { } }
        public event Action<WindowMouseButtonEvent>? MouseDown { add { } remove { } }
        public event Action<WindowMouseButtonEvent>? MouseUp { add { } remove { } }
        public event Action<WindowMouseWheelEvent>? MouseWheel { add { } remove { } }
        public event Action<WindowMouseMoveEvent>? MouseMove { add { } remove { } }
        public event Action<WindowKeyEvent>? KeyDown;
        public event Action<WindowKeyEvent>? KeyUp;
        public event Action<WindowPositionEvent>? Move { add { } remove { } }
        public event Action<WindowResizeEvent>? Resize { add { } remove { } }
        public event Action<WindowTextInputEvent>? TextInput { add { } remove { } }
        public event Action<bool>? FocusChanged { add { } remove { } }
        public event Action<int, bool>? GamepadConnectionChanged { add { } remove { } }
        public event Action<WindowFileDropEvent>? FilesDropped { add { } remove { } }

        public bool IsExiting { get => isExiting; set => isExiting = value; }
        public bool IsFocused { get => isFocused; set => isFocused = value; }
        public bool IsFullscreen { get => isFullscreen; set => isFullscreen = value; }
        public bool IsVisible { get => isVisible; set => isVisible = value; }
        public Vec2u ClientSize { get => clientSize; set => clientSize = value; }
        public Vec2u MonitorSize { get => monitorSize; set => monitorSize = value; }
        public float MonitorScale { get => monitorScale; set => monitorScale = value; }
        public int MonitorIndex { get => monitorIndex; set => monitorIndex = value; }
        public Vec2 MousePosition { get => mousePosition; set => mousePosition = value; }
        public WindowState WindowState { get => windowState; set => windowState = value; }
        public CursorMode CursorMode { get => cursorMode; set => cursorMode = value; }
        public CursorShape CursorShape { get => cursorShape; set => cursorShape = value; }
        public VSyncMode VSyncMode { get => vsyncMode; set => vsyncMode = value; }
        public int MaxFps { get => maxFps; set => maxFps = value; }
        public int BackgroundMaxFps { get => backgroundMaxFps; set => backgroundMaxFps = value; }
        public string Title { get => title; set => title = value; }
        public string Clipboard { get => clipboard; set => clipboard = value; }
        public GamepadState?[] Gamepads => gamepads;

        public void GetMonitors(List<MonitorInfo> destination) => destination.Clear();
        public void Close() => isExiting = true;
        public void SwapBuffers() { }
        public void Run() { }
        public void SetIcon(Vec2u size, ReadOnlySpan<Vec4u8> pixels) { }
        public void SetIcons(ReadOnlySpan<WindowIconImage> images) { }
        public bool UpdateGamepadMappings(string mappings) => true;

        public bool TryGetGamepad(int index, out GamepadState state)
        {
            state = gamepads[index] ?? default;
            return gamepads[index].HasValue;
        }

        public bool TryGetGamepadInfo(int index, out GamepadInfo info)
        {
            var connected = gamepads[index].HasValue;
            info = new(index, connected, connected, connected ? $"Pad {index + 1}" : string.Empty, string.Empty, GamepadGlyphStyle.Xbox);
            return connected;
        }

        public bool TryGetRawJoystick(
            int index, Span<float> axes, out int axisCount, Span<byte> buttons, out int buttonCount, Span<byte> hats, out int hatCount)
        {
            axisCount = buttonCount = hatCount = 0;
            return false;
        }

        public bool TryGetKeyName(Keys key, Span<char> destination, out int written)
        {
            written = 0;
            return false;
        }

        public void RaiseKeyDown(Keys key) => KeyDown?.Invoke(new(key, false));
        public void RaiseKeyUp(Keys key) => KeyUp?.Invoke(new(key, false));
        public void RaiseUpdate() => UpdateFrame?.Invoke(new(0.016, 0.016));
    }
}
