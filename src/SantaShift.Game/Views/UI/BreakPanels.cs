using Raylib_cs;
using SantaShift.Core.Content;
using SantaShift.Core.Models;
using SantaShift.Game.Services;
using SantaShift.Game.Views.World;

namespace SantaShift.Game.Views.UI;

/// <summary>
/// The panels of a break, drawn over the yard or the tavern: the advent calendar, the hat shop, the drinks, a card to read
/// (a letter, the notice board, a door's surprise) and the result of a sled run or a round of snowballs. Each adds what can
/// be clicked to <see cref="Hits"/>; <see cref="Controllers.BreakMenu"/> decides what happens.
/// </summary>
public sealed class BreakPanels(GameContent content, IInputService input)
{
    public UiHits Hits { get; } = new();
    public const int CloseHit = 900, ActionHit = 901, TabHit = 910;

    private static readonly Color Panel = Palette.Hex("#1B232D"), Paper = Palette.Hex("#EFE3C4");

    private void Frame(UiCanvas ui, float x, float y, float w, float h, string title, bool closeHot, PlayerProgress? tokens, bool dim = true)
    {
        Hits.Clear();
        if (dim) ui.Cover(Palette.WithAlpha(Palette.Ink, 150));
        ui.FillRounded(x + 4, y + 7, w, h, Palette.WithAlpha(Color.Black, 90), 0.05f);
        ui.FillRounded(x, y, w, h, Panel, 0.05f);
        ui.OutlineRounded(x, y, w, h, Palette.WithAlpha(Palette.Gold, 170), 2, 0.05f);
        Festive.HollySprig(ui, x + 26, y + 24, 1f, 1f, 0.7f);
        SettingsView.CloseButton(ui, Hits, x + w - 44, y + 12, closeHot, CloseHit);
        ui.Text(title, x + w / 2, y + 12, 28, Palette.Gold, Align.Center);
        if (tokens != null) Tokens(ui, x + w - 62, y + 27, tokens.Tokens);
    }

    /// <summary>The token purse, right-aligned at x.</summary>
    public static void Tokens(UiCanvas ui, float right, float cy, int tokens)
    {
        string text = tokens.ToString();
        float w = ui.MeasureText(text, 20);
        ui.Text(text, right, cy - 10, 20, Palette.Gold, Align.Right);
        SledView.TokenIcon(ui, right - w - 15, cy, 11);
    }

    /// <summary>The line of keys along the bottom of a panel. On a phone it is a button instead, for whatever is picked out.</summary>
    private void Hint(UiCanvas ui, float cx, float y, string select, string back = "Back")
    {
        if (input.UsingTouch) { ActButton(ui, cx, y - 14, select, true); return; }
        ui.Text($"{(input.UsingGamepad ? "D-pad" : "Arrows or mouse")}  Choose      {input.Label(InputAction.Confirm)}  {select}      {input.Label(InputAction.Back)}  {back}",
            cx, y, 14, Palette.Ice, Align.Center);
    }

    /// <summary>For a finger: takes, buys or orders what is picked out (a first tap on a thing only shows it).</summary>
    private void ActButton(UiCanvas ui, float cx, float y, string text, bool can)
    {
        const float h = 38;
        float w = Math.Max(190, ui.MeasureText(text, 19) + 44);
        ui.FillRounded(cx - w / 2, y, w, h, can ? Palette.Gold : Palette.WithAlpha(Palette.Snow, 30), 0.45f);
        ui.Text(text, cx, y + 9, 19, can ? Palette.Ink : Palette.Shade(Palette.Snow, 0.6f), Align.Center);
        if (can) Hits.Add(ActionHit, cx - w / 2, y, w, h);
    }

    // ================================================================ advent calendar

    public const int AdventColumns = 6;

    public void DrawAdvent(UiCanvas ui, PlayerProgress p, int selected, bool closeHot, double time)
    {
        const float x = 90, y = 44, w = 780, h = 446, cell = 66, gap = 9;
        var d = content.Dialogue;
        var doors = content.Winter.Advent;
        Frame(ui, x, y, w, h, d.Message("advent_title"), closeHot, p);
        ui.Text($"{p.AdventOpened.Count} of {doors.Count} doors open", x + w / 2, y + 45, 14, Palette.Ice, Align.Center);
        float gx = x + 24, gy = y + 72;
        for (int i = 0; i < doors.Count; i++)
        {
            var door = doors[i];
            float cx = gx + i % AdventColumns * (cell + gap), cy = gy + i / AdventColumns * (cell + gap);
            bool open = p.AdventOpened.Contains(door.Day), ready = p.AdventReady(door), on = i == selected;
            var fill = open ? Palette.Hex("#173B30") : ready ? Palette.Gold : ((i + i / AdventColumns) % 3) switch { 0 => Palette.Berry, 1 => Palette.Pine, _ => Palette.Hex("#8C6B3A") };
            ui.FillRounded(cx, cy, cell, cell, fill, 0.14f);
            if (on) ui.OutlineRounded(cx - 3, cy - 3, cell + 6, cell + 6, Palette.Snow, 2.5f, 0.16f);
            if (open)
            {
                // The door stands ajar with its number on it, and a star inside.
                ui.Triangle(new(cx + 4, cy + 4), new(cx + 18, cy + 11), new(cx + 18, cy + cell - 11), Palette.Hex("#8C6B3A"));
                ui.Triangle(new(cx + 4, cy + 4), new(cx + 18, cy + cell - 11), new(cx + 4, cy + cell - 4), Palette.Hex("#8C6B3A"));
                Star(ui, cx + cell / 2 + 7, cy + cell / 2, 15, Palette.Gold);
                ui.Text(door.Day.ToString(), cx + cell - 8, cy + 5, 12, Palette.Shade(Palette.Snow, 0.8f), Align.Right);
            }
            else
            {
                ui.Text(door.Day.ToString(), cx + cell / 2, cy + 13, 30, ready ? Palette.Ink : Palette.Snow, Align.Center);
                float f = Math.Clamp(p.Count(door.Count) / (float)door.Target, 0, 1);
                if (ready) ui.Text(d.Message("advent_ready"), cx + cell / 2, cy + cell - 18, 12, Palette.Ink, Align.Center);
                else
                {
                    ui.FillRounded(cx + 8, cy + cell - 14, cell - 16, 6, Palette.WithAlpha(Palette.Ink, 130), 0.6f);
                    if (f > 0.02f) ui.FillRounded(cx + 8, cy + cell - 14, (cell - 16) * f, 6, Palette.Snow, 0.6f);
                }
                if (ready && !WorldEffects.ReducedMotion)
                    Star(ui, cx + cell - 9, cy + 9, 6 + 1.6f * MathF.Sin((float)time * 5 + i), Palette.Snow);
            }
            Hits.Add(i, cx, cy, cell, cell);
        }

        // The chosen door: what to do for it.
        var pick = doors[Math.Clamp(selected, 0, doors.Count - 1)];
        float px = gx + AdventColumns * (cell + gap) + 12, pw = x + w - 22 - px, py = gy;
        ui.FillRounded(px, py, pw, 291, Paper, 0.06f);
        ui.Text($"DOOR {pick.Day}", px + pw / 2, py + 14, 22, Palette.Berry, Align.Center);
        float ty = py + 48;
        foreach (var line in SpeechBubble.Wrap(ui, pick.Goal, 18, pw - 28)) { ui.Text(line, px + pw / 2, ty, 18, Palette.Ink, Align.Center); ty += 22; }
        int have = Math.Min(p.Count(pick.Count), pick.Target);
        ui.Text($"{have} / {pick.Target}", px + pw / 2, ty + 6, 16, Palette.Shade(Palette.Ink, 1.9f), Align.Center);
        ty += 36;
        bool opened = p.AdventOpened.Contains(pick.Day), isReady = p.AdventReady(pick);
        if (opened)
            foreach (var line in SpeechBubble.Wrap(ui, $"\"{pick.Inside}\"", 15, pw - 26)) { ui.Text(line, px + pw / 2, ty, 15, Palette.Pine, Align.Center); ty += 19; }
        else
        {
            ui.Text($"{pick.Tokens}", px + pw / 2 + 6, ty, 26, Palette.Berry);
            SledView.TokenIcon(ui, px + pw / 2 - 14, ty + 14, 13);
        }
        string label = opened ? d.Message("advent_opened") : isReady ? d.Message("advent_open", pick.Day) : "Not yet";
        ui.FillRounded(px + 16, py + 246, pw - 32, 32, isReady ? Palette.Berry : Palette.WithAlpha(Palette.Ink, 60), 0.4f);
        ui.Text(label, px + pw / 2, py + 253, 17, Palette.Snow, Align.Center);
        if (isReady) Hits.Add(ActionHit, px + 16, py + 246, pw - 32, 32);

        int ready24 = doors.Count(p.AdventReady);
        ui.Text(ready24 > 0 ? $"{ready24} ready to open!" : "Goals count on every shift and every break.", x + w / 2, y + h - 60, 17, ready24 > 0 ? Palette.Gold : Palette.Shade(Palette.Snow, 0.75f), Align.Center);
        if (!input.UsingTouch) Hint(ui, x + w / 2, y + h - 30, "Open it"); // the open door has its own button
    }

    private static void Star(UiCanvas ui, float cx, float cy, float r, Color c)
    {
        var o = new System.Numerics.Vector2(cx, cy);
        for (int i = 0; i < 10; i++)
        {
            float a0 = -MathF.PI / 2 + i * MathF.PI / 5, a1 = a0 + MathF.PI / 5, r0 = i % 2 == 0 ? r : r * 0.45f, r1 = i % 2 == 0 ? r * 0.45f : r;
            ui.Triangle(o, o + new System.Numerics.Vector2(MathF.Cos(a0), MathF.Sin(a0)) * r0, o + new System.Numerics.Vector2(MathF.Cos(a1), MathF.Sin(a1)) * r1, c);
        }
    }

    // ================================================================ the shop

    public const int ShopColumns = 2;

    /// <summary>The shop's tabs and what is on each.</summary>
    public static readonly (string Name, ShopSlot[] Slots)[] ShopTabs =
    [
        ("Village", [ShopSlot.Village]), ("Hats", [ShopSlot.Hat, ShopSlot.Topper]), ("Faces", [ShopSlot.Face, ShopSlot.Nose, ShopSlot.Glasses]),
        ("Coats", [ShopSlot.Coat, ShopSlot.Scarf]), ("Extras", [ShopSlot.Back, ShopSlot.Sled]),
    ];

    /// <summary>The tab being looked at.</summary>
    public int ShopTab { get; set; }

    /// <summary>What is on the open tab, in the order it is laid out.</summary>
    public IReadOnlyList<ShopItem> Shelves => (_shelves ??= ShopTabs.Select(t => (IReadOnlyList<ShopItem>)t.Slots.SelectMany(s => content.Winter.Shop.Where(i => i.Slot == s)).ToList()).ToArray())[ShopTab];
    private IReadOnlyList<ShopItem>[]? _shelves;

    public void DrawShop(UiCanvas ui, PlayerProgress p, int selected, bool closeHot)
    {
        const float x = 20, y = 20, w = 600, h = 500, cw = 274, ch = 52, gap = 6;
        var d = content.Dialogue;
        Frame(ui, x, y, w, h, d.Message("shop_title"), closeHot, p, dim: false);
        float tw = (w - 46 - 4 * 6) / ShopTabs.Length;
        for (int t = 0; t < ShopTabs.Length; t++)
        {
            float tx = x + 23 + t * (tw + 6), ty = y + 50;
            bool open = t == ShopTab;
            ui.FillRounded(tx, ty, tw, 28, open ? Palette.Gold : Palette.Hex("#2B3846"), 0.35f);
            ui.Text(ShopTabs[t].Name, tx + tw / 2, ty + 5, 17, open ? Palette.Ink : Palette.Snow, Align.Center);
            Hits.Add(TabHit + t, tx, ty, tw, 28);
        }
        float gx = x + 23, gy = y + 88;
        for (int i = 0; i < Shelves.Count; i++)
        {
            var item = Shelves[i];
            float cx = gx + i % ShopColumns * (cw + gap), cy = gy + i / ShopColumns * (ch + gap);
            bool on = i == selected, owned = p.Owns(item.Id), can = p.CanBuy(item, content.Winter.Shop), wearing = owned && p.Wearing(item);
            bool later = !owned && p.VillageItems(content.Winter.Shop) < item.AfterVillage;
            ui.FillRounded(cx, cy, cw, ch, wearing ? Palette.Hex("#2A5C4B") : owned ? Palette.Hex("#24313D") : Palette.Hex("#2B3846"), 0.14f);
            if (on) ui.OutlineRounded(cx - 1, cy - 1, cw + 2, ch + 2, Palette.Gold, 2.5f, 0.15f);
            Icon(ui, item, cx + 30, cy + ch / 2, later);
            ui.Text(ui.Fit(item.Name, 17, cw - 70), cx + 62, cy + 6, 17, later ? Palette.Shade(Palette.Snow, 0.5f) : Palette.Snow);
            string status = owned ? item.Slot == ShopSlot.Village ? d.Message("shop_built") : d.Message(wearing ? "shop_take_off" : "shop_wear")
                : later ? d.Message("shop_later", p.VillageItems(content.Winter.Shop), item.AfterVillage) : can ? d.Message("shop_buy", item.Price) : d.Message("shop_short", item.Price - p.Tokens);
            ui.Text(status, cx + 62, cy + 28, 14, owned ? Palette.Ice : can ? Palette.Gold : Palette.Shade(Palette.Snow, 0.55f));
            Hits.Add(i, cx, cy, cw, ch);
        }
        var pick = Shelves[Math.Clamp(selected, 0, Shelves.Count - 1)];
        ui.Text(ui.Fit(pick.Description, 16, w - 40), x + w / 2, y + h - (input.UsingTouch ? 67 : 58), 16, Palette.Snow, Align.Center);
        if (input.UsingTouch)
        {
            bool have = p.Owns(pick.Id), can = have ? pick.Slot != ShopSlot.Village : p.CanBuy(pick, content.Winter.Shop);
            ActButton(ui, x + w / 2, y + h - 44, have ? pick.Slot == ShopSlot.Village ? d.Message("shop_built") : d.Message(p.Wearing(pick) ? "shop_take_off" : "shop_wear") : d.Message("shop_buy", pick.Price), can);
            TryingOn(ui, p, pick);
            return;
        }
        string tabs = input.UsingGamepad ? $"{input.Label(InputAction.TabPrev)} / {input.Label(InputAction.TabNext)}" : "Tab";
        string use = p.Owns(pick.Id) ? pick.Slot == ShopSlot.Village ? "" : $"{input.Label(InputAction.Confirm)}  Put on / take off      " : $"{input.Label(InputAction.Confirm)}  Buy      ";
        ui.Text($"{tabs}  Next shelf      {use}{input.Label(InputAction.Back)}  Back", x + w / 2, y + h - 29, 14, Palette.Ice, Align.Center);
        TryingOn(ui, p, pick);
    }

    private void TryingOn(UiCanvas ui, PlayerProgress p, ShopItem pick)
    {
        if (pick.Slot is ShopSlot.Village or ShopSlot.Sled || p.Owns(pick.Id)) return;
        ui.FillRounded(700, 478, 186, 28, Palette.WithAlpha(Palette.Ink, 190), 0.5f);
        ui.Text(content.Dialogue.Message("shop_trying"), 793, 484, 15, Palette.Gold, Align.Center);
    }

    private static void Icon(UiCanvas ui, ShopItem item, float cx, float cy, bool faint)
    {
        var c = item.Color != "" ? Palette.Hex(item.Color) : Palette.Gold;
        if (faint) c = Palette.Shade(c, 0.45f);
        var snow = faint ? Palette.Shade(Palette.Snow, 0.45f) : Palette.Snow;
        switch (item.Slot)
        {
            case ShopSlot.Hat:
                ui.Triangle(new(cx - 15, cy + 12), new(cx + 15, cy + 12), new(cx + 5, cy - 17), c);
                ui.FillRounded(cx - 18, cy + 9, 36, 9, snow, 0.5f);
                ui.Circle(cx + 6, cy - 17, 5, snow);
                break;
            case ShopSlot.Scarf:
                ui.FillRounded(cx - 17, cy - 13, 34, 13, c, 0.5f);
                ui.Fill(cx + 3, cy - 4, 10, 20, Palette.Shade(c, 0.85f));
                for (int i = 0; i < 3; i++) ui.Fill(cx + 3 + i * 3.6f, cy + 16, 2, 4, c);
                break;
            case ShopSlot.Sled:
                ui.FillRounded(cx - 18, cy - 4, 34, 8, c, 0.3f);
                ui.Line(cx - 19, cy + 13, cx + 14, cy + 13, 3, snow);
                ui.Line(cx + 14, cy + 13, cx + 20, cy + 3, 3, snow);
                foreach (float dx in new[] { -11f, 8f }) ui.Line(cx + dx, cy + 4, cx + dx, cy + 13, 2.5f, snow);
                break;
            case ShopSlot.Face when item.Id.StartsWith("beard"):
                ui.Triangle(new(cx - 19, cy - 9), new(cx, cy + 20), new(cx + 19, cy - 9), c);
                foreach (var (dx, dy, r) in new[] { (-14f, -7f, 7f), (14f, -7f, 7f), (-8f, 3f, 7f), (8f, 3f, 7f), (0f, 12f, 6f) }) ui.Circle(cx + dx, cy + dy, r, c);
                foreach (int s in new[] { -1, 1 }) ui.Circle(cx + s * 6, cy - 8, 6, Palette.Shade(c, 0.85f));
                break;
            case ShopSlot.Face:
                foreach (int s in new[] { -1, 1 })
                {
                    bool droop = item.Id.Contains("walrus");
                    ui.Circle(cx + s * 6, cy, 7, c);
                    ui.Circle(cx + s * 13, cy + (droop ? 5 : 0), 5, c);
                    ui.Circle(cx + s * 18, cy + (droop ? 12 : -6), droop ? 4 : 3, c);
                }
                break;
            case ShopSlot.Nose when item.Id.Contains("carrot"):
                ui.Triangle(new(cx - 16, cy - 8), new(cx - 14, cy + 8), new(cx + 20, cy + 4), c);
                ui.Circle(cx - 15, cy, 8, c);
                break;
            case ShopSlot.Nose:
                ui.Circle(cx, cy, 13, c);
                ui.Circle(cx - 4, cy - 5, 3.5f, snow);
                break;
            case ShopSlot.Glasses:
                foreach (int s in new[] { -1, 1 }) Star(ui, cx + s * 11, cy, 12, c);
                ui.Line(cx - 5, cy - 1, cx + 5, cy - 1, 2.5f, c);
                break;
            case ShopSlot.Coat:
                foreach (int s in new[] { -1, 1 }) ui.Line(cx + s * 9, cy - 11, cx + s * 18, cy + 8, 9, c);
                ui.FillRounded(cx - 12, cy - 16, 24, 34, c, 0.3f);
                ui.Fill(cx - 2, cy - 12, 4, 28, snow);
                ui.FillRounded(cx - 9, cy - 19, 18, 7, snow, 0.5f);
                ui.Fill(cx - 12, cy + 3, 24, 4, Palette.Ink);
                break;
            case ShopSlot.Back when item.Id.Contains("wings"):
                foreach (int s in new[] { -1, 1 })
                    for (int k = 0; k < 3; k++) ui.Line(cx + s * 3, cy + 4 + k * 3, cx + s * (19 - k * 3), cy - 12 + k * 10, 7 - k, k == 1 ? Palette.Ice : c);
                break;
            case ShopSlot.Back when item.Id.Contains("key"):
                foreach (int s in new[] { -1, 1 }) { ui.Circle(cx + s * 9, cy - 8, 9, c); ui.Circle(cx + s * 9, cy - 8, 4, Palette.Ink); }
                ui.Fill(cx - 3, cy - 6, 6, 24, c);
                break;
            case ShopSlot.Back when item.Id.Contains("cape"):
                ui.Triangle(new(cx - 7, cy - 16), new(cx - 18, cy + 17), new(cx + 18, cy + 17), c);
                ui.Triangle(new(cx - 7, cy - 16), new(cx + 18, cy + 17), new(cx + 7, cy - 16), c);
                ui.FillRounded(cx - 9, cy - 19, 18, 6, Palette.Gold, 0.5f);
                break;
            case ShopSlot.Back:
                ui.Circle(cx, cy + 5, 14, c);
                ui.FillRounded(cx - 9, cy - 16, 18, 12, c, 0.4f);
                ui.Fill(cx - 7, cy - 9, 14, 3, Palette.Berry);
                break;
            case ShopSlot.Topper when item.Id.Contains("antlers"):
                foreach (int s in new[] { -1, 1 })
                {
                    ui.Line(cx + s * 4, cy + 16, cx + s * 13, cy - 2, 4, c);
                    ui.Line(cx + s * 13, cy - 2, cx + s * 12, cy - 17, 3.5f, c);
                    ui.Line(cx + s * 12, cy, cx + s * 21, cy - 8, 3, c);
                }
                break;
            case ShopSlot.Topper when item.Id.Contains("crown"):
                for (int k = 0; k < 3; k++) { ui.Fill(cx - 13 + k * 11, cy - 8, 4, 16, snow); ui.Circle(cx - 11 + k * 11, cy - 12, 3.5f, Palette.Gold); }
                ui.FillRounded(cx - 19, cy + 6, 38, 10, c, 0.6f);
                foreach (float dx in new[] { -10f, 2f, 12f }) ui.Circle(cx + dx, cy + 11, 2.5f, Palette.Berry);
                break;
            case ShopSlot.Topper when item.Id.Contains("bow"):
                foreach (int s in new[] { -1, 1 })
                {
                    ui.Triangle(new(cx, cy - 2), new(cx + s * 19, cy + 8), new(cx + s * 19, cy - 13), c);
                    ui.Triangle(new(cx + s * 19, cy + 8), new(cx, cy - 2), new(cx + s * 19, cy - 13), c);
                    ui.Line(cx, cy, cx + s * 9, cy + 17, 5, Palette.Shade(c, 0.8f));
                }
                ui.Circle(cx, cy - 2, 6, Palette.Shade(c, 0.85f));
                break;
            default:
                if (item.Id.Contains("star") || item.Id.Contains("firework")) { Star(ui, cx, cy, 18, c); break; }
                if (item.Id.Contains("tree"))
                {
                    var green = faint ? Palette.Shade(Palette.Pine, 0.6f) : Palette.Pine;
                    for (int k = 0; k < 3; k++) ui.Triangle(new(cx - 17 + k * 4, cy + 15 - k * 10), new(cx + 17 - k * 4, cy + 15 - k * 10), new(cx, cy - 1 - k * 10), green);
                    foreach (var (dx, dy) in new[] { (-7f, 10f), (6f, 7f), (-2f, 0f), (4f, -6f) }) ui.Circle(cx + dx, cy + dy, 3, dx > 0 ? Palette.Berry : c);
                    break;
                }
                for (int k = 0; k < 5; k++) // a string of lights
                {
                    float u = k / 4f, lx = cx - 18 + u * 36, ly = cy - 8 + 14 * 4 * u * (1 - u);
                    if (k > 0) ui.Line(cx - 18 + (u - 0.25f) * 36, cy - 8 + 56 * (u - 0.25f) * (1.25f - u), lx, ly, 1.5f, snow);
                    ui.Circle(lx, ly + 4, 4.5f, k % 2 == 0 ? c : faint ? Palette.Shade(Palette.Berry, 0.5f) : Palette.Berry);
                }
                break;
        }
    }

    // ================================================================ drinks

    /// <param name="canDare">There is a next shift to dare (not when visiting from the title).</param>
    public void DrawDrinks(UiCanvas ui, int selected, bool canDare, bool dared, bool closeHot)
    {
        const float x = 120, y = 250, w = 720, h = 250;
        var d = content.Dialogue;
        var drinks = content.Winter.Tavern.Drinks;
        Hits.Clear();
        ui.FillRounded(x, y, w, h, Palette.WithAlpha(Panel, 242), 0.07f);
        ui.OutlineRounded(x, y, w, h, Palette.WithAlpha(Palette.Gold, 170), 2, 0.07f);
        SettingsView.CloseButton(ui, Hits, x + w - 42, y + 10, closeHot, CloseHit);
        ui.Text(d.Message("drink_title"), x + w / 2, y + 12, 24, Palette.Gold, Align.Center);
        int n = drinks.Count + (canDare ? 1 : 0);
        float cw = (w - 40 - (n - 1) * 8) / n;
        for (int i = 0; i < n; i++)
        {
            bool dare = i == drinks.Count, on = i == selected;
            float cx = x + 20 + i * (cw + 8), cy = y + 50, ch = 128;
            ui.FillRounded(cx, cy, cw, ch, on ? Palette.Snow : Palette.Hex("#D9CFB8"), 0.08f);
            if (on) ui.OutlineRounded(cx - 2, cy - 2, cw + 4, ch + 4, Palette.Gold, 3, 0.1f);
            float mx = cx + cw / 2, my = cy + 42;
            if (dare)
            {
                Star(ui, mx, my, 24, dared ? Palette.Pine : Palette.Berry);
                ui.Text("?!", mx, my - 9, 17, Palette.Snow, Align.Center);
            }
            else
            {
                var liquid = Palette.Hex(drinks[i].Color);
                ui.FillRounded(mx - 17, my - 20, 34, 44, Palette.Hex("#8C6043"), 0.15f);
                ui.Fill(mx - 13, my - 12, 26, 32, liquid);
                ui.Fill(mx - 17, my - 5, 34, 4, Palette.Gold);
                ui.Fill(mx - 17, my + 14, 34, 4, Palette.Gold);
                foreach (var (dx, r) in new[] { (-10f, 8f), (0f, 10f), (10f, 8f) }) ui.Circle(mx + dx, my - 21, r, Palette.Hex("#FFFDF4"));
                ui.Line(mx + 18, my - 10, mx + 27, my - 6, 4, Palette.Gold);
                ui.Line(mx + 27, my - 6, mx + 27, my + 6, 4, Palette.Gold);
                ui.Line(mx + 27, my + 6, mx + 18, my + 10, 4, Palette.Gold);
            }
            float ty = cy + 80;
            foreach (var line in SpeechBubble.Wrap(ui, dare ? d.Message("drink_dare") : drinks[i].Name, 14, cw - 8).Take(3)) { ui.Text(line, mx, ty, 14, Palette.Ink, Align.Center); ty += 16; }
            Hits.Add(i, cx, cy, cw, ch);
        }
        string text = selected < drinks.Count ? drinks[Math.Max(0, selected)].Description : dared ? d.Message("drink_dare_on") : d.Message("drink_dare_text");
        ui.Text(ui.Fit(text, 16, w - 40), x + w / 2, y + (input.UsingTouch ? 184 : 190), 16, Palette.Snow, Align.Center);
        Hint(ui, x + w / 2, y + h - 28, input.UsingTouch && selected >= drinks.Count ? dared ? "Call it off" : "Dare" : "Order");
    }

    // ================================================================ something to read

    /// <summary>A sheet of paper with a few lines on it. Several pages turn with left and right.</summary>
    public void DrawPaper(UiCanvas ui, string title, string text, int page, int pages, bool closeHot, float tilt = -1.5f)
    {
        const float w = 440, h = 250, x = 480 - w / 2, y = 140;
        Hits.Clear();
        ui.Cover(Palette.WithAlpha(Palette.Ink, 120));
        ui.FillRounded(x + 5, y + 8, w, h, Palette.WithAlpha(Color.Black, 100), 0.04f);
        ui.FillRounded(x, y, w, h, Paper, 0.04f);
        ui.Circle(480, y + 4, 9, Palette.Berry); // the pin
        ui.Circle(478, y + 2, 3, Palette.WithAlpha(Palette.Snow, 170));
        ui.Text(title, 480, y + 24, 18, Palette.Berry, Align.Center);
        var lines = SpeechBubble.Wrap(ui, text, 22, w - 60);
        float ty = y + 62 + Math.Max(0, 4 - lines.Count) * 14;
        foreach (var line in lines) { ui.Text(line, 480, ty, 22, Palette.Ink, Align.Center); ty += 28; }
        SettingsView.CloseButton(ui, Hits, x + w - 38, y + 10, closeHot, CloseHit);
        string nav = pages > 1 ? input.UsingTouch ? $"{page + 1} of {pages}     tap to {(page < pages - 1 ? "turn over" : "put it back")}" : $"<  {page + 1} of {pages}  >"
            : input.Press(InputAction.Interact, input.UsingTouch ? "Tap to put it back" : "Put it back");
        ui.Text(nav, 480, y + h - 30, 15, Palette.Shade(Palette.Ink, 1.8f), Align.Center);
        Hits.Add(ActionHit, x, y + 50, w, h - 50);
    }

    // ================================================================ results of an outdoor game

    public sealed record GameResult(string Title, string Big, string Medal, Color MedalColour, IReadOnlyList<(string Label, string Value)> Rows, int Tokens, string Note);

    public void DrawResult(UiCanvas ui, GameResult r, int selected, string again, string back)
    {
        const float w = 420, h = 330, x = 480 - w / 2, y = 90;
        Hits.Clear();
        ui.Cover(Palette.WithAlpha(Palette.Ink, 110));
        ui.FillRounded(x, y, w, h, Palette.WithAlpha(Panel, 245), 0.06f);
        ui.OutlineRounded(x, y, w, h, Palette.WithAlpha(Palette.Gold, 170), 2, 0.06f);
        ui.Text(r.Title, 480, y + 14, 26, Palette.Gold, Align.Center);
        ui.Text(r.Big, 480, y + 48, 44, Palette.Snow, Align.Center);
        if (r.Medal != "")
        {
            ui.Circle(x + 62, y + 74, 27, r.MedalColour);
            ui.Circle(x + 62, y + 74, 21, Palette.Shade(r.MedalColour, 0.8f));
            Star(ui, x + 62, y + 74, 14, Palette.Snow);
            ui.Text(r.Medal, x + 62, y + 105, 14, r.MedalColour, Align.Center);
        }
        float ty = y + 128;
        foreach (var (label, value) in r.Rows)
        {
            ui.Text(label, x + 60, ty, 17, Palette.Shade(Palette.Snow, 0.8f));
            ui.Text(value, x + w - 60, ty, 17, Palette.Snow, Align.Right);
            ty += 23;
        }
        SledView.TokenIcon(ui, 480 - 28, y + 238, 13);
        ui.Text($"+{r.Tokens}", 480 - 6, y + 224, 26, Palette.Gold);
        if (r.Note != "") ui.Text(r.Note, 480, y + 256, 15, Palette.Ice, Align.Center);
        string[] labels = [again, back];
        for (int i = 0; i < 2; i++)
        {
            float bx = x + 24 + i * (w - 48 + 12) / 2, bw = (w - 48 - 12) / 2;
            bool on = i == selected;
            ui.FillRounded(bx, y + h - 50, bw, 36, on ? Palette.Gold : Palette.WithAlpha(Palette.Snow, 30), 0.4f);
            ui.Text(labels[i], bx + bw / 2, y + h - 42, 18, on ? Palette.Ink : Palette.Snow, Align.Center);
            Hits.Add(i, bx, y + h - 50, bw, 36);
        }
    }

    // ================================================================ baking

    /// <summary>The job in hand, along the bottom: what to press, the oven's dial, or the icing card.</summary>
    public void DrawBaking(UiCanvas ui, SantaShift.Core.Rules.CookieGame g, string title, string hint, string? praise, Func<int, string> key)
    {
        if (input is { UsingTouch: true, Touch: { } pad } && g.Phase == SantaShift.Core.Rules.CookiePhase.Ice)
            foreach (var spot in pad.Spots)
                if (spot.Button >= SantaShift.Core.Rules.TouchButton.Part1)
                {
                    int n = spot.Button - SantaShift.Core.Rules.TouchButton.Part1;
                    var (name, colour) = CookieView.Icing[n];
                    TouchView.PartButton(ui, spot, key(n), name, Palette.WithAlpha(colour, 240), n >= 2 ? Palette.Ink : Palette.Snow, Palette.WithAlpha(Palette.Snow, 200), pad.IsDown(spot.Button));
                }
        const float x = 210, y = 392, w = 540, h = 132;
        ui.FillRounded(x, y, w, h, Palette.WithAlpha(Panel, 235), 0.12f);
        ui.OutlineRounded(x, y, w, h, Palette.WithAlpha(Palette.Gold, 160), 2, 0.12f);
        ui.Text(title, x + 22, y + 10, 24, Palette.Gold);
        for (int i = 0; i < 3; i++) // the three jobs
            ui.Circle(x + w - 28 - (2 - i) * 20, y + 24, 6, i < (int)g.Phase ? Palette.Pine : i == (int)g.Phase ? Palette.Gold : Palette.WithAlpha(Palette.Snow, 60));
        ui.Text(hint, x + w / 2, y + h - 27, 16, Palette.Snow, Align.Center);
        if (praise != null) ui.Text(praise, 480, 352, 26, Palette.Gold, Align.Center);
        float my = y + 68;
        switch (g.Phase)
        {
            case SantaShift.Core.Rules.CookiePhase.Cut:
                ui.FillRounded(x + 60, my - 7, w - 120, 14, Palette.WithAlpha(Palette.Snow, 40), 0.5f);
                ui.FillRounded(480 - 36, my - 7, 72, 14, Palette.Pine, 0.4f);
                ui.Fill(480 - 2, my - 11, 4, 22, Palette.Gold);
                ui.Circle(480 + (float)g.Cutter * (w / 2 - 66), my, 11, Palette.Snow);
                ui.Text($"{Math.Min(g.Current + 1, 5)} of 5", x + w / 2, y + 16, 16, Palette.Ice, Align.Center);
                break;
            case SantaShift.Core.Rules.CookiePhase.Bake:
                float bx = x + 60, bw = w - 120;
                ui.FillRounded(bx, my - 10, bw, 20, Palette.Hex("#EBD6A8"), 0.4f);
                ui.Fill(bx + bw * 0.4f, my - 10, bw * 0.32f, 20, Palette.Hex("#E3BE79"));
                ui.Fill(bx + bw * (float)SantaShift.Core.Rules.CookieGame.GoldenFrom, my - 10, bw * (float)(SantaShift.Core.Rules.CookieGame.GoldenTo - SantaShift.Core.Rules.CookieGame.GoldenFrom), 20, Palette.Gold);
                ui.FillRounded(bx + bw * (float)SantaShift.Core.Rules.CookieGame.GoldenTo, my - 10, bw * 0.1f, 20, Palette.Hex("#4A2A1A"), 0.4f);
                float at = bx + bw * (float)g.Heat;
                ui.Triangle(new(at - 9, my - 25), new(at + 9, my - 25), new(at, my - 11), Palette.Snow);
                ui.Fill(at - 1.5f, my - 12, 3, 24, Palette.Ink);
                ui.Text("GOLDEN", bx + bw * 0.81f, my + 12, 11, Palette.Gold, Align.Center);
                break;
            case SantaShift.Core.Rules.CookiePhase.Ice:
                var run = g.Icing[g.Current];
                float cw = 44, left = 480 - run.Count * cw / 2;
                for (int i = 0; i < run.Count; i++)
                {
                    var (_, colour) = CookieView.Icing[run[i]];
                    bool done = i < g.Piped, next = i == g.Piped;
                    float cx = left + i * cw + cw / 2;
                    if (next) ui.Circle(cx, my, 20, Palette.Snow);
                    ui.Circle(cx, my, 16, done ? Palette.Shade(colour, 0.45f) : colour);
                    if (done) ui.Text(g.OnCookie[g.Current][i] == run[i] ? "ok" : "x", cx, my - 8, 14, Palette.Snow, Align.Center);
                    else ui.Text(key(run[i]), cx, my - 10, 18, run[i] >= 2 ? Palette.Ink : Palette.Snow, Align.Center);
                }
                ui.FillRounded(x + 170, y + 20, 200, 8, Palette.WithAlpha(Palette.Snow, 40), 0.6f);
                ui.FillRounded(x + 170, y + 20, 200 * (float)g.IceTime, 8, g.IceTime < 0.3 ? Palette.Berry : Palette.Ice, 0.6f);
                break;
        }
    }

    // ================================================================ the break's own pause menu

    public void DrawPause(UiCanvas ui, IReadOnlyList<string> items, int selected)
    {
        Hits.Clear();
        ui.Cover(Palette.WithAlpha(Palette.Ink, 190));
        ui.Text("ON A BREAK", 480, 110, 42, Palette.Snow, Align.Center);
        for (int i = 0; i < items.Count; i++)
        {
            float y = 190 + i * 54;
            bool on = i == selected;
            ui.FillRounded(330, y, 300, 42, on ? Palette.Gold : Palette.WithAlpha(Palette.Snow, 25), 0.45f);
            ui.Text(items[i], 480, y + 10, 22, on ? Palette.Ink : Palette.Snow, Align.Center);
            if (on) { Festive.HollySprig(ui, 334, y + 4, 1f, 1f, 0.55f, -0.2f); Festive.HollySprig(ui, 626, y + 4, -1f, 1f, 0.55f, 0.2f); }
            Hits.Add(i, 330, y, 300, 42);
        }
    }
}
