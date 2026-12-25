using System.Numerics;
using Raylib_cs;
using SantaShift.Core.Models;
using SantaShift.Game.App;
using SantaShift.Game.Services;
using SantaShift.Game.Views;
using SantaShift.Game.Views.UI;
using SantaShift.Game.Views.World;

namespace SantaShift.Game.Controllers;

/// <summary>
/// Title screen: a short menu (start, mode, settings, quit) over the village, where life goes on: the camera drifts from one view to the
/// next. Driven by keyboard, controller or mouse (hover to choose, click to select).
/// </summary>
public sealed class TitleController(GameServices s) : IScreen
{
    public enum Item { Start, Mode, Village, Unlocks, Settings, Quit }
    private static readonly int ItemCount = Enum.GetValues<Item>().Length - (OperatingSystem.IsBrowser() ? 1 : 0); // a web page can't close itself: no Quit

    private readonly WorldView _world = new(s.Content, s.Assets, s.World);
    private YardView? _yard;
    private readonly BreakElf _nobody = new() { At = new Vector3(-400, 0, 0) };
    private readonly YardView.SnowWork _noSnow = new(new Core.Rules.SnowmanBuilder(), null, Vector3.Zero);
    private double _time = DebugTime;

    /// <summary>Debug builds only (--title-at seconds): begin further along, for screenshots.</summary>
    public static double DebugTime;
    private int _doorsReady;

    /// <summary>The views: where the camera starts and ends, and what it looks at (metres). Each keeps its subject to the right of the menu.</summary>
    private static readonly (Vector3 From, Vector3 To, Vector3 Look)[] Views =
    [
        (new(86.4f, 2.1f, 4.4f), new(88.2f, 2.5f, 5.6f), new(104, 4.6f, -10.5f)),   // Santa's house
        (new(23.6f, 1.9f, 7.2f), new(24.8f, 2.4f, 6.2f), new(26.6f, 4.0f, -3.6f)),   // the big tree
        (new(66.8f, 3.4f, 2.0f), new(69.4f, 3.0f, 1.6f), new(84, 2.6f, -7.5f)),     // Elf Row
        (new(67.0f, 1.6f, 2.2f), new(66.7f, 1.8f, 2.7f), new(65.2f, 0.95f, 6.5f)),  // the campfire
    ];
    private const float ViewSeconds = 16, FadeSeconds = 0.9f;
    private readonly MenuView _menu = new();
    private readonly SettingsMenu _settings = new(s);
    private readonly UnlocksMenu _unlocks = new(s);
    private Item _selected = Item.Start;
    private Vector2? _lastPointer; // hovering only changes the choice when the mouse moves, so it never fights the keys

    /// <summary>Debug builds only (--settings N): open the settings on tab N, for screenshots.</summary>
    public static int? DebugSettingsTab;

    /// <summary>Debug builds only (--unlocks): open the unlocks list, for screenshots.</summary>
    public static bool DebugUnlocks;

    public void Enter()
    {
        if (s.Content.Winter.HasYard)
        {
            _yard = new YardView(s.Content, s.Assets, s.World, _world);
            _world.Outdoors.Has = s.Progress.Owns;
            int seat = 0;
            foreach (var elf in _yard.Crew.Rounds.All.Take(3)) _yard.Crew.Rounds.Send(elf, $"campfire {++seat}"); // company for the campfire view
            WorldView.Weather.Follow(0.85f, 0.10f, 100); // night, with a little snow
        }
        _doorsReady = s.Content.Winter.Advent.Count(s.Progress.AdventReady);
        if (DebugSettingsTab is { } tab) _settings.Open((SettingsTab)tab);
        if (DebugUnlocks) _unlocks.Open();
    }

    public void FixedUpdate()
    {
        _time += 1.0 / 60;
        _yard?.Crew.Rounds.Update(1.0 / 60);
        if (_settings.IsOpen) { _settings.Update(); return; }
        if (_unlocks.IsOpen) { _unlocks.Update(); return; }
        var input = s.Input;

        var pointer = UiCanvas.FromScreen(input.Pointer(), Raylib.GetScreenWidth(), Raylib.GetScreenHeight());
        bool moved = _lastPointer is { } last && Vector2.DistanceSquared(pointer, last) > 0.25f;
        _lastPointer = pointer;
        int hovered = MenuView.TitleItemAt(pointer) is var over && over < ItemCount ? over : -1;
        if (moved && hovered >= 0 && hovered != (int)_selected) Select(hovered);
        if (input.ConsumePressed(InputAction.Click) && hovered >= 0)
        {
            _selected = (Item)hovered;
            Activate();
            return;
        }

        if (input.ConsumePressed(InputAction.MenuUp)) Select((int)_selected - 1);
        if (input.ConsumePressed(InputAction.MenuDown)) Select((int)_selected + 1);
        bool sideways = input.ConsumePressed(InputAction.MenuLeft) | input.ConsumePressed(InputAction.MenuRight);

        if (input.ConsumePressed(InputAction.ToggleMode) || (sideways && _selected == Item.Mode)) ToggleMode();
        else if (input.ConsumePressed(InputAction.Confirm)) Activate();
        else if (input.ConsumePressed(InputAction.Back) && !OperatingSystem.IsBrowser()) s.Scenes.RequestQuit();
    }

    private void Select(int index)
    {
        _selected = (Item)((index + ItemCount) % ItemCount);
        s.Audio.Play(SoundIds.UiMove);
    }

    private void Activate()
    {
        s.Audio.Play(SoundIds.UiConfirm);
        switch (_selected)
        {
            case Item.Start: s.Scenes.Switch(WorkshopController.NewRun(s, s.Settings.PreferredMode)); break;
            case Item.Mode: ToggleMode(); break;
            case Item.Village: if (s.Content.Winter.HasYard) s.Scenes.Switch(new YardController(s, null)); break;
            case Item.Unlocks: _unlocks.Open(); break;
            case Item.Settings: _settings.Open(); break;
            case Item.Quit: s.Scenes.RequestQuit(); break;
        }
    }

    private void ToggleMode()
    {
        s.Settings.PreferredMode = s.Settings.PreferredMode == GameMode.Standard ? GameMode.Relaxed : GameMode.Standard;
        s.SaveSettings();
        s.Audio.Play(SoundIds.UiConfirm);
    }

    /// <summary>How dark the cut from one view to the next is now (0..1).</summary>
    private float _cut;

    public void FrameUpdate()
    {
        if (_yard == null) return;
        // One view after another, each a slow push; standing still on Santa's house with Reduced Motion.
        bool still = s.Settings.ReducedMotion;
        double t = still ? 0 : _time;
        int view = (int)(t / ViewSeconds) % Views.Length;
        float along = (float)(t % ViewSeconds);
        var (from, to, look) = Views[view];
        s.World.Camera = new Camera3D { Position = Vector3.Lerp(from, to, along / ViewSeconds), Target = look, Up = Vector3.UnitY, FovY = 62, Projection = CameraProjection.Perspective };
        _cut = still ? 0 : Math.Max(t < ViewSeconds ? 0 : 1 - along / FadeSeconds, 1 - (ViewSeconds - along) / FadeSeconds);
    }

    public void DrawWorld()
    {
        if (_yard == null) _world.DrawRoom();
        else _yard.Draw(_nobody, s.Progress, _noSnow, null, 0, 0, false, Raylib.GetTime(), hidePlayer: true);
    }

    public void DrawUi(UiCanvas ui)
    {
        var mode = s.Settings.PreferredMode;
        if (_cut > 0) ui.Fill(ui.Left - 200, 0, ui.Right - ui.Left + 400, UiCanvas.Height, Palette.WithAlpha(Palette.Ink, (byte)(255 * Math.Clamp(_cut, 0, 1))));
        _menu.DrawTitle(ui, mode, new MenuView.TitleFacts(s.Best.For(mode), s.Best.RoundFor(mode), s.Progress.Tokens, _doorsReady), Raylib.GetTime(), s.Settings.ReducedMotion, (int)_selected, s.Input);
        _settings.Draw(ui);
        _unlocks.Draw(ui);
    }
}
