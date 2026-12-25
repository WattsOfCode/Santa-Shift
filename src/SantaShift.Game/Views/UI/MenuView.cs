using System.Numerics;
using Raylib_cs;
using SantaShift.Core.Models;
using SantaShift.Game.Services;

namespace SantaShift.Game.Views.UI;

/// <summary>Title screen and pause / READY overlays.</summary>
public sealed class MenuView
{
    /// <summary>What the title screen shows about the player so far.</summary>
    public readonly record struct TitleFacts(int Best, int BestRound, int Tokens, int DoorsReady);

    /// <summary>The title screen, over the village at night: the name and the menu down the left, how the player is doing on the right.</summary>
    /// <param name="time">Seconds, for the swaying baubles.</param>
    /// <param name="reducedMotion">Keeps everything still.</param>
    /// <param name="selected">The highlighted item: 0 start, 1 mode, 2 village, 3 unlocks, 4 settings, 5 quit.</param>
    public void DrawTitle(UiCanvas ui, GameMode mode, TitleFacts facts, double time, bool reducedMotion, int selected, IInputService input)
    {
        // Dark behind the words, clearing towards the village.
        ui.Fill(ui.Left, 0, -ui.Left, UiCanvas.Height, Palette.WithAlpha(TitleNight, 235));
        ui.FillAcross(0, 0, 330, UiCanvas.Height, Palette.WithAlpha(TitleNight, 235), Palette.WithAlpha(TitleNight, 195));
        ui.FillAcross(330, 0, 290, UiCanvas.Height, Palette.WithAlpha(TitleNight, 195), Palette.WithAlpha(TitleNight, 0));
        if (!input.UsingTouch) ui.Fill(0, 508, UiCanvas.Width, 32, Palette.WithAlpha(TitleNight, 150)); // the line of keys, which a phone has no use for
        DrawTitleBaubles(ui, time, reducedMotion);

        SnowCapped(ui, "The", TitleX + 2, 40, 30, 1.5f);
        SnowCapped(ui, "SANTA SHIFT", TitleX, 62, 74, 2.5f);
        ui.Text("You make the toys. Santa takes the credit.", TitleX + 2, 146, 20, Palette.Gold);

        string[] labels = ["Start shift", "Mode", "Visit the village", "Unlocks", "Settings", .. OperatingSystem.IsBrowser() ? Array.Empty<string>() : ["Quit"]];
        for (int i = 0; i < labels.Length; i++)
        {
            var r = TitleItem(i);
            bool on = i == selected;
            if (i == 0) // the way in: big, and warm even when it isn't chosen
            {
                ui.FillRounded(r.X + 3, r.Y + 4, r.Width, r.Height, Palette.WithAlpha(TitleNight, 200), 0.4f);
                ui.FillRounded(r.X, r.Y, r.Width, r.Height, on ? Palette.Gold : Palette.Berry, 0.4f);
                ui.Text(labels[i], r.X + r.Width / 2, r.Y + 11, 28, on ? Palette.Ink : Palette.Snow, Align.Center);
                if (!on) continue;
                Festive.HollySprig(ui, r.X + 6, r.Y + 6, 1f, 1f, 0.75f, -0.2f);
                Festive.HollySprig(ui, r.X + r.Width - 6, r.Y + 6, -1f, 1f, 0.75f, 0.2f);
                continue;
            }
            if (on)
            {
                ui.FillRounded(r.X, r.Y, r.Width, r.Height, Palette.WithAlpha(Palette.Gold, 48), 0.4f);
                ui.FillRounded(r.X, r.Y + 5, 4, r.Height - 10, Palette.Gold, 1);
            }
            ui.Text(labels[i], r.X + 18, r.Y + r.Height / 2 - 10, 20, on ? Palette.Gold : Palette.Snow);
            if (i != 1) continue;
            // The mode is a switch between two words.
            string[] modes = ["Standard", "Relaxed"];
            for (int k = 0; k < 2; k++)
            {
                bool chosen = (mode == GameMode.Relaxed) == (k == 1);
                float x = r.X + 104 + k * 96;
                ui.FillRounded(x, r.Y + 4, 92, r.Height - 8, chosen ? Palette.Pine : Palette.WithAlpha(Palette.Snow, 22), 0.5f);
                ui.Text(modes[k], x + 46, r.Y + r.Height / 2 - 9, 17, chosen ? Palette.Snow : Palette.Shade(Palette.Snow, 0.7f), Align.Center);
            }
        }
        string about = selected switch
        {
            1 => mode == GameMode.Relaxed ? "Longer deadlines and smaller quotas: a gentler shift." : "Meet the quota or the run is over. Santa expects results.",
            2 => "No clock, no quota: just snow, cocoa and a visit to Santa.",
            3 => "Hats, perks and helpers you have earned.",
            4 => "Sound, display, controls and the rest.",
            5 => "The toys will still be here tomorrow.",
            _ => "Finish your shift while your boss keeps shifting the rules.",
        };
        ui.Text(about, TitleX + 2, TitleItem(labels.Length - 1).Y + TitleItem(1).Height + 10, 15, Palette.Ice);

        DrawTitleFacts(ui, mode, facts);
        if (input.UsingTouch) return;
        string arrowsHint = input.UsingGamepad ? "D-pad" : "Arrows or mouse";
        string selectHint = input.UsingGamepad ? input.Label(InputAction.Confirm) : $"{input.Label(InputAction.Confirm)} or click";
        ui.Text($"{arrowsHint}  Choose      {selectHint}  Select{(OperatingSystem.IsBrowser() ? "" : $"      {input.Label(InputAction.Back)}  Quit")}", TitleX + 2, 516, 14, Palette.Shade(Palette.Snow, 0.75f));
    }

    private static readonly Color TitleNight = Palette.Hex("#0C1322");
    private const float TitleX = 54, TitleItemsTop = 186;
    private const int TitleItemCount = 6;

    /// <summary>Where a title menu item is drawn (logical 960 x 540 coordinates).</summary>
    private static Rectangle TitleItem(int i)
    {
        float pitch = UiHits.Fingers ? 47 : 38; // further apart for a finger
        return i == 0 ? new(TitleX, TitleItemsTop, 310, 52) : new(TitleX, TitleItemsTop + 64 + (i - 1) * pitch, 310, pitch - 4);
    }

    /// <summary>Which title menu item is under <paramref name="p"/>, or -1.</summary>
    public static int TitleItemAt(Vector2 p)
    {
        for (int i = 0; i < TitleItemCount; i++)
            if (Raylib.CheckCollisionPointRec(p, TitleItem(i))) return i;
        return -1;
    }

    /// <summary>A gift tag in the corner: the best shift in this mode, tokens saved up, and any advent doors waiting. Nothing until there is something to say.</summary>
    private static void DrawTitleFacts(UiCanvas ui, GameMode mode, TitleFacts f)
    {
        var lines = new List<(string Text, Color Colour)>();
        if (f.Best > 0) lines.Add(($"Best {mode.ToString().ToLowerInvariant()} run: {f.Best} points, round {f.BestRound}", Palette.Snow));
        if (f.Tokens > 0) lines.Add(($"{f.Tokens} gift token{(f.Tokens == 1 ? "" : "s")} to spend", Palette.Gold));
        if (f.DoorsReady > 0) lines.Add(($"{f.DoorsReady} advent door{(f.DoorsReady == 1 ? "" : "s")} ready to open", Palette.Ice));
        if (lines.Count == 0) return;
        float w = lines.Max(l => ui.MeasureText(l.Text, 16)) + 36, h = lines.Count * 22 + 18, x = UiCanvas.Width - 28 - w, y = 494 - h;
        ui.FillRounded(x, y, w, h, Palette.WithAlpha(TitleNight, 205), 0.2f);
        ui.OutlineRounded(x, y, w, h, Palette.WithAlpha(Palette.Gold, 130), 1.5f, 0.2f);
        Festive.HollySprig(ui, x + w - 6, y + 6, -1f, 1f, 0.6f, 0.2f);
        for (int i = 0; i < lines.Count; i++) ui.Text(lines[i].Text, x + 18, y + 11 + i * 22, 16, lines[i].Colour);
    }

    /// <summary>Red letters with snow settled along their tops, a dark edge and a gold shadow.</summary>
    private static void SnowCapped(UiCanvas ui, string text, float x, float y, float size, float edge)
    {
        var dark = Palette.Shade(TitleNight, 0.8f);
        for (int i = 0; i < 8; i++)
        {
            float a = i * MathF.Tau / 8;
            ui.Text(text, x + MathF.Cos(a) * edge, y + MathF.Sin(a) * edge - size * 0.022f, size, dark);
        }
        ui.Text(text, x + size * 0.045f, y + size * 0.06f, size, Palette.Gold);
        ui.Text(text, x, y - size * 0.05f, size, Palette.Hex("#FFFFFF"));
        ui.Text(text, x, y, size, Festive.CaneRed);
    }

    /// <summary>Glass baubles hanging from the top right, clear of the words.</summary>
    private static void DrawTitleBaubles(UiCanvas ui, double time, bool still)
    {
        (float X, float Thread, float R, Color C, int Style)[] baubles =
            [(650, 34, 11, Palette.Ice, 2), (742, 62, 15, Palette.Berry, 3), (812, 30, 12, Palette.Gold, 1), (872, 84, 17, Festive.HollyLight, 3), (926, 46, 14, Palette.Berry, 1)];
        for (int i = 0; i < baubles.Length; i++)
        {
            var b = baubles[i];
            Festive.Ornament(ui, b.X, b.Thread, b.R, b.C, b.Style, still ? 0 : 0.06f * MathF.Sin((float)time * (1.1f + i * 0.13f) + i * 1.7f));
        }
    }

    /// <summary>The pause menu, with the player's current controls beside it (keyboard and controller).</summary>
    /// <param name="selected">0 resume, 1 restart, 2 settings, 3 quit to title.</param>
    public void DrawPause(UiCanvas ui, int selected, ControlBindings c, IInputService input)
    {
        Hits.Clear();
        ui.Cover(Palette.WithAlpha(Palette.Ink, 205));
        ui.Text("PAUSED", 250, 92, 48, Palette.Snow, Align.Center);
        string[] items = ["Resume", "Restart shift", "Settings", "Quit to title"];
        float y = 170;
        for (int i = 0; i < items.Length; i++, y += 54)
        {
            MenuItemAt(ui, 250, items[i], y, i == selected);
            Hits.Add(i, 250 - PauseItemWidth / 2, y, PauseItemWidth, PauseItemHeight);
        }
        // Controls card
        const float px = 470, py = 70, pw = 450, ph = 380;
        if (input.UsingTouch) { DrawTouchCard(ui, px, py, pw, ph); return; }
        string arrowsHint = input.UsingGamepad ? "D-pad" : "Arrows or mouse";
        ui.Text($"{arrowsHint}  Choose     {input.Label(InputAction.Confirm)}  Select     {input.Label(InputAction.Pause)}  Resume",
            250, 400, 14, Palette.Shade(Palette.Snow, 0.65f), Align.Center);
        ui.FillRounded(px, py, pw, ph, Palette.Hex("#1B232D"), 0.06f);
        ui.OutlineRounded(px, py, pw, ph, Palette.WithAlpha(Palette.Gold, 150), 2, 0.06f);
        Festive.HollySprig(ui, px + pw - 24, py + 22, -1f, 1f, 0.6f);
        ui.Text("CONTROLS", px + 24, py + 16, 24, Palette.Gold);
        ui.Text("Keyboard", px + 230, py + 54, 14, Palette.Ice, Align.Center);
        ui.Text("Controller", px + 370, py + 54, 14, Palette.Ice, Align.Center);

        string K(string a) => InputNames.Key(c.KeyAt(a, 0) != "" ? c.KeyAt(a, 0) : c.KeyAt(a, 1));
        string B(string a) => InputNames.Button(c.PadFor(a));
        (string What, string Keys, string Pad)[] rows =
        [
            ("Move", $"{K(ControlBindings.MoveUp)} {K(ControlBindings.MoveLeft)} {K(ControlBindings.MoveDown)} {K(ControlBindings.MoveRight)}", "Left stick"),
            ("Look around", "Mouse", "Right stick"),
            ("Run (on breaks)", K(ControlBindings.Run), B(ControlBindings.Run)),
            ("Use / pick up", K(ControlBindings.Interact), B(ControlBindings.Interact)),
            ("Hammer parts", string.Join(" ", ControlBindings.PartActions.Select(K)) + " or click",
                string.Join(" ", ControlBindings.PartActions.Select(B))),
            ("Drift / snowball", $"{K(ControlBindings.Drift)} / {K(ControlBindings.Throw)}", $"{B(ControlBindings.Drift)} / {B(ControlBindings.Throw)}"),
            ("Pause", "Esc", "Start"),
        ];
        float ry = py + 80;
        foreach (var (what, keys, pad) in rows)
        {
            ui.Line(px + 20, ry - 6, px + pw - 20, ry - 6, 1, Palette.WithAlpha(Palette.Snow, 25));
            ui.Text(ui.Fit(what, 16, 150), px + 24, ry + 2, 16, Palette.Snow);
            ui.Text(ui.Fit(keys, 16, 130), px + 230, ry + 3, 16, Palette.Gold, Align.Center);
            ui.Text(ui.Fit(pad, 16, 130), px + 370, ry + 3, 16, Palette.Gold, Align.Center);
            ry += 35;
        }
        ui.Text("At the bench, hammer the parts on in the order shown.", px + pw / 2, ry + 6, 14, Palette.Ice, Align.Center);
        ui.Text("Change any of these in Settings > Controls.", px + pw / 2, ry + 28, 14, Palette.Shade(Palette.Snow, 0.65f), Align.Center);
    }

    /// <summary>The controls card on a phone: what each thumb does.</summary>
    private static void DrawTouchCard(UiCanvas ui, float px, float py, float pw, float ph)
    {
        ui.FillRounded(px, py, pw, ph, Palette.Hex("#1B232D"), 0.06f);
        ui.OutlineRounded(px, py, pw, ph, Palette.WithAlpha(Palette.Gold, 150), 2, 0.06f);
        Festive.HollySprig(ui, px + pw - 24, py + 22, -1f, 1f, 0.6f);
        ui.Text("CONTROLS", px + 24, py + 16, 24, Palette.Gold);
        (string What, string How)[] rows =
        [
            ("Walk", "The stick"), ("Run (on breaks)", "Push the stick past its ring"), ("Look around", "Drag anywhere else"), ("Use / pick up", "USE, or tap the prompt"),
            ("Build a toy", "Tap its parts in order"), ("Pause", "Tap the clock"),
        ];
        float y = py + 66;
        foreach (var (what, how) in rows)
        {
            ui.Line(px + 20, y - 8, px + pw - 20, y - 8, 1, Palette.WithAlpha(Palette.Snow, 25));
            ui.Text(what, px + 24, y + 4, 18, Palette.Snow);
            ui.Text(how, px + pw - 24, y + 4, 18, Palette.Gold, Align.Right);
            y += 45;
        }
        ui.Text("Left-handed? Settings > Controls swaps the sides.", px + pw / 2, y + 6, 16, Palette.Ice, Align.Center);
    }

    private static void MenuItemAt(UiCanvas ui, float cx, string text, float y, bool selected)
    {
        const float w = PauseItemWidth, h = PauseItemHeight;
        float x = cx - w / 2;
        ui.FillRounded(x, y, w, h, selected ? Palette.Gold : Palette.WithAlpha(Palette.Snow, 25), 0.45f);
        ui.Text(text, cx, y + 10, 22, selected ? Palette.Ink : Palette.Snow, Align.Center);
        if (!selected) return;
        Festive.HollySprig(ui, x + 4, y + 4, 1f, 1f, 0.55f, -0.2f);
        Festive.HollySprig(ui, x + w - 4, y + 4, -1f, 1f, 0.55f, 0.2f);
    }

    private const float PauseItemWidth = 280, PauseItemHeight = 42;

    /// <summary>The buttons drawn last (pause items 0-3, or confirm Yes 0 / No 1), for the mouse.</summary>
    public UiHits Hits { get; } = new();

    /// <summary>A yes / no question with two buttons; <paramref name="hovered"/> is the one under the mouse (0 yes, 1 no).</summary>
    public void DrawConfirm(UiCanvas ui, string question, IInputService input, int hovered = -1)
    {
        Hits.Clear();
        ui.Cover(Palette.WithAlpha(Palette.Ink, 220));
        ui.Text(question, 480, 210, 28, Palette.Snow, Align.Center);
        const float w = 170, h = 44, y = 262;
        string[] labels = [input.Press(InputAction.Confirm, "Yes"), input.Press(InputAction.Back, "No")];
        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? 480 - 12 - w : 480 + 12;
            bool hot = hovered == i;
            ui.FillRounded(x, y, w, h, hot ? Palette.Gold : Palette.WithAlpha(Palette.Snow, 25), 0.45f);
            if (!hot) ui.OutlineRounded(x, y, w, h, Palette.WithAlpha(Palette.Gold, 140), 1.5f, 0.45f);
            ui.Text(labels[i], x + w / 2, y + 11, 22, hot ? Palette.Ink : Palette.Gold, Align.Center);
            Hits.Add(i, x, y, w, h);
        }
    }

    /// <param name="assemblyWarning">Shown under the countdown when the bench works differently this round.</param>
    /// <summary>
    /// The cover image (debug --cover): the title, candy canes, garland and tagline over the workshop, kept inside the
    /// middle 680 x 540 so a 630 x 500 crop (itch.io) keeps all of it.
    /// </summary>
    public static void DrawCover(UiCanvas ui)
    {
        // Darken the top for the title and the bottom edge a little, fading into the room.
        for (int i = 0; i < 24; i++)
        {
            float t = i / 24f;
            ui.Fill(0, i * 9, UiCanvas.Width, 9, Palette.WithAlpha(Palette.Ink, (byte)(215 * (1 - t) * (1 - t))));
            ui.Fill(0, UiCanvas.Height - (i + 1) * 4, UiCanvas.Width, 4, Palette.WithAlpha(Palette.Ink, (byte)(150 * (1 - t))));
        }
        DrawGarland(ui, 0, still: true);
        DrawTitleWithCanes(ui, 0, still: true);
        const string tagline = "You make the toys. Santa takes the credit.";
        ui.Text(tagline, 482, 152, 24, Palette.WithAlpha(Palette.Ink, 200), Align.Center);
        ui.Text(tagline, 480, 150, 24, Palette.Gold, Align.Center);
    }

    public void DrawReady(UiCanvas ui, float secondsLeft, string? assemblyWarning = null)
    {
        ui.FillRounded(380, 230, 200, 80, Palette.WithAlpha(Palette.Ink, 220), 0.3f);
        ui.Text("READY", 480, 244, 40, Palette.Gold, Align.Center);
        ui.Text($"{Math.Max(0.1f, secondsLeft):0.0}", 480, 286, 16, Palette.Snow, Align.Center);
        if (assemblyWarning != null) PerkPickView.AssemblyWarning(ui, assemblyWarning, 322);
    }

    private const string Title = "SANTA SHIFT", TitleThe = "The";
    private const float TitleSize = 64, TitleY = 70, TheSize = 30, TheGap = 4, TheRaise = -5;

    /// <summary>
    /// The title in festive red with a gold shadow, between two candy canes wrapped in holly. A smaller "The" sits in
    /// front of it, raised a little; the pair is centred together.
    /// </summary>
    private static void DrawTitleWithCanes(UiCanvas ui, double time, bool still)
    {
        float titleW = ui.MeasureText(Title, TitleSize), theW = ui.MeasureText(TitleThe, TheSize);
        float left = 480 - (theW + TheGap + titleW) / 2, right = left + theW + TheGap + titleW;
        float sway = still ? 0 : 0.035f * MathF.Sin((float)time * 1.2f);
        Festive.CandyCane(ui, left - 44, TitleY - 12, TitleY + 100, hookSide: -1, sway: -sway);
        Festive.CandyCane(ui, right + 44, TitleY - 12, TitleY + 100, hookSide: 1, sway: sway);

        Festive3(ui, TitleThe, left, TitleY - TheRaise, TheSize, 1.5f);
        Festive3(ui, Title, left + theW + TheGap, TitleY, TitleSize, 2f);
    }

    /// <summary>Red lettering with a dark outline and a gold drop shadow, left-aligned at (x, y).</summary>
    private static void Festive3(UiCanvas ui, string text, float x, float y, float size, float outline)
    {
        foreach (var (dx, dy) in new[] { (-outline, 0f), (outline, 0f), (0f, -outline), (0f, outline) })
            ui.Text(text, x + dx, y + dy, size, Palette.Shade(Palette.Ink, 0.8f));
        float shadow = size / 16;
        ui.Text(text, x + shadow * 0.75f, y + shadow, size, Palette.Gold);
        ui.Text(text, x, y, size, Festive.CaneRed);
    }

    /// <summary>A holly garland swagged along the top edge, with glass baubles hanging from where it is pinned up.</summary>
    private static void DrawGarland(UiCanvas ui, double time, bool still)
    {
        const float span = 160, dip = 22;
        for (float x0 = 0; x0 < UiCanvas.Width; x0 += span)
        {
            static float Sag(float t) => 4 + dip * 4 * t * (1 - t);
            for (float t = 0; t < 1; t += 0.05f) // the rope the leaves are tied along
                ui.Line(x0 + t * span, Sag(t), x0 + (t + 0.05f) * span, Sag(t + 0.05f), 4, Festive.HollyDark);
            int k = 0;
            for (float t = 0.04f; t < 1; t += 0.12f, k++)
            {
                float x = x0 + t * span, y = Sag(t);
                float side = k % 2 == 0 ? -1 : 1;
                var dir = Vector2.Normalize(new Vector2(0.9f + 0.25f * side, 0.55f * side + 0.15f));
                Festive.HollyLeaf(ui, new Vector2(x, y), dir, 24, 7.5f, k % 3 == 0 ? Festive.HollyLight : Festive.Holly, Festive.HollyDark);
            }
        }
        for (float x0 = span; x0 < UiCanvas.Width; x0 += span)
        {
            Festive.Berry(ui, x0 - 4, 7, 4.5f);
            Festive.Berry(ui, x0 + 4, 9, 4.5f);
            Festive.Berry(ui, x0, 13, 4.5f);
        }

        // Baubles hang at the sides, clear of the title.
        (float X, float Thread, float R, Color C, int Style)[] baubles =
        [
            (36, 92, 17, Palette.Berry, 1), (112, 46, 13, Palette.Gold, 2), (178, 132, 15, Festive.HollyLight, 3),
            (782, 124, 15, Palette.Ice, 2), (850, 52, 14, Palette.Berry, 3), (922, 100, 17, Palette.Gold, 1),
        ];
        for (int i = 0; i < baubles.Length; i++)
        {
            var b = baubles[i];
            float swing = still ? 0 : 0.06f * MathF.Sin((float)time * (1.1f + i * 0.13f) + i * 1.7f);
            Festive.Ornament(ui, b.X, b.Thread, b.R, b.C, b.Style, swing);
        }
    }

}
