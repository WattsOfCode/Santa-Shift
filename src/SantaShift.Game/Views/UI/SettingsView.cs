using SantaShift.Core.Models;
using SantaShift.Game.App;
using SantaShift.Game.Controllers;
using SantaShift.Game.Services;

namespace SantaShift.Game.Views.UI;

/// <summary>Draws the settings screen (see <see cref="SettingsMenu"/>): a panel with a tab for each kind.</summary>
public sealed class SettingsView
{
    private const float X = 150, Y = 46, W = 660, H = 448;
    private const float RowsTop = Y + 112;

    /// <summary>The rows are further apart when they are tapped with a finger.</summary>
    private static float RowH => UiHits.Fingers ? 39 : 28;
    private static float Extra => (RowH - 28) / 2;
    private static float RowTop(int row) => RowsTop + (row - 1) * RowH + Extra;

    // Ids of the clickable areas (see Hits).
    public const int CloseId = 1;
    public static int TabId(int tab) => 10 + tab;
    public static int RowId(int row) => 100 + row;
    public static int SliderId(int row) => 300 + row;
    public static int CellId(int row, int column) => 1000 + row * 10 + column;

    /// <summary>The buttons, rows, sliders and key cells drawn last, for the mouse.</summary>
    public UiHits Hits { get; } = new();

    private static readonly Dictionary<string, string> ActionNames = new()
    {
        [ControlBindings.MoveUp] = "Move up", [ControlBindings.MoveDown] = "Move down",
        [ControlBindings.MoveLeft] = "Move left", [ControlBindings.MoveRight] = "Move right",
        [ControlBindings.Interact] = "Use / pick up", [ControlBindings.Part1] = "Part 1",
        [ControlBindings.Part2] = "Part 2", [ControlBindings.Part3] = "Part 3", [ControlBindings.Part4] = "Part 4",
        [ControlBindings.CameraLeft] = "Turn camera left", [ControlBindings.CameraRight] = "Turn camera right",
        [ControlBindings.Run] = "Run (on breaks)", [ControlBindings.Drift] = "Sled: drift / brake", [ControlBindings.Throw] = "Throw snowball",
    };

    public void Draw(UiCanvas ui, SettingsMenu m)
    {
        Hits.Clear();
        ui.Cover(Palette.WithAlpha(Palette.Ink, 210));
        ui.FillRounded(X, Y, W, H, Palette.Hex("#1B232D"), 0.05f);
        ui.OutlineRounded(X, Y, W, H, Palette.WithAlpha(Palette.Gold, 160), 2, 0.05f);
        Festive.HollySprig(ui, X + 26, Y + 24, 1f, 1f, 0.7f);
        CloseButton(ui, Hits, X + W - 46, Y + 14, m.CloseHovered);
        ui.Text("SETTINGS", X + W / 2, Y + 14, 30, Palette.Gold, Align.Center);

        // Tabs
        string[] tabs = ["Sound", "Display", "Controls", "Game", "Credits"];
        const float tw = 114, tgap = 8;
        float tx = X + W / 2 - (tabs.Length * tw + (tabs.Length - 1) * tgap) / 2;
        for (int i = 0; i < tabs.Length; i++)
        {
            bool current = (int)m.Tab == i, focused = current && m.Row == 0;
            float x = tx + i * (tw + tgap);
            if (UiHits.Fingers) // taller, so it can be hit
            {
                ui.FillRounded(x, Y + 54, tw, 41, current ? Palette.Berry : Palette.WithAlpha(Palette.Snow, 30), 0.35f);
                ui.Text(tabs[i], x + tw / 2, Y + 64, 21, current ? Palette.Snow : Palette.Shade(Palette.Snow, 0.75f), Align.Center);
                Hits.Add(TabId(i), x, Y + 54, tw, 41);
                continue;
            }
            ui.FillRounded(x, Y + 58, tw, 32, current ? Palette.Berry : Palette.WithAlpha(Palette.Snow, 30), 0.4f);
            if (focused) ui.OutlineRounded(x - 3, Y + 55, tw + 6, 38, Palette.Gold, 2, 0.4f);
            ui.Text(tabs[i], x + tw / 2, Y + 64, 20, current ? Palette.Snow : Palette.Shade(Palette.Snow, 0.75f), Align.Center);
            Hits.Add(TabId(i), x, Y + 58, tw, 32);
        }

        switch (m.Tab)
        {
            case SettingsTab.Sound: DrawSound(ui, m); break;
            case SettingsTab.Display: DrawDisplay(ui, m); break;
            case SettingsTab.Controls when m.Fingers: DrawThumbs(ui, m); break;
            case SettingsTab.Controls: DrawControls(ui, m); break;
            case SettingsTab.Game: DrawGame(ui, m); break;
            case SettingsTab.Credits: DrawCredits(ui, m); break;
        }

        var input = m.Input;
        string hint = m.Fingers ? "The X keeps your changes and closes this" : m.Capturing
            ? (m.Column < ControlBindings.KeySlots ? "Press the new key      Esc  Cancel" : "Press the new button      Start  Cancel")
            : $"{Arrows(input)}  Choose      {input.Label(InputAction.Confirm)}  Select      " +
              $"{input.Label(InputAction.TabNext)}  Next tab      {input.Label(InputAction.Back)}  Save and close";
        ui.Text(hint, X + W / 2, Y + H - 30, 15, Palette.Ice, Align.Center);
    }

    private static string Arrows(IInputService input) => input.UsingGamepad ? "D-pad" : "Arrows or mouse";

    /// <summary>A small X button that closes a panel (Settings, Unlocks), gold while the mouse is on it.</summary>
    public static void CloseButton(UiCanvas ui, UiHits hits, float x, float y, bool hovered, int id = CloseId)
    {
        float size = UiHits.Fingers ? 42 : 30;
        (x, y) = (x + 30 - size, y - (size - 30) / 3); // grows inwards from its corner
        ui.FillRounded(x, y, size, size, hovered ? Palette.Gold : Palette.WithAlpha(Palette.Snow, UiHits.Fingers ? (byte)50 : (byte)30), 0.4f);
        ui.Text("X", x + size / 2, y + size / 2 - 10, 20, hovered ? Palette.Ink : Palette.Snow, Align.Center);
        hits.Add(id, x, y, size, size);
    }

    private void Row(UiCanvas ui, SettingsMenu m, int row, string label)
    {
        float y = RowTop(row);
        Hits.Add(RowId(row), X + 20, y - 4 - Extra, W - 40, RowH - 2);
        bool selected = m.Row == row;
        if (selected) ui.FillRounded(X + 20, y - 4 - Extra, W - 40, RowH - 2, Palette.WithAlpha(Palette.Gold, 45), 0.3f);
        ui.Text(label, X + 40, y, 18, selected ? Palette.Gold : Palette.Snow);
    }

    /// <summary>Where a slider's bar is drawn, so a click or drag on it can be turned into a value (0..1 along it).</summary>
    public const float SliderX = X + 290, SliderWidth = 250;

    private void Slider(UiCanvas ui, SettingsMenu m, int row, string label, float value, float min, float max, string text)
    {
        Row(ui, m, row, label);
        float y = RowTop(row), bx = SliderX, bw = SliderWidth;
        Hits.Add(SliderId(row), bx - 12, y - 4 - Extra, bw + 24, RowH - 2);
        float t = (value - min) / (max - min);
        ui.FillRounded(bx, y + 5, bw, 10, Palette.WithAlpha(Palette.Snow, 40), 0.5f);
        ui.FillRounded(bx, y + 5, bw * t, 10, m.Row == row ? Palette.Gold : Palette.Ice, 0.5f);
        ui.Circle(bx + bw * t, y + 10, UiHits.Fingers ? 12 : 8, m.Row == row ? Palette.Gold : Palette.Snow);
        ui.Text(text, X + W - 40, y, 18, Palette.Snow, Align.Right);
    }

    private void Toggle(UiCanvas ui, SettingsMenu m, int row, string label, bool on)
    {
        Row(ui, m, row, label);
        float y = RowTop(row);
        ui.FillRounded(X + W - 110, y - 1, 70, 22, on ? Palette.Pine : Palette.WithAlpha(Palette.Snow, 40), 0.5f);
        ui.Text(on ? "On" : "Off", X + W - 75, y + 1, 18, Palette.Snow, Align.Center);
    }

    private void Choice(UiCanvas ui, SettingsMenu m, int row, string label, string value)
    {
        Row(ui, m, row, label);
        float y = RowTop(row);
        bool on = m.Row == row;
        ui.Text(on ? $"<  {value}  >" : value, X + W - 40, y, 18, on ? Palette.Gold : Palette.Snow, Align.Right);
    }

    private void DrawSound(UiCanvas ui, SettingsMenu m)
    {
        var st = m.Settings;
        Slider(ui, m, 1, "Master volume", st.MasterVolume, 0, 1, $"{st.MasterVolume * 100:0}%");
        Slider(ui, m, 2, "Music", st.MusicVolume, 0, 1, $"{st.MusicVolume * 100:0}%");
        Slider(ui, m, 3, "Sound effects", st.EffectsVolume, 0, 1, $"{st.EffectsVolume * 100:0}%");
        Toggle(ui, m, 4, "Mute everything", st.Muted);
        ui.Text("Music: \"Toy Factory Jingle\" and \"Cozy Christmas Game Ambience\" by blueeyedmonkey",
            X + W / 2, RowsTop + 5 * RowH, 13, Palette.Shade(Palette.Snow, 0.6f), Align.Center);
    }

    /// <summary>A click left of this on a Display choice steps it back; right of it, on.</summary>
    public const float ChoiceMiddle = X + W - 150;

    private void DrawDisplay(UiCanvas ui, SettingsMenu m)
    {
        var st = m.Settings;
        int hz = Raylib_cs.Raylib.GetMonitorRefreshRate(Raylib_cs.Raylib.GetCurrentMonitor());
        Choice(ui, m, 1, "Frame rate", OperatingSystem.IsBrowser() ? "Set by your browser" : st.FrameRate switch
        {
            Settings.MatchDisplay => hz > 0 ? $"Match my monitor ({hz})" : "Match my monitor",
            Settings.Unlimited => "Unlimited",
            var fps => $"{fps} fps",
        });
        Toggle(ui, m, 2, !BrowserPage.CanFillScreen ? "Fullscreen (this browser can't)" : m.Fingers ? "Fullscreen" : "Fullscreen (F11)", st.Fullscreen);
        Choice(ui, m, 3, "Graphics quality", st.Graphics.ToString());
        Slider(ui, m, 4, "3D resolution", st.RenderScale, 0.5f, 1.5f, $"{st.RenderScale * 100:0}%");
        Toggle(ui, m, 5, "Smooth jagged edges", st.SmoothEdges);
        Toggle(ui, m, 6, "Show the frame rate", st.ShowFrameRate);

        // What the selected choice means for this screen.
        string tip = m.Row switch
        {
            3 => st.Graphics switch
            {
                GraphicsQuality.Low => $"Low: the fewest lights and no haze. {(BrowserPage.Phone ? "Easiest on the battery." : "For laptops without a graphics card.")}",
                GraphicsQuality.Medium => $"Medium: half the lights. A good match for most {(BrowserPage.Phone ? "phones" : "laptops")}.",
                _ => "High: every lamp, candle and window lights the room.",
            },
            4 => "How sharp the 3D picture is. Turn this down first if the game runs slowly.",
            _ when BrowserPage.Phone => "The browser draws the game as fast as your screen shows it, if the phone keeps up.",
            _ when OperatingSystem.IsBrowser() => "The browser draws the game as fast as your monitor shows it, if the computer keeps up.",
            _ => st.FrameRate switch
            {
                Settings.MatchDisplay => "The smoothest choice: one new picture each time your monitor shows one.",
                Settings.Unlimited => "As fast as this computer can go. It runs hotter, and the picture may tear.",
                var fps when hz > 0 && fps > hz => $"Your monitor shows {hz} pictures a second, so more than that can't be seen.",
                30 => "Easiest on batteries and older laptops.",
                _ => hz > 0 ? $"Your monitor runs at {hz}." : "Lower is easier on batteries and older laptops.",
            },
        };
        float y = RowsTop + SettingsMenu.DisplayRows * RowH + 22;
        ui.FillRounded(X + 40, y, W - 80, 40, Palette.WithAlpha(Palette.Snow, 18), 0.3f);
        ui.Text(ui.Fit(tip, 16, W - 110), X + W / 2, y + 12, 16, Palette.Ice, Align.Center);
    }

    private void DrawGame(UiCanvas ui, SettingsMenu m)
    {
        var st = m.Settings;
        Toggle(ui, m, 1, "Reduced motion (no sway, flicker or falling snow)", st.ReducedMotion);
        Slider(ui, m, 2, "Mouse look speed", st.MouseSensitivity, 0.25f, 3, $"x{st.MouseSensitivity:0.00}");
        Slider(ui, m, 3, "Controller look speed", st.StickSensitivity, 0.25f, 3, $"x{st.StickSensitivity:0.00}");
        if (m.Fingers) Toggle(ui, m, 4, "The view turns as you walk to one side", st.CameraFollow != CameraFollow.Off);
        else Choice(ui, m, 4, "Camera follows the elf", st.CameraFollow switch
        {
            CameraFollow.Always => "Always (good on a trackpad)",
            CameraFollow.Off => "Off",
            _ => "After a moment",
        });
        Toggle(ui, m, 5, "Tutorial helpers in round 1 (arrows, hints, controls card)", st.TutorialHelpers);
        Toggle(ui, m, SettingsMenu.WinterBreaksRow, "Winter breaks between rounds (off: straight to work)", st.WinterBreaks);
        DrawStartOver(ui, m);
        if (m.Fingers) return;
        // The commonest question on a laptop.
        var c = st.Controls;
        string left = InputNames.Key(c.KeyAt(ControlBindings.CameraLeft, 0)), right = InputNames.Key(c.KeyAt(ControlBindings.CameraRight, 0));
        float y = RowsTop + SettingsMenu.ResetProgressRow * RowH + 24;
        ui.FillRounded(X + 40, y, W - 80, 62, Palette.WithAlpha(Palette.Snow, 18), 0.2f);
        ui.Text("Touchpad not turning the view while you walk?", X + W / 2, y + 7, 15, Palette.Gold, Align.Center);
        ui.Text($"Windows ignores it while keys are held. Turn with {left} and {right}, set the camera to Always, or in Windows:", X + W / 2, y + 25, 13, Palette.Ice, Align.Center);
        ui.Text("Settings > Bluetooth & devices > Touchpad > Taps > Touchpad sensitivity > Most sensitive.", X + W / 2, y + 41, 13, Palette.Ice, Align.Center);
    }

    /// <summary>
    /// Settings > Game > Start over: a red button that erases unlocks, best scores and totals after a second press.
    /// </summary>
    private void DrawStartOver(UiCanvas ui, SettingsMenu m)
    {
        int row = SettingsMenu.ResetProgressRow;
        float y = RowTop(row) + (UiHits.Fingers ? 0 : 6);
        bool selected = m.Row == row;
        string text = m.ResetDone ? "Progress erased. Your next run starts fresh!"
            : !m.CanResetProgress ? "Start over (only from the title screen)"
            : m.ResetArmed ? "Are you sure? Press again to erase all progress"
            : "Start over: erase unlocks, best scores and totals";
        float w = ui.MeasureText(text, 16) + 40, x = X + W / 2 - w / 2;
        var fill = m.ResetDone ? Palette.Pine
            : !m.CanResetProgress ? Palette.WithAlpha(Palette.Snow, 20)
            : m.ResetArmed ? Palette.Berry
            : selected ? Palette.Shade(Palette.Berry, 0.8f) : Palette.WithAlpha(Palette.Berry, 90);
        ui.FillRounded(x, y - 2, w, 24, fill, 0.4f);
        if (selected) ui.OutlineRounded(x - 2, y - 4, w + 4, 28, Palette.Gold, 2, 0.4f);
        ui.Text(text, X + W / 2, y + 1, 16, m.CanResetProgress || m.ResetDone ? Palette.Snow : Palette.Shade(Palette.Snow, 0.6f), Align.Center);
        Hits.Add(RowId(row), x, y - 2, w, 24);
    }

    /// <summary>Settings > Controls on a phone: what each thumb does, and the two things to change about it.</summary>
    private void DrawThumbs(UiCanvas ui, SettingsMenu m)
    {
        var st = m.Settings;
        Slider(ui, m, 1, "Look speed", st.TouchSensitivity, 0.25f, 3, $"x{st.TouchSensitivity:0.00}");
        Toggle(ui, m, 2, "Left-handed (the stick on the right)", st.LeftHanded);
        string stick = st.LeftHanded ? "Right thumb" : "Left thumb", other = st.LeftHanded ? "Left thumb" : "Right thumb";
        (string Who, string What)[] rows =
        [
            (stick, "the stick: walk, or steer the sled and the sleigh"),
            ("", "on a break, push it past its ring to run"),
            (other, "drag to look round or aim, and the USE button"),
            ("Either", "tap menus, toy parts, ribbons, or the prompt at the bottom"),
            ("Pause", "tap the clock in the top left corner"),
        ];
        float y = RowTop(3) + 14;
        ui.FillRounded(X + 40, y - 10, W - 80, rows.Length * 30 + 16, Palette.WithAlpha(Palette.Snow, 18), 0.12f);
        foreach (var (who, what) in rows)
        {
            ui.Text(who, X + 62, y, 17, Palette.Gold);
            ui.Text(what, X + 170, y, 17, Palette.Snow);
            y += 30;
        }
        ui.Text("A controller works too: press any of its buttons.", X + W / 2, y + 18, 15, Palette.Ice, Align.Center);
    }

    /// <summary>Settings > Credits: credits.json in two columns, with the copyright footer across the bottom.</summary>
    private static void DrawCredits(UiCanvas ui, SettingsMenu m)
    {
        var credits = m.Content.Credits;
        if (credits.IsEmpty)
        {
            ui.Text("credits.json is missing.", X + W / 2, RowsTop + 40, 18, Palette.Snow, Align.Center);
            return;
        }
        float colW = (W - 100) / 2;
        Column(credits.Left, X + 40);
        Column(credits.Right, X + 60 + colW);

        float fy = Y + H - 82;
        ui.Fill(X + 40, fy - 8, W - 80, 1, Palette.WithAlpha(Palette.Gold, 90));
        foreach (var line in credits.Footer)
        {
            ui.Text(ui.Fit(line, 13, W - 60), X + W / 2, fy, 13, Palette.Shade(Palette.Snow, 0.75f), Align.Center);
            fy += 17;
        }

        void Column(List<Core.Models.CreditSection> sections, float x)
        {
            float y = RowsTop - 8;
            foreach (var section in sections)
            {
                ui.Text(section.Heading, x, y, 15, Palette.Gold);
                y += 20;
                foreach (var line in section.Lines)
                {
                    ui.Text(ui.Fit(line, 15, colW), x, y, 15, Palette.Snow);
                    y += 18;
                }
                y += 8;
            }
        }
    }

    private void DrawControls(UiCanvas ui, SettingsMenu m)
    {
        var c = m.Settings.Controls;
        float[] colX = [X + 300, X + 420, X + 540];
        const float cellW = 108;
        string[] heads = ["Key", "Key 2", "Controller"];
        for (int i = 0; i < 3; i++) ui.Text(heads[i], colX[i] + cellW / 2, RowsTop - 22, 13, Palette.Ice, Align.Center);
        // A keyboard that can't manage three keys at once shows itself here: only what reaches the game lights up.
        ui.Text("Test: what you hold lights up green", X + 40, RowsTop - 22, 13, Palette.Ice);

        var actions = ControlBindings.Actions;
        const float rowH = 18;
        for (int r = 0; r < actions.Length; r++)
        {
            int row = r + 1;
            float y = RowsTop + r * rowH;
            bool selected = m.Row == row;
            Hits.Add(RowId(row), X + 20, y - 3, W - 40, rowH - 2);
            if (selected) ui.FillRounded(X + 20, y - 3, W - 40, rowH - 2, Palette.WithAlpha(Palette.Gold, 35), 0.3f);
            ui.Text(ActionNames[actions[r]], X + 40, y - 1, 15, selected ? Palette.Gold : Palette.Snow);
            for (int col = 0; col < 3; col++)
            {
                bool cell = selected && m.Column == col;
                string text = cell && m.Capturing ? "Press..."
                    : col < ControlBindings.KeySlots ? InputNames.Key(c.KeyAt(actions[r], col)) : InputNames.Button(c.PadFor(actions[r]));
                bool down = !m.Capturing && InputNames.IsDown(col < ControlBindings.KeySlots ? c.KeyAt(actions[r], col) : c.PadFor(actions[r]));
                ui.FillRounded(colX[col], y - 2, cellW, rowH - 4, down ? Festive.HollyLight : cell ? (m.Capturing ? Palette.Berry : Palette.Gold) : Palette.WithAlpha(Palette.Snow, 28), 0.35f);
                ui.Text(ui.Fit(text, 14, cellW - 8), colX[col] + cellW / 2, y - 1, 14, cell && !m.Capturing && !down ? Palette.Ink : Palette.Snow, Align.Center);
                Hits.Add(CellId(row, col), colX[col], y - 2, cellW, rowH - 4);
            }
        }

        int reset = actions.Length + 1;
        float ry = RowsTop + actions.Length * rowH + 4;
        bool onReset = m.Row == reset;
        ui.FillRounded(X + W / 2 - 100, ry - 2, 200, 24, onReset ? Palette.Gold : Palette.WithAlpha(Palette.Snow, 30), 0.4f);
        Hits.Add(RowId(reset), X + W / 2 - 100, ry - 2, 200, 24);
        ui.Text("Reset to defaults", X + W / 2, ry + 1, 16, onReset ? Palette.Ink : Palette.Snow, Align.Center);

        var input = m.Input;
        ui.Text($"Click a slot, then press the new key.    {input.Label(InputAction.ClearBinding)} clears a slot.    Esc / Start always pause.",
            X + W / 2, ry + 28, 13, Palette.Shade(Palette.Snow, 0.65f), Align.Center);
    }
}
