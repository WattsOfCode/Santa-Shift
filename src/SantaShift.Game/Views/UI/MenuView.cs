using System.Numerics;
using Raylib_cs;
using SantaShift.Core.Models;
using SantaShift.Game.Services;

namespace SantaShift.Game.Views.UI;

/// <summary>Title screen and pause / READY overlays.</summary>
public sealed class MenuView
{
    /// <param name="time">Seconds, for the drifting snow and swaying baubles.</param>
    /// <param name="reducedMotion">Keeps everything still.</param>
    /// <param name="selected">The highlighted item: 0 start, 1 mode, 2 village, 3 unlocks, 4 settings, 5 quit.</param>
    public void DrawTitle(UiCanvas ui, GameMode mode, int best, int bestRound, double time, bool reducedMotion, int selected,
        IInputService input)
    {
        ui.Fill(0, 0, UiCanvas.Width, UiCanvas.Height, Palette.WithAlpha(Palette.Ink, 185));
        Festive.Snowfall(ui, time, moving: !reducedMotion);
        DrawGarland(ui, time, reducedMotion);
        DrawTitleWithCanes(ui, time, reducedMotion);
        ui.Text("You make the toys. Santa takes the credit.", 480, 146, 22, Palette.Gold, Align.Center);
        ui.Text("Finish your shift in Santa's workshop while your boss keeps shifting the rules.", 480, 184, 16, Palette.Snow, Align.Center);

        string modeText = mode == GameMode.Relaxed ? "Relaxed" : "Standard";
        string[] items = ["Start shift", $"Mode:  {modeText}", "Visit the village", "Unlocks", "Settings", "Quit"];
        float y = TitleItemsTop;
        for (int i = 0; i < items.Length; i++, y += TitleItemStep)
            MenuItem(ui, items[i], y, i == selected, arrows: i == 1);
        ui.Text(mode == GameMode.Relaxed ? "Longer deadlines and a quota of 6: a gentler shift." : "Meet the quota to reach the next round. Miss it and the run is over.",
            480, 448, 15, Palette.Ice, Align.Center);
        if (best > 0) ui.Text($"Best ({mode}): {best} points, round {bestRound}", 480, 472, 15, Palette.Shade(Palette.Ice, 0.85f), Align.Center);
        string arrowsHint = input.UsingGamepad ? "D-pad" : "Arrows or mouse";
        string selectHint = input.UsingGamepad ? input.Label(InputAction.Confirm) : $"{input.Label(InputAction.Confirm)} or click";
        ui.Text($"{arrowsHint}  Choose      {selectHint}  Select      {input.Label(InputAction.Back)}  Quit",
            480, 508, 14, Palette.Shade(Palette.Snow, 0.65f), Align.Center);
    }

    private const float TitleItemsTop = 214, TitleItemStep = 38, ItemWidth = 300, ItemHeight = 34;
    private const int TitleItemCount = 6;

    /// <summary>Which title menu button is under <paramref name="p"/> (logical 960 x 540 coordinates), or -1.</summary>
    public static int TitleItemAt(Vector2 p)
    {
        if (p.X < 480 - ItemWidth / 2 || p.X > 480 + ItemWidth / 2 || p.Y < TitleItemsTop) return -1;
        int i = (int)((p.Y - TitleItemsTop) / TitleItemStep);
        bool onButton = p.Y - TitleItemsTop - i * TitleItemStep <= ItemHeight; // not in the gap between two
        return i < TitleItemCount && onButton ? i : -1;
    }

    /// <summary>One menu button; the selected one is gold with holly at its ends.</summary>
    private static void MenuItem(UiCanvas ui, string text, float y, bool selected, bool arrows = false)
    {
        const float w = ItemWidth, h = ItemHeight, x = 480 - w / 2;
        ui.FillRounded(x, y, w, h, selected ? Palette.Gold : Palette.WithAlpha(Palette.Ink, 200), 0.45f);
        if (!selected) ui.OutlineRounded(x, y, w, h, Palette.WithAlpha(Palette.Snow, 70), 1.5f, 0.45f);
        ui.Text(text, 480, y + 7, 20, selected ? Palette.Ink : Palette.Snow, Align.Center);
        if (!selected) return;
        Festive.HollySprig(ui, x + 4, y + 4, 1f, 1f, 0.55f, -0.2f);
        Festive.HollySprig(ui, x + w - 4, y + 4, -1f, 1f, 0.55f, 0.2f);
        if (arrows)
        {
            ui.Text("<", x + 30, y + 7, 20, Palette.Ink);
            ui.Text(">", x + w - 30, y + 7, 20, Palette.Ink, Align.Right);
        }
    }

    /// <summary>The pause menu, with the player's current controls beside it (keyboard and controller).</summary>
    /// <param name="selected">0 resume, 1 restart, 2 settings, 3 quit to title.</param>
    public void DrawPause(UiCanvas ui, int selected, ControlBindings c, IInputService input)
    {
        Hits.Clear();
        ui.Fill(0, 0, UiCanvas.Width, UiCanvas.Height, Palette.WithAlpha(Palette.Ink, 205));
        ui.Text("PAUSED", 250, 92, 48, Palette.Snow, Align.Center);
        string[] items = ["Resume", "Restart shift", "Settings", "Quit to title"];
        float y = 170;
        for (int i = 0; i < items.Length; i++, y += 54)
        {
            MenuItemAt(ui, 250, items[i], y, i == selected);
            Hits.Add(i, 250 - PauseItemWidth / 2, y, PauseItemWidth, PauseItemHeight);
        }
        string arrowsHint = input.UsingGamepad ? "D-pad" : "Arrows or mouse";
        ui.Text($"{arrowsHint}  Choose     {input.Label(InputAction.Confirm)}  Select     {input.Label(InputAction.Pause)}  Resume",
            250, 400, 14, Palette.Shade(Palette.Snow, 0.65f), Align.Center);

        // Controls card
        const float px = 470, py = 70, pw = 450, ph = 380;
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
            ry += 40;
        }
        ui.Text("At the bench, hammer the parts on in the order shown.", px + pw / 2, ry + 6, 14, Palette.Ice, Align.Center);
        ui.Text("Change any of these in Settings > Controls.", px + pw / 2, ry + 28, 14, Palette.Shade(Palette.Snow, 0.65f), Align.Center);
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
        ui.Fill(0, 0, UiCanvas.Width, UiCanvas.Height, Palette.WithAlpha(Palette.Ink, 220));
        ui.Text(question, 480, 210, 28, Palette.Snow, Align.Center);
        const float w = 170, h = 44, y = 262;
        string[] labels = [$"{input.Label(InputAction.Confirm)}  Yes", $"{input.Label(InputAction.Back)}  No"];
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
