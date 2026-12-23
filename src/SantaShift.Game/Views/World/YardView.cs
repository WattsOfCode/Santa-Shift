using System.Numerics;
using Raylib_cs;
using SantaShift.Core.Content;
using SantaShift.Core.Models;
using SantaShift.Core.Rules;
using SantaShift.Game.Services;
using SantaShift.Game.Views.UI;

namespace SantaShift.Game.Views.World;

/// <summary>The player's elf on a break: where it is, how it moves and what it has been drinking. Filled in by the controller each frame.</summary>
public sealed class BreakElf
{
    public Vector3 At;
    public float Yaw;
    public ElfPose Pose;
    public DrinkEffect? Effect;

    /// <summary>0..1, fading out at the end of the effect.</summary>
    public float EffectStrength;
    public bool Mug;
    public bool Steam;
    public string? Line;
    public float LineScale;
}

/// <summary>
/// Draws the courtyard and village on a break: the player, villagers strolling about, snowmen and the snowball range. The
/// hills, houses and sky come from <see cref="OutdoorView"/>.
/// </summary>
public sealed class YardView
{
    private readonly GameContent _content;
    private readonly IAssetLibrary _assets;
    private readonly WorldSpace _world;
    private readonly WorldView _workshop;
    private readonly ElfFigure _player;
    private readonly List<ElfFigure> _villagers = [];
    private readonly Random _random = new();

    public OutdoorView Outdoors => _workshop.Outdoors;

    /// <summary>The villagers on their rounds.</summary>
    public NpcCrew Crew { get; }

    public YardView(GameContent content, IAssetLibrary assets, WorldSpace world, WorldView workshop)
    {
        (_content, _assets, _world, _workshop) = (content, assets, world, workshop);
        _player = new ElfFigure(assets);
        foreach (var e in content.Winter.Yard.Elves) _villagers.Add(new ElfFigure(assets) { Hat = Palette.Hex(e.Hat) });
        var yard = content.Winter.Yard;
        Crew = new NpcCrew(assets, new NpcRounds(yard.Stops, yard.Walkers, yard.Bounds, new YardWalk(yard.Bounds, yard.Colliders, 1), _random.Next(), workshop.Outdoors.Paths.Height));
        workshop.DoorsOpen = 1;
        workshop.DoorsLit = true;
    }

    public void Dress(Color? hat, Color? scarf)
    {
        _player.Hat = hat;
        _player.Worn.RemoveAll(w => w.Model == AssetLibrary.ScarfModel);
        if (scarf is { } c) _player.Worn.Add((AssetLibrary.ScarfModel, c, false));
    }

    // ================================================================ the yard

    /// <summary>The snow the player is working on: tiers stacked at a spot, and the ball being rolled.</summary>
    public sealed record SnowWork(SnowmanBuilder Builder, Vector3? Base, Vector3 Ball);

    public void Draw(BreakElf elf, PlayerProgress progress, SnowWork snow, SnowballRange? range, float aimYaw, float aimPitch, bool aiming, double time, bool hidePlayer = false)
    {
        Raylib.ClearBackground(Palette.Ink);
        Raylib.BeginMode3D(_world.Camera);
        Outdoors.LightUp(WorldView.Weather);
        DrawSnowmen(progress, snow, time);
        if (range != null) DrawRange(range, aimYaw, aimPitch, aiming);
        else DrawIdleTargets(time);
        DrawVillagers(time);
        DrawHollow(progress, elf.At, time);
        if (!hidePlayer) DrawPlayer(_player, elf, time);
        if (Vector3.DistanceSquared(_world.Camera.Position, new Vector3(14, 1, -1)) < 22 * 22)
        {
            _workshop.DrawInsideFromYard();
            _world.Lighting?.Use(Outdoors.Light);
        }
        Outdoors.Draw(WorldView.Weather, time, near: true, shell: true);
        Outdoors.DrawAir(WorldView.Weather, time, indoors: false);
        Rlgl.DisableDepthMask();
        Raylib.BeginBlendMode(BlendMode.Additive);
        DrawEyes(elf.At, time);
        Raylib.EndBlendMode();
        Rlgl.EnableDepthMask();
        DrawSprites(elf, time);
        Raylib.EndMode3D();
    }

    /// <summary>Draws the elf with what it is wearing, holding and suffering from.</summary>
    public void DrawPlayer(ElfFigure figure, BreakElf elf, double time)
    {
        Raylib.DrawCylinder(elf.At + new Vector3(0, 0.035f, 0), 0.32f, 0.32f, 0.01f, 16, Palette.Shadow);
        figure.Worn.RemoveAll(w => w.Model == AssetLibrary.MoustacheModel);
        if (elf.Effect == DrinkEffect.Foam) figure.Worn.Add((AssetLibrary.MoustacheModel, Color.White, true));
        figure.InHand = elf.Mug ? AssetLibrary.MugModel : null;
        figure.Draw(elf.At, elf.Yaw, elf.Pose, Raylib.GetFrameTime());
    }

    public ElfFigure PlayerFigure => _player;

    /// <summary>Steam, rosy cheeks and sparkles round the player's elf: see-through, so after everything solid.</summary>
    public void DrawSprites(BreakElf elf, double time)
    {
        float t = WorldEffects.ReducedMotion ? 0 : (float)time;
        var soft = Outdoors.Soft;
        var camera = _world.Camera;
        float yaw = elf.Yaw * MathF.PI / 180;
        var front = new Vector3(MathF.Sin(yaw), 0, MathF.Cos(yaw));
        var side = new Vector3(front.Z, 0, -front.X);
        Rlgl.DisableDepthMask();
        if (elf.Steam || elf.Effect == DrinkEffect.Warm)
        {
            Raylib.BeginBlendMode(BlendMode.Alpha);
            for (int i = 0; i < 7; i++)
            {
                float u = (t * 0.5f + i / 7f) % 1;
                var at = elf.At + front * 0.2f + new Vector3(0.08f * MathF.Sin(t * 2 + i * 2), 0.95f + u * 0.9f, 0.05f * MathF.Cos(t + i));
                Raylib.DrawBillboard(camera, soft, at, 0.14f + 0.34f * u, new Color(235, 240, 250, (int)(120 * (1 - u) * MathF.Min(1, u * 5))));
            }
            Raylib.EndBlendMode();
        }
        Raylib.BeginBlendMode(BlendMode.Additive);
        if (elf.Effect == DrinkEffect.Warm)
            foreach (int s in new[] { -1, 1 })
                Raylib.DrawBillboard(camera, soft, elf.At + front * 0.2f + side * 0.11f * s + new Vector3(0, 0.69f, 0), 0.17f, new Color(255, 70, 60, (int)(190 * elf.EffectStrength)));
        if (elf.Effect == DrinkEffect.Sparkle)
            for (int i = 0; i < 14; i++)
            {
                float a = i * 2.4f + t * 1.3f, h = 0.15f + (i * 0.37f + t * 0.4f) % 1.35f, r = 0.32f + 0.12f * MathF.Sin(t * 3 + i);
                float blink = MathF.Max(0, MathF.Sin(t * 7 + i * 1.9f));
                Raylib.DrawBillboard(camera, soft, elf.At + new Vector3(MathF.Cos(a) * r, h, MathF.Sin(a) * r), 0.10f + 0.1f * blink,
                    i % 3 == 0 ? new Color(255, 120, 130, (int)(230 * blink * elf.EffectStrength)) : new Color(200, 255, 235, (int)(230 * blink * elf.EffectStrength)));
            }
        Raylib.EndBlendMode();
        Rlgl.EnableDepthMask();
        DrawPuffs();
    }

    // ================================================================ puffs of snow

    private readonly List<(Vector3 At, Vector3 Speed, float Born, float Size)> _puffs = [];

    /// <summary>A burst of snow: a landing, a hit, a faceplant.</summary>
    public void Puff(Vector3 at, int count = 14, float force = 1)
    {
        float now = (float)Raylib.GetTime();
        for (int i = 0; i < count; i++)
        {
            float a = (float)_random.NextDouble() * MathF.Tau, s = (0.5f + (float)_random.NextDouble()) * force;
            _puffs.Add((at, new Vector3(MathF.Cos(a) * s, 1.2f * s + (float)_random.NextDouble(), MathF.Sin(a) * s), now, 0.1f + 0.14f * (float)_random.NextDouble()));
        }
    }

    public void DrawPuffs()
    {
        if (_puffs.Count == 0) return;
        float now = (float)Raylib.GetTime();
        _puffs.RemoveAll(p => now - p.Born > 0.9f);
        Rlgl.DisableDepthMask();
        Raylib.BeginBlendMode(BlendMode.Alpha);
        foreach (var p in _puffs)
        {
            float age = now - p.Born;
            var at = p.At + p.Speed * age - new Vector3(0, 3.2f * age * age, 0);
            Raylib.DrawBillboard(_world.Camera, Outdoors.Soft, at, p.Size * (1 + age * 2), new Color(245, 248, 255, (int)(230 * (1 - age / 0.9f))));
        }
        Raylib.EndBlendMode();
        Rlgl.EnableDepthMask();
    }

    // ================================================================ people and snowmen

    /// <summary>Where villager <paramref name="i"/> is now: standing, or strolling there and back with a pause at each end.</summary>
    private (Vector3 At, float Yaw, bool Walking) Villager(int i, double time)
    {
        var e = _content.Winter.Yard.Elves[i];
        var a = new Vector3((float)e.X, 0, (float)e.Z);
        if (e.ToX is not { } tx || e.ToZ is not { } tz) return (a, (float)e.Yaw, false);
        var b = new Vector3((float)tx, 0, (float)tz);
        float walk = Vector3.Distance(a, b) / 1.5f, rest = 4, cycle = 2 * (walk + rest), t = (float)((time + i * 7.3) % cycle);
        float there = MathF.Atan2(b.X - a.X, b.Z - a.Z) * 180 / MathF.PI;
        if (t < walk) return (Vector3.Lerp(a, b, t / walk), there, true);
        if (t < walk + rest) return (b, there + 70 * MathF.Min(1, t - walk), false);
        t -= walk + rest;
        return t < walk ? (Vector3.Lerp(b, a, t / walk), there + 180, true) : (a, there + 180 + 70 * MathF.Min(1, t - walk), false);
    }

    private bool Present(int i) => _content.Winter.Yard.Elves[i].Needs is not { } needs || Outdoors.Has(needs);

    private void DrawVillagers(double time)
    {
        float dt = Raylib.GetFrameTime();
        for (int i = 0; i < _villagers.Count; i++)
        {
            if (!Present(i)) continue;
            var (at, yaw, walking) = Villager(i, time);
            bool singing = _content.Winter.Yard.Elves[i].Topic == "carols";
            if (singing) at += new Vector3(0, 0.19f + 0.03f * MathF.Abs(MathF.Sin((float)time * 4 + i)), 0);
            else
            {
                at.Y = (float)Outdoors.Paths.Height(at.X, at.Z);
                Raylib.DrawCylinder(at + new Vector3(0, 0.035f, 0), 0.3f, 0.3f, 0.01f, 12, Palette.Shadow);
            }
            _villagers[i].Draw(at, yaw, new ElfPose(walking, ElfActivity.None, 0), dt);
        }
        Crew.Draw(time, dt, Outdoors.Paths.Height);
    }

    /// <summary>Villagers who can be heard muttering: where their bubbles go.</summary>
    public IEnumerable<(string Topic, Vector3 Head)> Talkers(double time)
    {
        for (int i = 0; i < _villagers.Count; i++)
            if (Present(i)) yield return (_content.Winter.Yard.Elves[i].Topic, Villager(i, time).At + new Vector3(0, 1.45f, 0));
        foreach (var npc in Crew.Rounds.All)
            yield return (npc.Hidden ? "" : npc.Spec.Topic, NpcCrew.Head(npc) + new Vector3(0, (float)Outdoors.Paths.Height(npc.X, npc.Z), 0));
    }

    private void Ball(Vector3 foot, float radius)
    {
        if (_assets.TryGetModel("yard_snowball.glb", out var ball)) Raylib.DrawModelEx(ball, foot, Vector3.UnitY, foot.X * 57, new Vector3(radius * 2), Color.White);
        else Raylib.DrawSphere(foot + new Vector3(0, radius, 0), radius, Palette.Snow);
    }

    private void DrawSnowmen(PlayerProgress progress, SnowWork snow, double time)
    {
        var spots = _content.Winter.Yard.SnowmanSpots;
        string[] hats = ["yard_hat_top.glb", "yard_hat_santa.glb", "yard_hat_bucket.glb"];
        foreach (var man in progress.Snowmen)
        {
            if (man.Spot >= spots.Count) continue;
            var foot = new Vector3((float)spots[man.Spot].X, -0.08f, (float)spots[man.Spot].Z);
            float yaw = 180 + 22 * MathF.Sin(man.Spot * 2.1f); // towards the lane
            float y = 0;
            foreach (double r in SnowmanBuilder.TierRadius)
            {
                Ball(foot + new Vector3(0, y, 0), (float)r);
                y += (float)r * 1.62f;
            }
            float head = y - (float)SnowmanBuilder.TierRadius[2] * 0.62f;
            var at = foot + new Vector3(0, head, 0);
            if (_assets.TryGetModel("yard_snowman_face.glb", out var face)) Raylib.DrawModelEx(face, at, Vector3.UnitY, yaw, new Vector3(1.08f), Color.White);
            if (_assets.TryGetModel(hats[man.Hat], out var hat)) Raylib.DrawModelEx(hat, at + new Vector3(0, 0.2f, 0), Vector3.UnitY, yaw, Vector3.One, Color.White);
            if (_assets.TryGetModel(AssetLibrary.ScarfModel, out var scarf) && man.Scarf != "")
                Raylib.DrawModelEx(scarf, at - new Vector3(0, 0.2f + 0.635f * 1.9f, 0), Vector3.UnitY, yaw, new Vector3(1.9f), Palette.Hex(man.Scarf));
        }
        // The one being built, and the ball being rolled.
        if (snow.Base is { } b)
        {
            float y = -0.08f;
            for (int i = 0; i < snow.Builder.Tiers; i++)
            {
                Ball(b + new Vector3(0, y, 0), (float)SnowmanBuilder.TierRadius[i]);
                y += (float)SnowmanBuilder.TierRadius[i] * 1.62f;
            }
        }
        if (!snow.Builder.Rolling) return;
        float radius = (float)snow.Builder.Radius;
        if (_assets.TryGetModel("yard_snowball.glb", out var rolling))
        {
            // It turns as it rolls: the lumps show it.
            Rlgl.PushMatrix();
            Rlgl.Translatef(snow.Ball.X, radius * 0.92f, snow.Ball.Z);
            Rlgl.Rotatef((float)(snow.Builder.Rolled / Math.Max(0.1, radius) * 57.3), snow.Ball.Y == 0 ? 1 : 0.7f, 0, 0.7f);
            Raylib.DrawModelEx(rolling, new Vector3(0, -radius, 0), Vector3.UnitY, 0, new Vector3(radius * 2), Color.White);
            Rlgl.PopMatrix();
        }
    }

    // ================================================================ the hollow

    /// <summary>Set while Mumbleflake is talking: he leans in.</summary>
    public bool YetiTalking { get; set; }

    /// <summary>
    /// Mumbleflake among his wonky toys. He breathes, turns shyly to follow a visitor, and until somebody finds him there is
    /// only a pair of eyes among the trees.
    /// </summary>
    private void DrawHollow(PlayerProgress progress, Vector3 elf, double time)
    {
        var den = _content.Winter.North.Yeti;
        if (den.Name == "") return;
        var at = new Vector3((float)den.At.X, 0, (float)den.At.Z);
        if (Vector3.DistanceSquared(at, _world.Camera.Position) > 45 * 45) return;
        float t = WorldEffects.ReducedMotion ? 0 : (float)time;
        var to = elf - at;
        float look = to.Length() < 11 ? Math.Clamp(PlayerTurn(MathF.Atan2(to.X, to.Z) * 57.3f, (float)den.Yaw), -50, 50) : 12 * MathF.Sin(t * 0.3f);
        _yetiYaw += PlayerTurn((float)den.Yaw + look, _yetiYaw) * Math.Min(1, Raylib.GetFrameTime() * 2.5f);
        float breath = 1 + 0.014f * MathF.Sin(t * 1.4f);
        Raylib.DrawCylinder(at + new Vector3(0, 0.02f, 0), 0.95f, 0.95f, 0.01f, 18, Palette.Shadow);
        if (_assets.TryGetModel("yeti.glb", out var yeti))
            Raylib.DrawModelEx(yeti, at + new Vector3(0, YetiTalking ? 0.02f * MathF.Abs(MathF.Sin(t * 7)) : 0, 0), Vector3.UnitY, _yetiYaw + 1.5f * MathF.Sin(t * 0.8f), new Vector3(breath, 2 - breath, breath), Color.White);
        int toys = Math.Min(den.ToySpots.Count, den.ToysAtFirst + progress.Count("botched"));
        string[] kinds = ["toy_bear_botched.glb", "toy_train_botched.glb", "toy_robot_botched.glb", "toy_boat_botched.glb"];
        for (int i = 0; i < toys; i++)
        {
            var s = den.ToySpots[i];
            float hop = MathF.Max(0, MathF.Sin(t * 1.3f + i * 2.1f) - 0.93f) * 1.3f; // now and then one of them seems to move
            if (_assets.TryGetModel(kinds[i % kinds.Length], out var toy))
                Raylib.DrawModelEx(toy, new Vector3((float)s[0], 0.02f + hop, (float)s[1]), Vector3.UnitY, (float)s[2], new Vector3(1.05f), Color.White);
        }
    }

    private float _yetiYaw;

    private static float PlayerTurn(float to, float from)
    {
        float d = (to - from) % 360;
        return d > 180 ? d - 360 : d < -180 ? d + 360 : d;
    }

    /// <summary>Two pale eyes, blinking, for a passer-by who hasn't met him yet.</summary>
    private void DrawEyes(Vector3 elf, double time)
    {
        var den = _content.Winter.North.Yeti;
        if (den.Name == "" || Outdoors.Has("met:yeti")) return;
        var at = new Vector3((float)den.At.X, 2.08f, (float)den.At.Z + 0.6f);
        float d = Vector3.Distance(at, elf);
        if (d is < 5 or > 24 || time % 4.7 < 0.18) return;
        float fade = Math.Clamp((d - 5) / 3, 0, 1);
        var right = Vector3.Normalize(Vector3.Cross(_world.Camera.Target - _world.Camera.Position, Vector3.UnitY));
        foreach (int s in new[] { -1, 1 }) Raylib.DrawBillboard(_world.Camera, Outdoors.Soft, at + right * s * 0.16f, 0.24f, new Color(190, 235, 255, (int)(235 * fade)));
    }

    // ================================================================ the snowball range

    private (Vector3 Origin, Vector3 Right, Vector3 Forward) RangeAxes()
    {
        var r = _content.Winter.Range;
        float yaw = (float)r.Yaw * MathF.PI / 180;
        var forward = new Vector3(MathF.Sin(yaw), 0, MathF.Cos(yaw));
        return (new Vector3((float)r.X, 0, (float)r.Z), new Vector3(-forward.Z, 0, forward.X), forward);
    }

    /// <summary>A point given in the range's own metres (right, up, downrange), in the world.</summary>
    public Vector3 FromRange(double x, double y, double z)
    {
        var (o, right, forward) = RangeAxes();
        return o + right * (float)x + forward * (float)z + new Vector3(0, (float)y, 0);
    }

    private void DrawTarget(RangeTarget t, double x, double down)
    {
        if (!_assets.TryGetModel(t.Kind == "deer" ? "yard_target_deer.glb" : "yard_target_elf.glb", out var model)) return;
        var at = FromRange(x, 0, t.Out);
        float yaw = (float)_content.Winter.Range.Yaw + 180;
        Rlgl.PushMatrix();
        Rlgl.Translatef(at.X, at.Y, at.Z);
        Rlgl.Rotatef(yaw, 0, 1, 0);
        Rlgl.Rotatef((float)(-86 * down), 1, 0, 0); // a hit knocks it flat on its back
        Raylib.DrawModel(model, Vector3.Zero, 1.1f, Color.White);
        Rlgl.PopMatrix();
    }

    private void DrawIdleTargets(double time)
    {
        foreach (var t in _content.Winter.Range.Targets)
            DrawTarget(t, t.Side + t.Swing * Math.Sin(((WorldEffects.ReducedMotion ? 0 : time * 0.4) / t.Period + t.Phase) * Math.Tau), 0);
    }

    private void DrawRange(SnowballRange range, float yaw, float pitch, bool aiming)
    {
        for (int i = 0; i < range.Data.Targets.Count; i++)
        {
            var (x, _, down) = range.TargetAt(i);
            DrawTarget(range.Data.Targets[i], x, down);
        }
        foreach (var b in range.Balls) Ball(FromRange(b.X, b.Y - 0.1, b.Z), 0.1f);
        if (!aiming) return;
        int n = 0;
        foreach (var (x, y, z) in range.Arc(yaw, pitch))
            if (n++ % 2 == 0) Raylib.DrawSphereEx(FromRange(x, y, z), 0.035f + n * 0.0012f, 5, 6, n % 4 == 1 ? Palette.Gold : Palette.Snow);
    }

    // ================================================================ labels

    public void DrawLabels(UiCanvas ui, IEnumerable<YardSpot> spots, YardSpot? near, Vector3 elf)
    {
        foreach (var s in spots)
        {
            var at = new Vector3((float)s.X, (float)s.LabelHeight, (float)s.Z);
            float d = Vector3.Distance(elf, at);
            if (!_world.InFront(at) || d > 24) continue;
            var p = _world.ToUi(at);
            float size = Math.Clamp(15f - d * 0.25f, 11, 14);
            float w = ui.MeasureText(s.Label, size) + 14;
            bool on = s == near;
            ui.FillRounded(p.X - w / 2, p.Y - size - 7, w, size + 7, on ? Palette.Gold : Palette.WithAlpha(Palette.Ink, (byte)Math.Clamp(230 - d * 7, 60, 210)), 0.5f);
            ui.Text(s.Label, p.X, p.Y - size - 4, size, on ? Palette.Ink : Palette.Snow, Align.Center);
        }
    }

    /// <summary>The 24 little doors of the calendar: their numbers, gold when one can be opened, green once it has been.</summary>
    public void DrawAdventNumbers(UiCanvas ui, PlayerProgress progress, Vector3 elf)
    {
        if (_content.Winter.Yard.Props.FirstOrDefault(p => p.Model == "yard_advent") is not { } board) return;
        var foot = new Vector3((float)board.X, 0, (float)board.Z);
        if (Vector3.Distance(foot, elf) > 9 || _world.Camera.Position.Z < foot.Z) return;
        float size = Math.Clamp(62 / Vector3.Distance(_world.Camera.Position, foot), 7, 20);
        foreach (var door in _content.Winter.Advent)
        {
            // A shuffled order on the board, like a real one, but the same every time.
            int cell = (door.Day * 7 + 3) % 24;
            var at = foot + new Vector3(-1.05f + cell % 6 * 0.42f, 0.70f + (3 - cell / 6) * 0.43f, 0.12f);
            if (!_world.InFront(at)) continue;
            var p = _world.ToUi(at);
            bool open = progress.AdventOpened.Contains(door.Day), ready = progress.AdventReady(door);
            if (ready) ui.Circle(p.X, p.Y, size * 0.95f, Palette.Gold);
            ui.Text(open ? "*" : door.Day.ToString(), p.X, p.Y - size / 2, size, open ? Palette.Pine : Palette.Ink, Align.Center);
        }
    }
}
