using System.Numerics;
using Raylib_cs;
using SantaShift.Core.Content;
using SantaShift.Core.Models;
using SantaShift.Core.Rules;
using SantaShift.Game.Services;
using SantaShift.Game.Views.UI;

namespace SantaShift.Game.Views.World;

/// <summary>The Tipsy Reindeer's taproom: the fire, the patrons on their stools (some of them the player's own helpers) and their talk.</summary>
public sealed class TavernView
{
    private readonly GameContent _content;
    private readonly IAssetLibrary _assets;
    private readonly WorldSpace _world;
    private readonly YardView _yard;
    private readonly LightScene _light;
    private readonly List<(ElfFigure Figure, TavernSeat Seat, string? Name)> _patrons = [];

    public TavernView(GameContent content, IAssetLibrary assets, WorldSpace world, YardView yard, IReadOnlyList<HelperSpec> crew)
    {
        (_content, _assets, _world, _yard) = (content, assets, world, yard);
        var indoors = world.Lighting?.Indoors ?? new LightScene();
        _light = new LightScene
        {
            Lights = content.Winter.Tavern.Lights,
            AmbientSky = [0.17f, 0.13f, 0.12f], AmbientGround = [0.24f, 0.14f, 0.08f],
            Direction = indoors.Direction, DirectionalColor = [0.09f, 0.07f, 0.06f],
            FogColor = [0.08f, 0.045f, 0.025f], FogDensity = 0.014f, Fill = 0.4f,
        };
        // Cameo seats go to the player's helpers, in their work vests, while there are any.
        int next = 0;
        foreach (var seat in content.Winter.Tavern.Seats)
        {
            var figure = new ElfFigure(assets) { Hat = Palette.Hex(seat.Hat) };
            string? name = null;
            if (seat.Plays != null) figure.Worn.Add((AssetLibrary.PropFile(seat.Plays), Color.White, false));
            if (seat.Cameo && next < crew.Count)
            {
                var who = crew[next++];
                figure.Hat = HelperView.HatOf(who.Role);
                figure.Worn.Add((HelperView.VestOf(who.Role), Color.White, false));
                name = who.Name;
            }
            _patrons.Add((figure, seat, name));
        }
    }

    public void Draw(BreakElf elf, TavernChat chat, double time)
    {
        Raylib.ClearBackground(Palette.Ink);
        Raylib.BeginMode3D(_world.Camera);
        _world.Lighting?.Use(_light);
        if (_assets.TryGetModel("tavern_room.glb", out var room)) Raylib.DrawModel(room, Vector3.Zero, 1, Color.White);
        foreach (var prop in _content.Winter.Tavern.Props)
            if (_assets.TryGetModel(AssetLibrary.PropFile(prop.Model), out var model))
                Raylib.DrawModelEx(model, new Vector3((float)prop.X, (float)prop.Y, (float)prop.Z), Vector3.UnitY, (float)prop.Yaw, new Vector3((float)prop.Scale), Color.White);

        float dt = Raylib.GetFrameTime();
        for (int i = 0; i < _patrons.Count; i++)
        {
            var (figure, seat, _) = _patrons[i];
            var at = new Vector3((float)seat.X, seat.Standing ? 0 : 0.1f, (float)seat.Z);
            if (seat.Plays != null) // the band: up on the stage, bobbing in time
            {
                float beat2 = WorldEffects.ReducedMotion ? 0 : (float)time * 11.6f; // two bobs to the bar of the jig
                at.Y = (float)seat.Y + 0.05f * MathF.Abs(MathF.Sin(beat2 / 2 + i));
                figure.Draw(at, (float)seat.Yaw + 9 * MathF.Sin(beat2 / 4 + i * 2), new ElfPose(false, ElfActivity.None, 0, Pushing: true), dt);
                continue;
            }
            bool talking = chat.Bubbles.Any(b => b.Seat == i && b.Start <= chat.Seconds);
            // Everybody drinks now and then, each in their own time.
            double beat = (time + i * 3.7) % (9 + i % 4);
            figure.InHand = seat.Standing ? null : AssetLibrary.MugModel;
            figure.Draw(at, (float)seat.Yaw + (talking ? 6 * MathF.Sin((float)time * 6) : 0),
                new ElfPose(false, seat.Standing ? ElfActivity.None : ElfActivity.Sitting, 0, Drinking: !talking && !seat.Standing && beat < 1.4), dt);
        }
        _yard.DrawPlayer(_yard.PlayerFigure, elf, time);
        DrawGlow(time);
        _yard.DrawSprites(elf, time);
        Raylib.EndMode3D();
    }

    /// <summary>The fire and candles flicker; motes of dust and steam hang in the light.</summary>
    private void DrawGlow(double time)
    {
        float t = WorldEffects.ReducedMotion ? 0 : (float)time;
        Rlgl.DisableDepthMask();
        Raylib.BeginBlendMode(BlendMode.Additive);
        void Glow(Vector3 at, float size, Color c) => Raylib.DrawBillboard(_world.Camera, _yard.Outdoors.Soft, at, size, c);
        float fire = 0.85f + 0.15f * MathF.Sin(t * 11) * MathF.Sin(t * 7.3f);
        Glow(new Vector3(-3.4f, 0.55f, -2.8f), 2.4f * fire, new Color(255, 130, 50, 120));
        for (int i = 0; i < 9; i++) // sparks
        {
            float u = (t * 0.55f + i / 9f) % 1;
            Glow(new Vector3(-3.4f + 0.35f * MathF.Sin(i * 3 + t), 0.4f + u * 1.0f, -2.75f), 0.05f, new Color(255, 190, 90, (int)(255 * (1 - u))));
        }
        foreach (var l in _content.Winter.Tavern.Lights.Where(l => l.Name.StartsWith("candle")))
            Glow(new Vector3((float)l.X, 0.8f, (float)l.Z), 0.42f * (0.9f + 0.1f * MathF.Sin(t * 9 + (float)l.X)), new Color(255, 190, 100, 150));
        for (int k = 0; k < 3; k++) // the strings of lights overhead
            for (int i = 1; i < 26; i += 2)
            {
                float u = i / 26f;
                var (z0, z1, x0) = k switch { 0 => (3.6f, -0.4f, -5.3f), 1 => (-0.2f, 3.4f, -5.3f), _ => (1.6f, 1.2f, 5.3f) };
                Color c = (i % 4) switch { 0 => new(255, 210, 110, 90), 1 => new(255, 90, 80, 90), 2 => new(110, 150, 255, 90), _ => new(100, 240, 140, 90) };
                Glow(new Vector3(x0 + (-2 * x0) * u, 2.93f - 0.42f * 4 * u * (1 - u), z0 + (z1 - z0) * u), 0.3f + 0.06f * MathF.Sin(t * 2 + i), c);
            }
        for (int i = 0; i < 6; i++) Glow(new Vector3(3.52f + i * 0.35f, 0.32f, 2.0f), 0.4f, new Color(255, 200, 110, 110)); // footlights
        for (int i = 0; i < 26; i++)
        {
            float x = 4.8f * MathF.Sin(i * 12.9f), z = 3.2f * MathF.Sin(i * 7.7f + 1), y = 0.5f + (i * 0.37f + t * 0.03f) % 2.2f;
            Glow(new Vector3(x + 0.2f * MathF.Sin(t * 0.3f + i), y, z), 0.035f, new Color(255, 215, 160, 70));
        }
        Raylib.EndBlendMode();
        Rlgl.EnableDepthMask();
    }

    /// <summary>The talk over the patrons' heads, and the names of the player's own helpers among them.</summary>
    public void DrawTalk(UiCanvas ui, TavernChat chat, Vector3 elf)
    {
        for (int i = 0; i < _patrons.Count; i++)
        {
            if (_patrons[i].Name is not { } name) continue;
            var head = Head(i);
            if (!_world.InFront(head) || Vector3.Distance(head, elf) > 5) continue;
            var p = _world.ToUi(head);
            float w = ui.MeasureText(name, 12) + 12;
            ui.FillRounded(p.X - w / 2, p.Y + 1, w, 16, Palette.WithAlpha(Palette.Ink, 180), 0.5f);
            ui.Text(name, p.X, p.Y + 3, 12, Palette.Gold, Align.Center);
        }
        foreach (var b in chat.Bubbles)
        {
            if (b.Seat >= _patrons.Count) continue;
            var head = Head(b.Seat);
            if (!_world.InFront(head)) continue;
            var p = _world.ToUi(head);
            if (p.X is < -60 or > 1020) continue;
            SpeechBubble.Draw(ui, b.Text, p.X, p.Y - 2, (float)TavernChat.Scale(b, chat.Seconds));
        }
    }

    private Vector3 Head(int i)
    {
        var s = _patrons[i].Seat;
        return new Vector3((float)s.X, s.Plays != null ? 1.55f : s.Standing ? 1.28f : 1.36f, (float)s.Z);
    }
}
