using System.Numerics;
using Raylib_cs;
using SantaShift.Core.Rules;

namespace SantaShift.Game.Views.UI;

/// <summary>
/// The stick and the buttons on a phone's screen, see-through so the game shows behind them. Where they are and what they do is up to
/// <see cref="TouchPad"/>; the buttons for parts and icing are drawn by the panels they belong to, which know what each one is.
/// </summary>
public static class TouchView
{
    public static void Draw(UiCanvas ui, TouchPad pad)
    {
        if (TouchLayout.HasStick(pad.Plan.Scene)) DrawStick(ui, pad);
        foreach (var spot in pad.Spots)
        {
            if (!spot.Shown || spot.Button >= TouchButton.Part1) continue;
            bool main = spot.Button is TouchButton.Use or TouchButton.Throw, lit = main && pad.Plan.Lit;
            string word = spot.Button switch { TouchButton.Drift => "DRIFT", TouchButton.Stop => "STOP", _ => pad.Plan.Word };
            var fill = lit ? Palette.WithAlpha(Palette.Gold, 235) : spot.Button == TouchButton.Stop ? Palette.WithAlpha(Palette.Berry, 215) : Palette.WithAlpha(Palette.Ink, 150);
            Disc(ui, spot, fill, lit ? Palette.WithAlpha(Palette.Snow, 220) : Palette.WithAlpha(Palette.Snow, 120), pad.IsDown(spot.Button));
            float size = Fitted(ui, word, main ? 24 : 18, spot.R * 1.5f);
            ui.Text(word, spot.X, spot.Y - size * 0.52f, size, lit ? Palette.Ink : Palette.WithAlpha(Palette.Snow, main ? (byte)190 : (byte)230), Align.Center);
        }
    }

    private static void DrawStick(UiCanvas ui, TouchPad pad)
    {
        var (ring, knob, held) = pad.StickAt;
        float r = TouchLayout.StickRadius(pad.Glass);
        bool running = pad.Plan.Runs && pad.Running;
        ui.Circle(ring.X, ring.Y, r, Palette.WithAlpha(Palette.Ink, held ? (byte)95 : (byte)65));
        ui.Ring(ring.X, ring.Y, r, running ? 5 : 3, running ? Palette.WithAlpha(Palette.Gold, 235) : Palette.WithAlpha(Palette.Snow, held ? (byte)170 : (byte)95));
        ui.Circle(knob.X, knob.Y, r * 0.42f, Palette.WithAlpha(Palette.Snow, held ? (byte)215 : (byte)110));
    }

    /// <summary>A round button: pressed, it shrinks a little under the finger.</summary>
    public static void Disc(UiCanvas ui, TouchSpot spot, Color fill, Color edge, bool pressed)
    {
        float r = pressed ? spot.R * 0.93f : spot.R;
        ui.Circle(spot.X, spot.Y, r, fill);
        ui.Ring(spot.X, spot.Y, r, 2.5f, edge);
    }

    /// <summary>A part's button: its number over its name, so it can be found by either.</summary>
    public static void PartButton(UiCanvas ui, TouchSpot spot, string number, string name, Color fill, Color ink, Color edge, bool pressed)
    {
        Disc(ui, spot, fill, edge, pressed);
        ui.Text(number, spot.X, spot.Y - spot.R * 0.72f, spot.R * 0.72f, ink, Align.Center);
        float size = Fitted(ui, name, spot.R * 0.36f, spot.R * 1.8f);
        ui.Text(name, spot.X, spot.Y + spot.R * 0.08f, size, ink, Align.Center);
    }

    private static float Fitted(UiCanvas ui, string text, float size, float room) => Math.Min(size, size * room / Math.Max(1, ui.MeasureText(text, size)));

    /// <summary>The two bars of a pause sign, for the corner that pauses.</summary>
    public static void PauseSign(UiCanvas ui, float x, float y, float height = 14)
    {
        ui.FillRounded(x, y, height * 0.32f, height, Palette.Snow, 0.4f);
        ui.FillRounded(x + height * 0.58f, y, height * 0.32f, height, Palette.Snow, 0.4f);
    }

    /// <summary>A cross, for the corner that leaves a game instead of pausing it.</summary>
    public static void LeaveSign(UiCanvas ui, float x, float y, float size = 14)
    {
        ui.Line(x, y, x + size, y + size, size * 0.2f, Palette.Snow);
        ui.Line(x + size, y, x, y + size, size * 0.2f, Palette.Snow);
    }

    /// <summary>That corner, for screens with nothing of their own up there.</summary>
    public static void Corner(UiCanvas ui, bool leaves)
    {
        ui.FillRounded(10, 10, 60, 50, Palette.WithAlpha(Palette.Ink, 205), 0.3f);
        if (leaves) LeaveSign(ui, 31, 26, 18);
        else PauseSign(ui, 31, 24, 22);
    }
}
