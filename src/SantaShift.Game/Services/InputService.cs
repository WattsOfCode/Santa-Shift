using System.Numerics;
using Raylib_cs;
using SantaShift.Game.App;
using SantaShift.Game.Views.UI;
using SantaShift.Core.Models;
using SantaShift.Core.Rules;

namespace SantaShift.Game.Services;

public enum InputAction
{
    Interact, Confirm, Back, Pause, ToggleMode, Restart, Quit,

    /// <summary>Menu navigation: arrows, the bound move keys, the D-pad and flicks of the left stick.</summary>
    MenuUp, MenuDown, MenuLeft, MenuRight,

    /// <summary>Switch settings tabs: Tab / LB / RB.</summary>
    TabPrev, TabNext,

    /// <summary>Settings: clear the selected binding (Backspace / Delete, controller X).</summary>
    ClearBinding,

    /// <summary>Left mouse button (clicking a ribbon spool, a perk card).</summary>
    Click,

    /// <summary>Pick a part in the bench minigame. Part1 + (n - 1) is part key n (1 to 4 are rebindable).</summary>
    Part1, Part2, Part3, Part4, Part5, Part6, Part7, Part8, Part9,
}

/// <summary>
/// Reads player input from the keyboard, mouse, one controller and a phone's screen. Swappable.
/// Presses are latched until a step consumes them, so a quick tap is never lost and a held key never repeats
/// (GDD section 7); a press nobody reads within a quarter of a second is dropped, so it can't fire later somewhere else.
/// </summary>
public interface IInputService
{
    /// <summary>Call once per rendered frame.</summary>
    void Poll();

    /// <summary>Movement direction, length 0..1, same speed diagonally (keys, D-pad or left stick).</summary>
    Vector2 Move();

    /// <summary>True once per press.</summary>
    bool ConsumePressed(InputAction action);

    /// <summary>The part key (1-9) pressed since the last call, or 0. Earlier presses come out first.</summary>
    int ConsumePartKey()
    {
        for (int n = 1; n <= 9; n++)
            if (ConsumePressed(InputAction.Part1 + (n - 1))) return n;
        return 0;
    }

    /// <summary>True while a rebindable action (a <see cref="ControlBindings"/> name) is held on the keyboard, mouse or controller.</summary>
    bool IsHeld(string binding);

    /// <summary>What to press for a rebindable action on the device used last.</summary>
    string LabelFor(string binding);

    /// <summary>For rebinding: the mouse button pressed this frame (any but the left, which clicks the menu).</summary>
    bool TryCaptureMouse(out string button);

    /// <summary>Forgets pending presses. Called on every screen change so one press can't act twice.</summary>
    void Clear();

    /// <summary>
    /// How far to turn the camera this frame, in mouse pixels: the mouse plus the right stick. Zero while the mouse is
    /// not captured (menus).
    /// </summary>
    Vector2 Look();

    /// <summary>Hides and locks the cursor for mouse look (true), or frees it for menus (false).</summary>
    void SetMouseCaptured(bool captured);

    /// <summary>Where the mouse pointer (or the last tap) is, in window pixels.</summary>
    Vector2 Pointer() => Raylib.GetMousePosition();

    /// <summary>True while the left mouse button, or the finger that tapped, is down (dragging a slider).</summary>
    bool PointerHeld => Raylib.IsMouseButtonDown(MouseButton.Left);

    /// <summary>True when the controller was used last (prompts then show its buttons).</summary>
    bool UsingGamepad { get; }

    /// <summary>True when fingers on the screen were used last: things are tapped, and prompts name no keys.</summary>
    bool UsingTouch => false;

    /// <summary>The stick and buttons on a phone's screen (null where there are none).</summary>
    TouchPad? Touch => null;

    /// <summary>What to press for an action on the device used last, for prompts ("E", "A", "1"...). Nothing on a phone, except the parts' numbers.</summary>
    string Label(InputAction action);

    /// <summary>A button's or hint's words with the key in front ("Enter  Next round"), or just the words on a phone, where it is tapped.</summary>
    string Press(InputAction action, string what) => UsingTouch ? what : $"{Label(action)}  {what}";

    /// <summary>A prompt with its [use] filled in; on a phone it goes, since the prompt and the use button are what is tapped.</summary>
    string? Prompt(string? text) => UsingTouch ? text?.Replace("[use]  ", "") : text?.Replace("[use]", Label(InputAction.Interact));

    /// <summary>Uses these bindings from now on (after a change in Settings > Controls).</summary>
    void Apply(ControlBindings bindings);

    /// <summary>For rebinding: the keyboard key pressed this frame (Raylib name), if any. Esc, Enter are never offered.</summary>
    bool TryCaptureKey(out string key);

    /// <summary>For rebinding: the controller button pressed this frame (Raylib name), if any. Start is never offered.</summary>
    bool TryCaptureButton(out string button);
}

public sealed class PlayerInputService : IInputService
{
    /// <summary>Right stick at full tilt turns the camera like this many mouse pixels per second.</summary>
    private const float StickLookPixelsPerSecond = 1200f;
    private const float StickDeadZone = 0.2f;
    /// <summary>The camera-turn keys turn it like this many mouse pixels per second (about 120 degrees a second).</summary>
    private const float KeyLookPixelsPerSecond = 800f;
    private const double LatchSeconds = 0.25;

    // Fixed controls that always work, whatever the bindings say.
    private static readonly Dictionary<InputAction, KeyboardKey[]> FixedKeys = new()
    {
        [InputAction.Confirm] = [KeyboardKey.Enter, KeyboardKey.KpEnter, KeyboardKey.Space],
        [InputAction.Back] = [KeyboardKey.Escape],
        [InputAction.Pause] = [KeyboardKey.Escape, KeyboardKey.P],
        [InputAction.ToggleMode] = [KeyboardKey.Tab],
        [InputAction.Restart] = [KeyboardKey.R],
        [InputAction.Quit] = [KeyboardKey.Q],
        [InputAction.MenuUp] = [KeyboardKey.Up],
        [InputAction.MenuDown] = [KeyboardKey.Down],
        [InputAction.MenuLeft] = [KeyboardKey.Left],
        [InputAction.MenuRight] = [KeyboardKey.Right],
        [InputAction.TabNext] = [KeyboardKey.Tab, KeyboardKey.PageDown],
        [InputAction.TabPrev] = [KeyboardKey.PageUp],
        [InputAction.ClearBinding] = [KeyboardKey.Backspace, KeyboardKey.Delete],
        [InputAction.Part5] = [KeyboardKey.Five, KeyboardKey.Kp5],
        [InputAction.Part6] = [KeyboardKey.Six, KeyboardKey.Kp6],
        [InputAction.Part7] = [KeyboardKey.Seven, KeyboardKey.Kp7],
        [InputAction.Part8] = [KeyboardKey.Eight, KeyboardKey.Kp8],
        [InputAction.Part9] = [KeyboardKey.Nine, KeyboardKey.Kp9],
    };

    private static readonly Dictionary<InputAction, GamepadButton[]> FixedButtons = new()
    {
        [InputAction.Confirm] = [GamepadButton.RightFaceDown],
        [InputAction.Back] = [GamepadButton.RightFaceRight],
        [InputAction.Pause] = [GamepadButton.MiddleRight],
        [InputAction.MenuUp] = [GamepadButton.LeftFaceUp],
        [InputAction.MenuDown] = [GamepadButton.LeftFaceDown],
        [InputAction.MenuLeft] = [GamepadButton.LeftFaceLeft],
        [InputAction.MenuRight] = [GamepadButton.LeftFaceRight],
        [InputAction.TabPrev] = [GamepadButton.LeftTrigger1],
        [InputAction.TabNext] = [GamepadButton.RightTrigger1],
        [InputAction.ClearBinding] = [GamepadButton.RightFaceLeft],
        [InputAction.ToggleMode] = [GamepadButton.RightFaceUp],
    };

    /// <summary>Which rebindable action feeds which input actions (the move keys also steer menus).</summary>
    private static readonly (string Bind, InputAction[] Actions)[] BoundActions =
    [
        (ControlBindings.MoveUp, [InputAction.MenuUp]),
        (ControlBindings.MoveDown, [InputAction.MenuDown]),
        (ControlBindings.MoveLeft, [InputAction.MenuLeft]),
        (ControlBindings.MoveRight, [InputAction.MenuRight]),
        (ControlBindings.Interact, [InputAction.Interact, InputAction.Confirm]),
        (ControlBindings.Part1, [InputAction.Part1]),
        (ControlBindings.Part2, [InputAction.Part2]),
        (ControlBindings.Part3, [InputAction.Part3]),
        (ControlBindings.Part4, [InputAction.Part4]),
        (ControlBindings.CameraLeft, []), // held, read by Look()
        (ControlBindings.CameraRight, []),
        (ControlBindings.Run, []),
        (ControlBindings.Drift, []),
        (ControlBindings.Throw, []),
    ];

    private readonly Dictionary<string, KeyboardKey[]> _keys = new();
    private readonly Dictionary<string, MouseButton[]> _mouse = new();
    private readonly Dictionary<string, GamepadButton?> _buttons = new();
    private ControlBindings _bindings = ControlBindings.Defaults();

    private readonly Dictionary<InputAction, double> _latched = new();
    private const int MaxPads = 4; // as many as Raylib keeps
    private int _pad = -1;
    private readonly bool[] _available = new bool[MaxPads], _active = new bool[MaxPads];
    private float _lastStickY, _lastStickX;
    private int _capturedKey, _capturedButton;
    private double _capturedKeyAt, _capturedButtonAt;

    private enum Device { Keys, Pad, Fingers }
    private Device _device = BrowserPage.Phone ? Device.Fingers : Device.Keys;

    public bool UsingGamepad => _device == Device.Pad;
    public bool UsingTouch => _device == Device.Fingers;

    public TouchPad Touch { get; } = new();

    public PlayerInputService(ControlBindings bindings) => Apply(bindings);

    public void Apply(ControlBindings bindings)
    {
        _bindings = bindings;
        _keys.Clear();
        _mouse.Clear();
        _buttons.Clear();
        foreach (var action in ControlBindings.Actions)
        {
            _keys[action] = Enumerable.Range(0, ControlBindings.KeySlots)
                .Select(i => Enum.TryParse<KeyboardKey>(bindings.KeyAt(action, i), out var k) ? k : KeyboardKey.Null)
                .Where(k => k != KeyboardKey.Null).ToArray();
            _mouse[action] = Enumerable.Range(0, ControlBindings.KeySlots).Select(i => bindings.KeyAt(action, i))
                .Where(k => k.StartsWith("Mouse")).Select(k => Enum.TryParse<MouseButton>(k[5..], out var m) ? m : (MouseButton?)null)
                .Where(m => m != null).Select(m => m!.Value).ToArray();
            _buttons[action] = Enum.TryParse<GamepadButton>(bindings.PadFor(action), out var b) ? b : null;
        }
    }

    public void Poll()
    {
        double now = Raylib.GetTime();
        void Latch(InputAction a) => _latched[a] = now;

        if (BrowserPage.MouseTaken) { BrowserPage.MouseTaken = false; if (_captured) Latch(InputAction.Pause); }
        PollFingers(Latch);

        foreach (var (action, keys) in FixedKeys)
            foreach (var key in keys)
                if (Raylib.IsKeyPressed(key)) { Latch(action); _device = Device.Keys; }

        foreach (var (bind, actions) in BoundActions)
            foreach (var key in _keys[bind])
                if (Raylib.IsKeyPressed(key)) { foreach (var a in actions) Latch(a); _device = Device.Keys; }
        foreach (var (bind, actions) in BoundActions)
            foreach (var button in _mouse[bind])
                if (Raylib.IsMouseButtonPressed(button)) { foreach (var a in actions) Latch(a); _device = Device.Keys; }

        if (Raylib.GetMouseDelta().LengthSquared() > 4) _device = Device.Keys;
        if (Raylib.IsMouseButtonPressed(MouseButton.Left)) { Latch(InputAction.Click); _device = Device.Keys; }
        if (Raylib.IsMouseButtonPressed(MouseButton.Right)) { Latch(InputAction.Back); _device = Device.Keys; } // right click backs out of menus

        // The controller the player is using: the one touched last, so a device that reports nothing can't hide a working pad.
        for (int i = 0; i < MaxPads; i++) (_available[i], _active[i]) = (Raylib.IsGamepadAvailable(i), Raylib.IsGamepadAvailable(i) && Touched(i));
        int pad = GamepadInfo.ChoosePad(_pad, _available, _active);
        if (pad != _pad)
        {
            _pad = pad;
            (_lastStickX, _lastStickY) = (0, 0);
            InputNames.Layout = pad >= 0 ? GamepadInfo.LayoutFor(PadName(pad)) : ControllerLayout.Xbox;
        }
        InputNames.Pad = _pad;
        if (_pad >= 0)
        {
            foreach (var (action, buttons) in FixedButtons)
                foreach (var b in buttons)
                    if (Raylib.IsGamepadButtonPressed(_pad, b)) { Latch(action); _device = Device.Pad; }
            foreach (var (bind, actions) in BoundActions)
                if (_buttons[bind] is { } b && Raylib.IsGamepadButtonPressed(_pad, b)) { foreach (var a in actions) Latch(a); _device = Device.Pad; }

            int pressed = Raylib.GetGamepadButtonPressed();
            if (pressed > 0 && Raylib.IsGamepadButtonPressed(_pad, (GamepadButton)pressed)) (_capturedButton, _capturedButtonAt) = (pressed, now);

            // Flicking the left stick steps through menus like the D-pad.
            var stick = LeftStick();
            if (stick.Y < -0.5f && _lastStickY >= -0.5f) Latch(InputAction.MenuUp);
            if (stick.Y > 0.5f && _lastStickY <= 0.5f) Latch(InputAction.MenuDown);
            if (stick.X < -0.5f && _lastStickX >= -0.5f) Latch(InputAction.MenuLeft);
            if (stick.X > 0.5f && _lastStickX <= 0.5f) Latch(InputAction.MenuRight);
            (_lastStickX, _lastStickY) = (stick.X, stick.Y);
            if (stick.LengthSquared() > 0.1f || RightStick().LengthSquared() > 0.1f) _device = Device.Pad;
        }

        bool first = true;
        for (int key = Raylib.GetKeyPressed(); key != 0; key = Raylib.GetKeyPressed())
            if (first) { (_capturedKey, _capturedKeyAt) = (key, now); first = false; } // first key this frame; the rest is dropped
    }

    private readonly HashSet<long> _landed = [];
    private double _tappedAt = double.NegativeInfinity;

    /// <summary>
    /// Passes on what the fingers have done. A finger that came and went between two pictures is lifted in the next one instead, so a quick tap is
    /// held for at least one, and is never missed.
    /// </summary>
    private void PollFingers(Action<InputAction> latch)
    {
        Touch.BeginFrame(Raylib.GetFrameTime());
        if (BrowserPage.WentAway) Touch.LiftAll(); // whatever was down when another app came up
        _landed.Clear();
        while (BrowserPage.Fingers.TryPeek(out var finger))
        {
            if (finger.Move == BrowserPage.FingerMove.Up && _landed.Contains(finger.Id)) break;
            BrowserPage.Fingers.Dequeue();
            _device = Device.Fingers;
            var at = UiCanvas.FromScreen(finger.At, Raylib.GetScreenWidth(), Raylib.GetScreenHeight());
            if (finger.Move == BrowserPage.FingerMove.Down) { Touch.Down(finger.Id, at); _landed.Add(finger.Id); }
            else if (finger.Move == BrowserPage.FingerMove.Move) Touch.Move(finger.Id, at);
            else Touch.Up(finger.Id);
        }
        while (Touch.TakePress(out var button))
            switch (button)
            {
                case TouchButton.Use: latch(InputAction.Interact); break;
                case TouchButton.Stop: latch(InputAction.Back); break;
                case TouchButton.Pause: latch(InputAction.Pause); break;
                case >= TouchButton.Part1: latch(InputAction.Part1 + (button - TouchButton.Part1)); break;
            }
        if (Touch.Tapped) latch(InputAction.Click);
        if (Touch.Tapped || Touch.Pointing) _tappedAt = Raylib.GetTime();
    }

    /// <summary>What a finger holds down, by the name of the key it stands in for.</summary>
    private bool FingerHolds(string bind) => bind switch
    {
        ControlBindings.Run => Touch.Running,
        ControlBindings.Drift => Touch.IsDown(TouchButton.Drift),
        ControlBindings.Throw => Touch.IsDown(TouchButton.Throw),
        _ => false,
    };

    public bool PointerHeld => UsingTouch ? Touch.Pointing : Raylib.IsMouseButtonDown(MouseButton.Left);

    /// <summary>The last tap stays put for as long as its click can still be read; after that a finger points at nothing.</summary>
    public Vector2 Pointer() =>
        !UsingTouch ? Raylib.GetMousePosition() * (BrowserPage.Phone ? BrowserPage.Screen.Point : 1) // a mouse with a tablet: the browser counts in points
        : Raylib.GetTime() - _tappedAt <= LatchSeconds ? UiCanvas.ToWindow(Touch.Pointer, Raylib.GetScreenWidth(), Raylib.GetScreenHeight())
        : new Vector2(-9999, -9999);

    public bool IsHeld(string binding) => Held(binding);

    public string LabelFor(string binding)
    {
        if (UsingTouch) return "";
        if (UsingGamepad) return InputNames.Button(_bindings.PadFor(binding));
        return InputNames.Key(Enumerable.Range(0, ControlBindings.KeySlots).Select(i => _bindings.KeyAt(binding, i)).FirstOrDefault(k => k != "") ?? "");
    }

    public bool TryCaptureMouse(out string button)
    {
        foreach (var b in new[] { MouseButton.Right, MouseButton.Middle, MouseButton.Side, MouseButton.Extra })
            if (Raylib.IsMouseButtonPressed(b)) { button = "Mouse" + b; return true; }
        button = "";
        return false;
    }

    private bool Held(string bind) => FingerHolds(bind) ||
        _keys[bind].Any(k => InputNames.KeyDown(k)) || _mouse[bind].Any(m => Raylib.IsMouseButtonDown(m)) || (_pad >= 0 && _buttons[bind] is { } b && Raylib.IsGamepadButtonDown(_pad, b));

    public Vector2 Move()
    {
        float x = 0, y = 0;
        bool Down(string bind) =>
            _keys[bind].Any(k => InputNames.KeyDown(k)) || _mouse[bind].Any(m => Raylib.IsMouseButtonDown(m)) ||
            (_pad >= 0 && _buttons[bind] is { } b && Raylib.IsGamepadButtonDown(_pad, b));
        if (Down(ControlBindings.MoveLeft)) x -= 1;
        if (Down(ControlBindings.MoveRight)) x += 1;
        if (Down(ControlBindings.MoveUp)) y -= 1;
        if (Down(ControlBindings.MoveDown)) y += 1;
        var v = new Vector2(x, y);
        if (v.LengthSquared() > 1) v = Vector2.Normalize(v);
        if (LeftStick() is var stick && stick.LengthSquared() > v.LengthSquared()) v = stick;
        return Touch.Stick.LengthSquared() > v.LengthSquared() ? Touch.Stick : v;
    }

    public bool ConsumePressed(InputAction action)
    {
        if (!_latched.Remove(action, out double at)) return false;
        return Raylib.GetTime() - at <= LatchSeconds;
    }

    public void Clear() => _latched.Clear();

    private bool _captured;
    private bool _skipNextDelta;
    private Settings? _settings;

    /// <summary>Gives look sensitivity from the player's settings (read live, so changes apply at once).</summary>
    public void UseSettings(Settings settings) => _settings = settings;

    /// <summary>A drag of one point turns the view like this many mouse pixels: a thumb's sweep across half a phone comes to about half a turn.</summary>
    private const float TouchLookPixelsPerPoint = 3.2f;

    /// <summary>
    /// Walking to one side on a phone brings the view round that way, about 45 degrees a second at most, so one thumb is enough to get about. It
    /// takes the place of the camera that swings in behind the elf by itself: that one turns the view after the thumb has gone, and then
    /// everything is the other way round for the next push.
    /// </summary>
    private const float TouchTurnPixelsPerSecond = 300f;

    public Vector2 Look()
    {
        if (UsingTouch)
        {
            var drag = Touch.Look * TouchLookPixelsPerPoint * (_settings?.TouchSensitivity ?? 1f);
            if (Touch.Plan.Scene == TouchScene.Walk && _settings is not { CameraFollow: CameraFollow.Off }) drag.X += Touch.Stick.X * TouchTurnPixelsPerSecond * Raylib.GetFrameTime();
            return drag;
        }
        if (!_looking) return Vector2.Zero;
        var look = Vector2.Zero;
        if (BrowserPage.MouseMoved != null) look = BrowserPage.MouseMoved() * (_settings?.MouseSensitivity ?? 1f);
        else if (_skipNextDelta) _skipNextDelta = false; // the cursor jump when locking is not a turn
        else look = Raylib.GetMouseDelta() * (_settings?.MouseSensitivity ?? 1f);
        float dt = Raylib.GetFrameTime();
        look += RightStick() * StickLookPixelsPerSecond * dt * (_settings?.StickSensitivity ?? 1f);
        // Turning the camera with keys or the triggers: for trackpads, or anyone who prefers it.
        float turn = (Held(ControlBindings.CameraRight) ? 1 : 0) - (Held(ControlBindings.CameraLeft) ? 1 : 0);
        look.X += turn * KeyLookPixelsPerSecond * dt * (_settings?.StickSensitivity ?? 1f);
        return look;
    }

    private bool _looking;

    public void SetMouseCaptured(bool captured)
    {
        _looking = captured;
        captured &= !UsingTouch && !(BrowserPage.Phone && UsingGamepad); // no pointer to hide
        if (captured == _captured) return;
        _captured = captured;
        if (captured) { Raylib.DisableCursor(); _skipNextDelta = true; }
        else Raylib.EnableCursor();
        BrowserPage.WantMouse?.Invoke(captured);
    }

    public string Label(InputAction action)
    {
        string? bind = BoundActions.FirstOrDefault(b => b.Actions.Contains(action)).Bind;
        if (action == InputAction.Confirm) bind = null; // menus show Enter / A
        if (UsingTouch) return action is >= InputAction.Part1 and <= InputAction.Part9 ? (action - InputAction.Part1 + 1).ToString() : "";
        if (UsingGamepad)
        {
            if (bind != null) return InputNames.Button(_bindings.PadFor(bind));
            return FixedButtons.TryGetValue(action, out var bs) ? InputNames.Button(bs[0].ToString()) : "";
        }
        if (bind != null)
        {
            string first = Enumerable.Range(0, ControlBindings.KeySlots).Select(i => _bindings.KeyAt(bind, i)).FirstOrDefault(k => k != "") ?? "";
            return InputNames.Key(first);
        }
        return FixedKeys.TryGetValue(action, out var ks) ? InputNames.Key(ks[0].ToString()) : "";
    }

    private static readonly HashSet<KeyboardKey> Reserved = [KeyboardKey.Escape, KeyboardKey.Enter, KeyboardKey.KpEnter];

    public bool TryCaptureKey(out string key)
    {
        key = "";
        if (_capturedKey == 0 || Raylib.GetTime() - _capturedKeyAt > LatchSeconds || Reserved.Contains((KeyboardKey)_capturedKey)) return false;
        key = ((KeyboardKey)_capturedKey).ToString();
        _capturedKey = 0;
        return true;
    }

    public bool TryCaptureButton(out string button)
    {
        button = "";
        if (_capturedButton == 0 || Raylib.GetTime() - _capturedButtonAt > LatchSeconds
            || (GamepadButton)_capturedButton == GamepadButton.MiddleRight) return false;
        button = ((GamepadButton)_capturedButton).ToString();
        _capturedButton = 0;
        return true;
    }

    private static unsafe string PadName(int pad)
    {
        sbyte* name = Raylib.GetGamepadName(pad);
        return name == null ? "" : new string(name);
    }

    /// <summary>Whether a pad has a button down or a stick well off centre this frame (the triggers' resting value differs between systems, so their buttons stand in).</summary>
    private static bool Touched(int pad)
    {
        for (var b = GamepadButton.LeftFaceUp; b <= GamepadButton.RightThumb; b++) if (Raylib.IsGamepadButtonDown(pad, b)) return true;
        for (var a = GamepadAxis.LeftX; a <= GamepadAxis.RightY; a++) if (MathF.Abs(Raylib.GetGamepadAxisMovement(pad, a)) > 0.5f) return true;
        return false;
    }

    private Vector2 LeftStick() => Stick(GamepadAxis.LeftX, GamepadAxis.LeftY);
    private Vector2 RightStick() => Stick(GamepadAxis.RightX, GamepadAxis.RightY);

    /// <summary>A stick with its dead zone removed and rescaled, so it starts from zero just outside it.</summary>
    private Vector2 Stick(GamepadAxis ax, GamepadAxis ay)
    {
        if (_pad < 0) return Vector2.Zero;
        var v = new Vector2(Raylib.GetGamepadAxisMovement(_pad, ax), Raylib.GetGamepadAxisMovement(_pad, ay));
        float len = v.Length();
        if (len < StickDeadZone) return Vector2.Zero;
        return v / len * Math.Min(1f, (len - StickDeadZone) / (1 - StickDeadZone));
    }
}

/// <summary>Readable names for Raylib keys and controller buttons (as printed on the pad in use), for prompts and the settings screen.</summary>
public static class InputNames
{
    /// <summary>The kind of controller in use, which names its buttons. Kept by <see cref="PlayerInputService"/>.</summary>
    public static ControllerLayout Layout = ControllerLayout.Xbox;

    /// <summary>The controller in use, or -1. Kept by <see cref="PlayerInputService"/>.</summary>
    public static int Pad = -1;

    /// <summary>Debug builds only (--keys W,D,LeftShift): keys to treat as held, to try combinations without a keyboard.</summary>
    public static KeyboardKey[] DebugKeys = [];

    public static bool KeyDown(KeyboardKey key) => Raylib.IsKeyDown(key) || (DebugKeys.Length > 0 && DebugKeys.Contains(key));

    /// <summary>Whether a key, mouse button or controller button is down this moment, by its name in the bindings (for the test on the Controls tab).</summary>
    public static bool IsDown(string name) =>
        name.StartsWith("Mouse") && Enum.TryParse<MouseButton>(name[5..], out var m) ? Raylib.IsMouseButtonDown(m)
        : Enum.TryParse<KeyboardKey>(name, out var k) && k != KeyboardKey.Null ? InputNames.KeyDown(k)
        : Enum.TryParse<GamepadButton>(name, out var b) && Pad >= 0 && Raylib.IsGamepadAvailable(Pad) && Raylib.IsGamepadButtonDown(Pad, b);

    public static string Key(string name) => name switch
    {
        "" => "-",
        "One" => "1", "Two" => "2", "Three" => "3", "Four" => "4", "Five" => "5",
        "Six" => "6", "Seven" => "7", "Eight" => "8", "Nine" => "9", "Zero" => "0",
        "LeftShift" => "L-Shift", "RightShift" => "R-Shift", "LeftControl" => "L-Ctrl", "RightControl" => "R-Ctrl",
        "LeftAlt" => "L-Alt", "RightAlt" => "R-Alt", "Escape" => "Esc", "Enter" => "Enter", "Backspace" => "Bksp",
        "MouseLeft" => "Left click", "MouseRight" => "Right click", "MouseMiddle" => "Mid click", "MouseSide" => "Mouse 4", "MouseExtra" => "Mouse 5",
        "PageUp" => "PgUp", "PageDown" => "PgDn", "CapsLock" => "Caps",
        _ when name.StartsWith("Kp") => "Num " + name[2..],
        _ => name,
    };

    public static string Button(string name) => GamepadInfo.ButtonName(name, Layout);
}
