#if DEBUG || TOOLS
using System.Numerics;
using SantaShift.Core.Models;

namespace SantaShift.Game.Services;

/// <summary>
/// Debug builds only (--bot seed): presses things at random, for soak tests. It wanders about, uses whatever is in reach, answers
/// menus and never quits from the title.
/// </summary>
public sealed class BotInputService(int seed) : IInputService
{
    private readonly Random _random = new(seed);
    private Vector2 _move, _look;
    private int _frames, _turnAt;
    private readonly HashSet<string> _held = [];

    public void Poll()
    {
        if (_frames++ < _turnAt) return;
        _turnAt = _frames + _random.Next(8, 90);
        float a = (float)_random.NextDouble() * MathF.Tau;
        _move = _random.Next(5) == 0 ? Vector2.Zero : new Vector2(MathF.Cos(a), MathF.Sin(a));
        _look = new Vector2((float)_random.NextDouble() * 16 - 8, (float)_random.NextDouble() * 4 - 2);
        _held.Clear();
        foreach (var b in new[] { ControlBindings.Drift, ControlBindings.Throw, ControlBindings.Run }) if (_random.Next(2) == 0) _held.Add(b);
    }

    public Vector2 Move() => _move;
    public Vector2 Look() => _look;

    public bool ConsumePressed(InputAction action) => action switch
    {
        InputAction.Interact => _random.Next(25) == 0,
        InputAction.Confirm => _random.Next(45) == 0,
        InputAction.Back or InputAction.Pause => _random.Next(seed >= 1000 ? 20000 : 500) == 0, // from seed 1000: a patient bot
        InputAction.Restart or InputAction.Quit or InputAction.ToggleMode => false,
        InputAction.Click => _random.Next(400) == 0,
        >= InputAction.Part1 and <= InputAction.Part4 => _random.Next(40) == 0,
        _ => _random.Next(60) == 0,
    };

    public bool IsHeld(string binding) => _held.Contains(binding);
    public Vector2 Pointer() => new(_random.Next(1280), _random.Next(720));
    public void Clear() { }
    public void SetMouseCaptured(bool captured) { }
    public bool UsingGamepad => _frames / 600 % 2 == 1;
    public string Label(InputAction action) => "E";
    public string LabelFor(string binding) => "F";
    public void Apply(ControlBindings bindings) { }
    public bool TryCaptureKey(out string key) { key = ""; return false; }
    public bool TryCaptureButton(out string button) { button = ""; return false; }
    public bool TryCaptureMouse(out string button) { button = ""; return false; }
}
#endif
