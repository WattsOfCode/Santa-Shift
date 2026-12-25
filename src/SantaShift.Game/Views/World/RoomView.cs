using System.Numerics;
using Raylib_cs;
using SantaShift.Core.Content;
using SantaShift.Core.Models;
using SantaShift.Core.Rules;
using SantaShift.Game.Services;
using SantaShift.Game.Views.UI;

namespace SantaShift.Game.Views.World;

/// <summary>
/// Santa's great room and the Reindeer Quarters, from inside: the room, who lives there, and the light. (The tavern, with its
/// crowd, has a view of its own.)
/// </summary>
public sealed class RoomView
{
    private readonly GameContent _content;
    private readonly IAssetLibrary _assets;
    private readonly WorldSpace _world;
    private readonly YardView _yard;
    private readonly LightScene _hall, _barn;
    private readonly CookieView _cookies;
    private readonly ClausView _claus;

    /// <summary>Who is about in Santa's house (Mrs Claus among them) and in the barn.</summary>
    public NpcCrew HallCrew { get; }
    public NpcCrew BarnCrew { get; }
    public Walker Mrs { get; }

    /// <summary>When each reindeer last got a carrot (seconds), for the hop.</summary>
    private readonly Dictionary<string, double> _hops = new();

    public RoomView(GameContent content, IAssetLibrary assets, WorldSpace world, YardView yard)
    {
        (_content, _assets, _world, _yard) = (content, assets, world, yard);
        _cookies = new CookieView(world);
        _claus = new ClausView(assets);
        NpcCrew Crew(InteriorLayout room) => new(assets, new NpcRounds(room.Stops, room.Walkers, room.Bounds, new YardWalk(room.Bounds, room.Colliders, 1), Environment.TickCount));
        (HallCrew, BarnCrew) = (Crew(content.Winter.North.Santa), Crew(content.Winter.North.Quarters));
        Mrs = HallCrew.Rounds.All.First(n => n.Spec.Id == "mrs");
        LightScene Scene(InteriorLayout room, float[] sky, float[] ground, float fog) => new()
        {
            Lights = room.Lights, AmbientSky = sky, AmbientGround = ground, Direction = new Vector3(0.3f, -1, 0.35f), DirectionalColor = [0.08f, 0.065f, 0.055f],
            FogColor = [0.08f, 0.045f, 0.025f], FogDensity = fog, Fill = 0.35f,
        };
        _hall = Scene(content.Winter.North.Santa, [0.18f, 0.14f, 0.13f], [0.24f, 0.15f, 0.09f], 0.010f);
        _barn = Scene(content.Winter.North.Quarters, [0.17f, 0.14f, 0.12f], [0.22f, 0.15f, 0.09f], 0.012f);
    }

    public void Hop(string deer) => _hops[deer] = Raylib.GetTime();

    private void Put(string model, Vector3 at, float yaw, float scale = 1, Color? tint = null)
    {
        if (_assets.TryGetModel(model, out var m)) Direct.DrawModelEx(m, at, Vector3.UnitY, yaw, new Vector3(scale), tint ?? Color.White);
    }

    /// <param name="leaveOut">A prop drawn by the caller, because it moves.</param>
    private void Shell(InteriorLayout room, LightScene light, string leaveOut = "")
    {
        Raylib.ClearBackground(Palette.Ink);
        Raylib.BeginMode3D(_world.Camera);
        _world.Lighting?.Use(light);
        Put(AssetLibrary.PropFile(room.Room), Vector3.Zero, 0);
        foreach (var p in room.Props) if (p.Model != leaveOut) Put(AssetLibrary.PropFile(p.Model), new Vector3((float)p.X, (float)p.Y, (float)p.Z), (float)p.Yaw, (float)p.Scale);
    }

    // ================================================================ Santa's house

    /// <param name="talking">Who is speaking ("santa", "mrs" or null): they lean into it.</param>
    /// <param name="present">There is a present under the tree with the player's name on it.</param>
    public void DrawHall(BreakElf elf, double time, string? talking, bool present, CookieGame? baking, float bakingSince)
    {
        var home = _content.Winter.North.Santa;
        float t = WorldEffects.ReducedMotion ? 0 : (float)time;
        Shell(home, _hall, "furn_rocking_horse");

        var chair = new Vector3((float)home.SantaAt.X, 0, (float)home.SantaAt.Z);
        float dt = Raylib.GetFrameTime();
        _claus.DrawSanta(chair, (float)home.SantaYaw, talking == "santa", elf.At, dt, t);
        _claus.DrawMrs(Mrs, talking == "mrs", elf.At, new Vector3((float)home.TrayAt.X, 0.975f, (float)home.TrayAt.Z), dt, t);
        HallCrew.Draw(t, dt, skip: "mrs");
        // The rocking horse rocks when somebody is on it.
        if (home.Props.Find(p => p.Model == "furn_rocking_horse") is { } horse && _assets.TryGetModel("furn_rocking_horse.glb", out var rocker))
        {
            bool ridden = HallCrew.Rounds.All.Any(n => n.Doing == "ride");
            Rlgl.PushMatrix();
            Rlgl.Translatef((float)horse.X, 0, (float)horse.Z);
            Rlgl.Rotatef((float)horse.Yaw, 0, 1, 0);
            Rlgl.Rotatef(ridden ? 7 * MathF.Sin(t * 3.4f) : 0, 1, 0, 0);
            Direct.DrawModel(rocker, Vector3.Zero, (float)horse.Scale, Color.White);
            Rlgl.PopMatrix();
        }

        // The train round the tree, pulling two trucks.
        var tree = new Vector3((float)home.TreeAt.X, 0.05f, (float)home.TreeAt.Z);
        foreach (var (model, back) in new[] { ("toy_train.glb", 0f), ("toy_train_carriage.glb", 0.30f), ("toy_train_carriage.glb", 0.50f) })
        {
            float a = t * 0.55f - back;
            Put(model, tree + new Vector3(MathF.Cos(a) * 1.7f, 0, -MathF.Sin(a) * 1.7f), a * 57.3f + 180, 0.95f);
        }
        if (present)
        {
            var at = new Vector3(-2.9f, 0.04f * MathF.Abs(MathF.Sin(t * 2)), 0.05f);
            Put("yard_token.glb", at, t * 20, 1.7f);
        }

        StarLanterns(t, HallStars, 3.75f, 1.15f);

        if (baking != null) _cookies.Draw(baking, t, bakingSince);
        else _yard.DrawPlayer(_yard.PlayerFigure, elf, time);

        Rlgl.DisableDepthMask();
        Raylib.BeginBlendMode(BlendMode.Additive);
        float fire = 0.88f + 0.12f * MathF.Sin(t * 11) * MathF.Sin(t * 7.3f);
        Glow(new Vector3(0, 0.9f, -4.6f), 3.6f * fire, new Color(255, 130, 50, 120));
        for (int i = 0; i < 14; i++)
        {
            float u = (t * 0.45f + i / 14f) % 1;
            Glow(new Vector3(0.7f * MathF.Sin(i * 3 + t), 0.5f + u * 1.7f, -4.5f), 0.06f, new Color(255, 190, 90, (int)(255 * (1 - u))));
        }
        for (int i = 0; i < 10; i++) // the chandelier's candles
        {
            float a = i * MathF.Tau / 10;
            Glow(new Vector3(MathF.Cos(a) * 0.95f, 5.98f, -0.4f - MathF.Sin(a) * 0.95f), 0.42f, new Color(255, 200, 110, 130));
        }
        Glow(tree + new Vector3(0, 5.3f, 0), 1.5f + 0.15f * MathF.Sin(t * 2), new Color(255, 214, 120, 150));
        for (int i = 0; i < 44; i++) // the tree twinkles
        {
            float u = i / 44f, y = 0.6f + u * 4.5f, r = 1.72f * (1 - (y - 0.55f) / 5.05f), a = u * MathF.Tau * 7;
            float blink = 0.5f + 0.5f * MathF.Sin(t * 2.3f + i * 2.4f);
            Color c = (i % 4) switch { 0 => new(255, 210, 110, 0), 1 => new(255, 80, 70, 0), 2 => new(100, 150, 255, 0), _ => new(90, 240, 130, 0) };
            Glow(tree + new Vector3(MathF.Cos(a) * r, y, -MathF.Sin(a) * r), 0.3f, Palette.WithAlpha(c, (byte)(60 + 120 * blink)));
        }
        if (present) Glow(new Vector3(-2.9f, 0.4f, 0.05f), 1.5f + 0.2f * MathF.Sin(t * 3), new Color(255, 220, 130, 120));
        LanternGlow(t, HallStars, 3.75f, 1.15f);
        Snowfall(t, 2.9f, 5.6f, 6.2f, 2.3f);
        Stardust(t, u => // a ribbon of stardust winds up the tree, and round the star on top
        {
            float a = u * MathF.Tau * 4, r = 2.15f * (1 - u) + 0.25f;
            return tree + new Vector3(MathF.Cos(a) * r, 0.5f + 5.1f * u, -MathF.Sin(a) * r);
        }, 0.045f);
        for (int i = 0; i < 12; i++) // the rose window throws its colours into the room
        {
            float a = i * MathF.Tau / 12 + 0.26f;
            Glow(new Vector3(MathF.Cos(a) * 0.95f, 5.55f + MathF.Sin(a) * 0.95f, 6.15f), 0.75f, Palette.WithAlpha(Fairy(i), (byte)(38 + 14 * MathF.Sin(t * 0.8f + i))));
        }
        Motes(t, 8, 5.5f, 5.5f);
        Finish(elf, time);
    }

    private static float PlayerTurn(float to, float from)
    {
        float d = (to - from) % 360;
        return d > 180 ? d - 360 : d < -180 ? d + 360 : d;
    }

    // ================================================================ the Reindeer Quarters

    public void DrawQuarters(BreakElf elf, double time)
    {
        var barn = _content.Winter.North.Quarters;
        float t = WorldEffects.ReducedMotion ? 0 : (float)time;
        Shell(barn, _barn);
        for (int i = 0; i < barn.Team.Count; i++)
        {
            var d = barn.Team[i];
            double since = time - _hops.GetValueOrDefault(d.Name, -99);
            float hop = since < 1.1 ? 0.28f * MathF.Abs(MathF.Sin((float)since * 8.6f)) * (1.1f - (float)since) : 0;
            // Each shifts its weight in its own time, and looks round at a visitor.
            var at = new Vector3((float)d.X + 0.05f * MathF.Sin(t * 0.5f + i * 2), hop, (float)d.Z);
            var to = elf.At - at;
            float look = to.Length() < 3.2f ? Math.Clamp(PlayerTurn(MathF.Atan2(to.X, to.Z) * 57.3f, (float)d.Yaw), -28, 28) : 9 * MathF.Sin(t * 0.33f + i * 1.7f);
            Rlgl.PushMatrix();
            Rlgl.Translatef(at.X, at.Y, at.Z);
            Rlgl.Rotatef((float)d.Yaw + look, 0, 1, 0);
            Rlgl.Rotatef(since < 1.1 ? -6 * MathF.Sin((float)since * 8.6f) : 1.2f * MathF.Sin(t * 0.9f + i), 1, 0, 0);
            if (_assets.TryGetModel("yard_reindeer.glb", out var deer)) Direct.DrawModel(deer, Vector3.Zero, (float)d.Size, Palette.Hex(d.Coat));
            Rlgl.PopMatrix();
        }
        StarLanterns(t, BarnStars, 3.05f, 0.35f);
        BarnCrew.Draw(t, Raylib.GetFrameTime());
        _yard.DrawPlayer(_yard.PlayerFigure, elf, time);

        Rlgl.DisableDepthMask();
        Raylib.BeginBlendMode(BlendMode.Additive);
        Aurora(t);
        Glow(new Vector3(8.2f, 5.45f, -0.3f), 2.9f, new Color(255, 236, 180, 90)); // the moon
        Glow(new Vector3(-8.2f, 5.5f, 0), 2.4f + 0.2f * MathF.Sin(t * 1.3f), new Color(255, 214, 120, 110));
        LanternGlow(t, BarnStars, 3.05f, 0.35f);
        Stardust(t, u => // stardust gallops round and round the aisle, over everybody's heads
        {
            float a = u * MathF.Tau;
            return new Vector3(7.2f * MathF.Cos(a), 2.95f + 0.3f * MathF.Sin(a * 9), 1.45f * MathF.Sin(a));
        }, 0.04f);
        Snowfall(t, 7.8f, 1.9f, 5.2f, 1.9f);
        foreach (var l in barn.Lights.Where(l => l.Name.StartsWith("lantern"))) Glow(new Vector3((float)l.X, 3.25f, (float)l.Z), 1.3f, new Color(255, 195, 105, 120));
        foreach (var d in barn.Team.Where(d => d.Lit)) AntlerLights(new Vector3((float)d.X, 0, (float)d.Z), (float)d.Yaw, (float)d.Size, t);
        Motes(t, 7.5f, 4, 3.2f);
        Finish(elf, time);
    }

    /// <summary>Fairy lights tangled in a pair of antlers, for a reindeer standing at a point.</summary>
    private void AntlerLights(Vector3 at, float yaw, float size, float t)
    {
        float a = yaw * MathF.PI / 180;
        var forward = new Vector3(MathF.Sin(a), 0, MathF.Cos(a));
        var side = new Vector3(forward.Z, 0, -forward.X);
        for (int i = 0; i < 14; i++)
        {
            float u = i / 13f, s = i % 2 == 0 ? 1 : -1;
            var p = at + (forward * (0.66f - 0.06f * u) + side * s * (0.06f + 0.17f * u) + new Vector3(0, 1.3f + 0.48f * u, 0)) * size;
            float blink = 0.55f + 0.45f * MathF.Sin(t * 4 + i * 1.9f);
            Color c = (i % 4) switch { 0 => new(255, 210, 110, 0), 1 => new(255, 90, 80, 0), 2 => new(110, 160, 255, 0), _ => new(100, 240, 140, 0) };
            Glow(p, 0.2f, Palette.WithAlpha(c, (byte)(230 * blink)));
        }
    }

    /// <summary>Hearts over each stall: how well the player knows its reindeer.</summary>
    public void DrawHearts(UiCanvas ui, PlayerProgress progress, Vector3 elf)
    {
        foreach (var d in _content.Winter.North.Quarters.Team)
        {
            var at = new Vector3((float)d.X, 2.02f, (float)d.Z * 0.6f);
            if (!_world.InFront(at) || Vector3.Distance(at, elf) > 5.5f) continue;
            var p = _world.ToUi(at);
            int hearts = progress.Hearts(d.Name);
            if (hearts == 0) continue;
            for (int i = 0; i < DeerQuarters.MaxHearts; i++) Heart(ui, p.X + (i - 2) * 15, p.Y, 5.5f, i < hearts ? Palette.Hex("#E0506A") : Palette.WithAlpha(Palette.Ink, 150));
        }
    }

    public static void Heart(UiCanvas ui, float cx, float cy, float r, Color c)
    {
        ui.Circle(cx - r * 0.5f, cy - r * 0.35f, r * 0.62f, c);
        ui.Circle(cx + r * 0.5f, cy - r * 0.35f, r * 0.62f, c);
        ui.Triangle(new(cx - r * 1.05f, cy - r * 0.08f), new(cx + r * 1.05f, cy - r * 0.08f), new(cx, cy + r * 1.15f), c);
    }

    // ================================================================ shared

    private void Glow(Vector3 at, float size, Color c) => Raylib.DrawBillboard(_world.Camera, _yard.Outdoors.Soft, at, size, c);

    // Where the star lanterns float (x, z): over the open floor, clear of the tree, the chandelier and the lamps.
    private static readonly Vector2[] HallStars = [new(1.9f, 3.9f), new(-1.2f, -2.7f), new(1.7f, -2.5f), new(2.2f, 0.9f), new(-2.1f, -0.7f), new(0.2f, 1.3f), new(0.7f, 5.2f)];
    private static readonly Vector2[] BarnStars = [new(-7.2f, 0.9f), new(-3.6f, -0.9f), new(-1.4f, 1.1f), new(1.5f, -1.1f), new(3.7f, 0.9f), new(7.1f, -0.9f)];

    private static Color Fairy(int i) => (i % 4) switch { 0 => new(255, 210, 110, 0), 1 => new(255, 90, 80, 0), 2 => new(110, 160, 255, 0), _ => new(100, 240, 140, 0) };

    /// <summary>A star lantern's place: it drifts and bobs on its own slow round.</summary>
    private static Vector3 Lantern(float t, Vector2[] at, int i, float height, float spread) =>
        new(at[i].X + 0.25f * MathF.Sin(t * 0.23f + i * 1.9f), height + spread * ((i * 0.618f) % 1) + 0.12f * MathF.Sin(t * 0.7f + i * 2.3f), at[i].Y + 0.25f * MathF.Cos(t * 0.19f + i));

    private void StarLanterns(float t, Vector2[] at, float height, float spread)
    {
        for (int i = 0; i < at.Length; i++) Put("deco_star.glb", Lantern(t, at, i, height, spread), t * 22 + i * 50, 0.9f + 0.25f * (i % 3));
    }

    private void LanternGlow(float t, Vector2[] at, float height, float spread)
    {
        for (int i = 0; i < at.Length; i++) Glow(Lantern(t, at, i, height, spread), 1.25f + 0.1f * MathF.Sin(t * 1.4f + i), new Color(255, 205, 110, 110));
    }

    /// <summary>Snow that falls indoors and is gone before it reaches anybody's hat.</summary>
    private void Snowfall(float t, float w, float d, float from, float to)
    {
        for (int i = 0; i < 70; i++)
        {
            float u = (i * 0.618f + t * (0.05f + 0.02f * (i % 3))) % 1;
            float fade = Math.Min(1, Math.Min(u * 8, (1 - u) * 2.5f));
            Glow(new Vector3(w * MathF.Sin(i * 12.9f) + 0.25f * MathF.Sin(t * 0.5f + i), from + (to - from) * u, d * MathF.Sin(i * 7.7f + 1)), 0.05f + 0.02f * (i % 3), new Color(215, 232, 255, (int)(190 * fade)));
        }
    }

    /// <summary>A comet of gold dust that runs along a path (0 to 1), its tail thinning out behind it.</summary>
    private void Stardust(float t, Func<float, Vector3> path, float speed)
    {
        float head = t * speed % 1;
        for (int i = 0; i < 60; i++)
        {
            float u = head - i * 0.0042f;
            if (u < 0) u += 1;
            float left = 1 - i / 60f, off = 0.10f * (1 - left);
            var p = path(u) + new Vector3(off * MathF.Sin(i * 4.1f), off * MathF.Sin(i * 2.7f) - 0.12f * (1 - left), off * MathF.Cos(i * 3.3f));
            Glow(p, i == 0 ? 0.55f : 0.05f + 0.13f * left * (0.6f + 0.4f * MathF.Sin(i * 1.7f + t * 3)), new Color(255, 218, 130, (int)(220 * left)));
        }
    }

    /// <summary>Northern lights, slow and soft, under the barn's painted sky.</summary>
    private void Aurora(float t)
    {
        for (int band = 0; band < 3; band++)
            for (int i = 0; i < 16; i++)
            {
                float x = -8 + i * 16 / 15f;
                float z = (band - 1) * 1.5f + 0.7f * MathF.Sin(x * 0.55f + t * 0.16f + band * 2);
                float strength = 0.6f + 0.4f * MathF.Sin(x * 0.8f - t * 0.25f + band * 1.7f);
                Color c = band switch { 0 => new(70, 235, 160, 0), 1 => new(80, 200, 235, 0), _ => new(165, 110, 240, 0) };
                Glow(new Vector3(x, 5.35f - 0.25f * MathF.Abs(z) + 0.15f * MathF.Sin(x + t * 0.3f), z), 2.1f, Palette.WithAlpha(c, (byte)(46 * strength)));
            }
    }

    private void Motes(float t, float w, float d, float h)
    {
        for (int i = 0; i < 34; i++)
            Glow(new Vector3(w * MathF.Sin(i * 12.9f) + 0.2f * MathF.Sin(t * 0.3f + i), 0.4f + (i * 0.37f + t * 0.03f) % h, d * MathF.Sin(i * 7.7f + 1)), 0.035f, new Color(255, 215, 160, 70));
    }

    private void Finish(BreakElf elf, double time)
    {
        Raylib.EndBlendMode();
        Rlgl.EnableDepthMask();
        _yard.DrawSprites(elf, time);
        Raylib.EndMode3D();
    }
}

/// <summary>The cookies on Mrs Claus's table: rolled dough, cutters, the tray going golden, and the icing.</summary>
public sealed class CookieView
{
    private readonly WorldSpace _world;
    private readonly Dictionary<string, Model> _shapes = new();
    private readonly Model _disc, _board;

    /// <summary>The icing colours, on part keys 1 to 4.</summary>
    public static readonly (string Name, Color Colour)[] Icing =
        [("Red", Palette.Hex("#D8323E")), ("Green", Palette.Hex("#2E9A5A")), ("White", Palette.Hex("#FBF6EA")), ("Gold", Palette.Hex("#F0BE4E"))];

    // The middle of the work board on the table (santa_hall.glb), and how far apart the cookies lie.
    private static readonly Vector3 Table = new(6.42f, 1.03f, -1.6f);
    private const float Gap = 0.33f;

    /// <summary>The camera for baking: over the player's shoulder, looking down at the board.</summary>
    public static (Vector3 Eye, Vector3 Look) CameraSpot => (Table + new Vector3(-1.15f, 1.28f, 0), Table + new Vector3(0.10f, 0, 0));

    public CookieView(WorldSpace world)
    {
        _world = world;
        foreach (var name in CookieGame.Shapes)
        {
            var b = new MeshBuilder();
            foreach (var part in Outline(name)) Extrude(b, part, 0.032f);
            _shapes[name] = Lit(b);
        }
        var disc = new MeshBuilder();
        Extrude(disc, Enumerable.Range(0, 14).Select(i => new Vector2(MathF.Cos(i * MathF.Tau / 14), MathF.Sin(i * MathF.Tau / 14))).ToList(), 1);
        _disc = Lit(disc);
        var board = new MeshBuilder();
        Extrude(board, [new(-1, -1), new(1, -1), new(1, 1), new(-1, 1)], 1);
        _board = Lit(board);
    }

    private Model Lit(MeshBuilder b)
    {
        var model = b.Build();
        _world.Lighting?.Apply(model);
        return model;
    }

    /// <summary>A cookie's shape as one or more simple outlines about 0.26 across: x to the right, y away from the player.</summary>
    private static List<List<Vector2>> Outline(string shape)
    {
        static List<Vector2> Oval(float x, float y, float rx, float ry, int n = 12) =>
            Enumerable.Range(0, n).Select(i => new Vector2(x + MathF.Cos(i * MathF.Tau / n) * rx, y + MathF.Sin(i * MathF.Tau / n) * ry)).ToList();
        switch (shape)
        {
            case "star":
                return [Enumerable.Range(0, 10).Select(i => { float a = MathF.PI / 2 + i * MathF.PI / 5, r = i % 2 == 0 ? 0.145f : 0.072f; return new Vector2(MathF.Cos(a) * r, MathF.Sin(a) * r); }).ToList()];
            case "heart":
                return [Enumerable.Range(0, 24).Select(i => { float a = i * MathF.Tau / 24, s = MathF.Sin(a); return new Vector2(0.0082f * 16 * s * s * s, 0.0082f * (13 * MathF.Cos(a) - 5 * MathF.Cos(2 * a) - 2 * MathF.Cos(3 * a) - MathF.Cos(4 * a)) + 0.015f); }).ToList()];
            case "bell":
                return [[new(-0.13f, -0.08f), new(0.13f, -0.08f), new(0.10f, -0.03f), new(0.085f, 0.05f), new(0.05f, 0.11f), new(0, 0.13f), new(-0.05f, 0.11f), new(-0.085f, 0.05f), new(-0.10f, -0.03f)], Oval(0, -0.09f, 0.035f, 0.035f)];
            case "tree":
                return [[new(-0.125f, -0.08f), new(0.125f, -0.08f), new(0, 0.04f)], [new(-0.10f, -0.01f), new(0.10f, -0.01f), new(0, 0.10f)], [new(-0.07f, 0.055f), new(0.07f, 0.055f), new(0, 0.15f)], [new(-0.025f, -0.12f), new(0.025f, -0.12f), new(0.025f, -0.07f), new(-0.025f, -0.07f)]];
            default: // a gingerbread elf, ears and all
                return [Oval(0, 0.075f, 0.055f, 0.052f), Oval(0, -0.02f, 0.055f, 0.07f), Oval(-0.075f, 0.005f, 0.05f, 0.024f), Oval(0.075f, 0.005f, 0.05f, 0.024f), Oval(-0.04f, -0.095f, 0.028f, 0.045f), Oval(0.04f, -0.095f, 0.028f, 0.045f),
                    [new(-0.05f, 0.08f), new(-0.115f, 0.10f), new(-0.045f, 0.10f)], [new(0.05f, 0.08f), new(0.045f, 0.10f), new(0.115f, 0.10f)], [new(-0.055f, 0.105f), new(0.055f, 0.105f), new(0.02f, 0.175f)]];
        }
    }

    /// <summary>Raises an outline into a flat biscuit: a top and sides. Outline x is world z, outline y is world x.</summary>
    private static void Extrude(MeshBuilder b, List<Vector2> outline, float height)
    {
        var mid = new Vector2(outline.Average(p => p.X), outline.Average(p => p.Y));
        Vector3 V(Vector2 p, float y) => new(p.Y, y, p.X);
        void Up(Vector3 a, Vector3 c, Vector3 d)
        {
            if (Vector3.Cross(c - a, d - a).Y < 0) (c, d) = (d, c);
            b.Triangle(a, c, d, Color.White);
        }
        for (int i = 0; i < outline.Count; i++)
        {
            Vector2 p = outline[i], q = outline[(i + 1) % outline.Count];
            Up(V(mid, height), V(p, height), V(q, height));
            var (a, c, d, e) = (V(p, 0), V(q, 0), V(q, height), V(p, height));
            var outwards = V((p + q) / 2 - mid, 0);
            var side = Color.White;
            if (Vector3.Dot(Vector3.Cross(c - a, d - a), outwards) < 0) (a, c, d, e) = (c, a, e, d);
            b.Quad(a, c, d, e, side);
        }
    }

    private static Color Mix(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0, 1);
        return new((byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t), (byte)255);
    }

    /// <summary>Dough, then gold, then toast, then charcoal.</summary>
    private static Color Crust(double heat)
    {
        Color dough = Palette.Hex("#F0DDB4"), gold = Palette.Hex("#D9A04E"), brown = Palette.Hex("#8A5128"), burnt = Palette.Hex("#2E1C14");
        float h = (float)heat;
        return h < 0.75f ? Mix(dough, gold, h / 0.75f) : h < 0.92f ? Mix(gold, brown, (h - 0.75f) / 0.3f) : Mix(brown, burnt, (h - 0.92f) / 0.08f);
    }

    public void Draw(CookieGame game, float time, float since)
    {
        void Part(Model m, Vector3 at, Vector3 scale, Color c, float turn = 0) => Direct.DrawModelEx(m, at, Vector3.UnitY, turn, scale, c);
        // The board, dusted with flour.
        Part(_board, Table - new Vector3(0, 0.05f, 0), new Vector3(0.52f, 0.05f, 0.98f), Palette.Hex("#A8794E"));
        for (int i = 0; i < 9; i++)
            Part(_disc, Table + new Vector3(0.40f * MathF.Sin(i * 5.1f), 0.0005f + i * 0.0002f, 0.85f * MathF.Sin(i * 2.7f)), new Vector3(0.10f, 0.0006f, 0.07f + 0.03f * (i % 3)), Palette.Hex("#D9CBB2"));

        Vector3 Slot(int i) => Table + new Vector3(0, 0.012f, (i - 2) * Gap);
        bool baked = game.Phase is CookiePhase.Ice or CookiePhase.Done;
        if (game.Phase == CookiePhase.Cut)
        {
            Part(_disc, Table + new Vector3(0, 0, 0), new Vector3(0.33f, 0.02f, 0.93f), Palette.Hex("#EBD6A8"));
            for (int i = 0; i < game.Current; i++) // cut ones, as crooked as they were cut
                Part(_shapes[CookieGame.Shapes[game.Order[i]]], Slot(i) + new Vector3(0, 0.004f, (float)game.CutOffset[i] * 0.05f), Vector3.One, Palette.Hex("#F6E8C6"), (float)game.CutOffset[i] * 28);
            // The mark on the dough, and the cutter gliding over it.
            if (game.Current < CookieGame.Cookies)
            {
                var shape = _shapes[CookieGame.Shapes[game.Order[game.Current]]];
                Part(shape, Slot(game.Current) + new Vector3(0, -0.018f, 0), new Vector3(1.05f, 1, 1.05f), Palette.Hex("#C9A668"));
                Part(shape, Slot(game.Current) + new Vector3(0, 0.12f + 0.01f * MathF.Sin(time * 6), (float)game.Cutter * 0.27f), new Vector3(1.02f, 1.7f, 1.02f), Palette.Hex("#C9D2DC"));
            }
            // A rolling pin put by.
            Raylib.DrawCylinderEx(Table + new Vector3(0.42f, 0.05f, -0.5f), Table + new Vector3(0.42f, 0.05f, 0.45f), 0.05f, 0.05f, 12, Palette.Hex("#8C5A34"));
            foreach (float z in new[] { -0.62f, 0.57f }) Raylib.DrawCylinderEx(Table + new Vector3(0.42f, 0.05f, z - 0.06f), Table + new Vector3(0.42f, 0.05f, z + 0.06f), 0.022f, 0.022f, 8, Palette.Berry);
            return;
        }

        // The tray.
        Part(_board, Table, new Vector3(0.27f, 0.012f, 0.9f), Palette.Hex("#6C737C"));
        for (int i = 0; i < CookieGame.Cookies; i++)
        {
            bool current = game.Phase == CookiePhase.Ice && i == game.Current;
            var at = Slot(i) + new Vector3(current ? -0.05f : 0, current ? 0.05f + 0.006f * MathF.Sin(time * 5) : 0, (float)game.CutOffset[i] * 0.05f);
            float turn = (float)game.CutOffset[i] * 28 * (current ? 0.3f : 1), size = current ? 1.22f : 1;
            var shape = _shapes[CookieGame.Shapes[game.Order[i]]];
            Part(shape, at, new Vector3(size), Crust(game.Heat), turn);
            var piped = game.OnCookie[i];
            if (!baked || piped.Count == 0) continue;
            // The first colour floods the cookie; the rest go on as dots and dabs.
            Part(shape, at + new Vector3(0, 0.022f * size, 0), new Vector3(0.80f, 0.45f, 0.80f) * size, Icing[piped[0]].Colour, turn);
            for (int k = 1; k < piped.Count; k++)
                for (int j = 0; j < 4; j++)
                {
                    float a = j * MathF.PI / 2 + k * 0.7f, r = (0.018f + 0.017f * k) * size;
                    Part(_disc, at + new Vector3(MathF.Sin(a) * r, 0.036f * size, MathF.Cos(a) * r), new Vector3(0.012f, 0.009f, 0.012f) * size, Icing[piped[k]].Colour);
                }
        }
        // Four little pots of icing.
        if (baked)
            for (int k = 0; k < 4; k++)
            {
                var pot = Table + new Vector3(0.40f, 0, (k - 1.5f) * 0.36f);
                Part(_disc, pot, new Vector3(0.075f, 0.09f, 0.075f), Palette.Hex("#EFE7DA"));
                Part(_disc, pot + new Vector3(0, 0.082f, 0), new Vector3(0.062f, 0.012f, 0.062f), Icing[k].Colour);
            }
    }
}
