using System.Numerics;
using Raylib_cs;
using SantaShift.Core.Content;
using SantaShift.Core.Models;
using SantaShift.Core.Rules;
using SantaShift.Game.Services;

namespace SantaShift.Game.Views.World;

/// <summary>The weather and the hour outside, eased from frame to frame.</summary>
public sealed class Weather
{
    /// <summary>0 = dusk, 1 = midnight.</summary>
    public float Night { get; set; } = 0.75f;

    /// <summary>0 = a few flakes, 1 = a blizzard (Santa's rushes bring one on).</summary>
    public float Storm { get; set; } = 0.1f;

    /// <summary>Eases towards the hour and weather a shift calls for.</summary>
    public void Follow(float night, float storm, float dt)
    {
        Night += (night - Night) * Math.Min(1, dt * 0.8f);
        Storm += (storm - Storm) * Math.Min(1, dt * 0.7f);
    }

    /// <summary>A shift runs from dusk to midnight; rushes blow up a storm.</summary>
    public void FollowShift(Simulation sim, float dt)
    {
        float t = (float)Math.Clamp((double)sim.State.Tick / Math.Max(1, sim.Tuning.ShiftTicks), 0, 1);
        bool rush = sim.State.RushShift || sim.State.Events.RushActive(sim.State.Tick) || sim.State.Events.PendingRush;
        Follow(MathF.Pow(t, 0.75f), rush ? 0.85f : 0.12f + 0.12f * t, dt);
    }
}

/// <summary>
/// The living world outside: the sky, snowy hills with the sled run dug into them, a forest, the village, falling snow, and
/// things that move in the distance. The same place whether it is seen through the workshop's windows or walked about in on a
/// break. The hills, run and forest are each one mesh built from yard.json, so the whole view costs a few dozen draw calls.
/// </summary>
public sealed class OutdoorView
{
    private readonly GameContent _content;
    private readonly IAssetLibrary _assets;
    private readonly WorldSpace _world;
    private readonly SkyView _sky = new();
    private readonly Model _hills, _run, _forest, _paths;
    private readonly Texture2D _soft;
    private readonly List<Vector3> _poles = [];

    public SledCourse Course { get; }
    public YardTerrain Ground { get; }
    public LightScene Light { get; }

    /// <summary>Whether a village item has been bought (set from the player's progress).</summary>
    public Func<string, bool> Has { get; set; } = _ => false;

    /// <summary>On the sled run: how far down the rider is, so what is already behind doesn't get in the camera's way.</summary>
    public double RiddenTo { get; set; } = double.NegativeInfinity;

    /// <summary>The ground is flat over the yard, the workshop and the snowball range.</summary>
    private static readonly MetreRect Flat = new() { MinX = 14, MinZ = -14, MaxX = 68, MaxZ = 27 };

    public OutdoorView(GameContent content, IAssetLibrary assets, WorldSpace world)
    {
        (_content, _assets, _world) = (content, assets, world);
        Course = new SledCourse(content.Winter.Sled);
        Ground = new YardTerrain(Course, Flat);
        Light = new LightScene
        {
            Lights = content.Winter.Yard.Lights,
            AmbientSky = [0.20f, 0.25f, 0.42f], AmbientGround = [0.13f, 0.14f, 0.22f],
            Direction = new Vector3(-0.62f, -0.62f, 0.55f), // from the moon
            DirectionalColor = [0.20f, 0.25f, 0.40f],
            FogColor = [0.08f, 0.11f, 0.21f], FogDensity = 0.006f, Fill = 0.35f,
        };
        _hills = Lit(BuildHills());
        _run = Lit(BuildRun());
        _forest = Lit(BuildForest());
        _paths = Lit(BuildPaths());
        var image = Raylib.GenImageGradientRadial(48, 48, 0f, Color.White, new Color(255, 255, 255, 0));
        _soft = Raylib.LoadTextureFromImage(image);
        Raylib.UnloadImage(image);
        Raylib.SetTextureFilter(_soft, TextureFilter.Bilinear);
        _poles.AddRange(PolePlaces());
    }

    /// <summary>Candy-cane poles either side of the run, every 17 metres.</summary>
    private IEnumerable<Vector3> PolePlaces()
    {
        for (double s = 8; s < Course.Length - 4; s += 17)
            foreach (int side in new[] { -1, 1 })
            {
                var p = Course.Place(s, side * (Course.HalfWidth + 0.9));
                yield return new Vector3((float)p.X, (float)Ground.Height(p.X, p.Z), (float)p.Z);
            }
    }

    private Model Lit(MeshBuilder b)
    {
        var model = b.Build();
        _world.Lighting?.Apply(model);
        return model;
    }

    // ================================================================ building

    private static float Hash(float v) => MathF.Abs(MathF.Sin(v * 12.9898f + 4.1f) * 43758.5453f) % 1;

    private static Color Snow(float shade) =>
        new((byte)Math.Clamp(206 * shade, 0, 255), (byte)Math.Clamp(217 * shade, 0, 255), (byte)Math.Clamp(238 * shade, 0, 255), (byte)255);

    private MeshBuilder BuildHills()
    {
        var b = new MeshBuilder();
        const float x0 = -120, x1 = 170, z0 = -310, z1 = 110, cell = 5f;
        int cols = (int)((x1 - x0) / cell), rows = (int)((z1 - z0) / cell);
        var p = new Vector3[cols + 1, rows + 1];
        for (int c = 0; c <= cols; c++)
            for (int r = 0; r <= rows; r++)
            {
                float x = x0 + c * cell, z = z0 + r * cell;
                float y = (float)Ground.Height(x, z) - 0.02f;
                if (Course.Nearest(x, z).Distance < Course.HalfWidth + 5.5) y -= 1.6f; // the run's own finer mesh lies over this
                p[c, r] = new Vector3(x, y, z);
            }
        for (int c = 0; c < cols; c++)
            for (int r = 0; r < rows; r++)
            {
                float shade = 0.94f + 0.08f * Hash(c * 3.1f + r * 7.7f);
                b.Quad(p[c, r], p[c, r + 1], p[c + 1, r + 1], p[c + 1, r], Snow(shade));
            }
        return b;
    }

    /// <summary>The sled run: a ribbon of packed snow with banked sides that run out into the hill.</summary>
    private MeshBuilder BuildRun()
    {
        var b = new MeshBuilder();
        double[] across = [-11, -8, -6, -4.6, -3.7, -2.9, -1.5, 0, 1.5, 2.9, 3.7, 4.6, 6, 8, 11];
        Vector3 At(double s, double x)
        {
            var c = Course.At(s);
            double wx = c.X - c.DirZ * x, wz = c.Z + c.DirX * x;
            double y = Math.Abs(x) <= Course.HalfWidth + 0.4 ? c.Y + Course.Bank(x) : Ground.Height(wx, wz) + (Math.Abs(x) > 10 ? -0.6 : 0.03);
            return new Vector3((float)wx, (float)y, (float)wz);
        }
        for (double s = 0; s < Course.Length; s += 2)
            for (int i = 0; i < across.Length - 1; i++)
            {
                double s1 = Math.Min(Course.Length, s + 2);
                bool packed = Math.Abs(across[i] + across[i + 1]) / 2 < 3.4;
                float shade = packed ? 0.86f + 0.05f * Hash((float)s + i * 5.3f) : 1.02f + 0.05f * Hash((float)s * 1.7f + i);
                b.Quad(At(s, across[i]), At(s, across[i + 1]), At(s1, across[i + 1]), At(s1, across[i]), Snow(shade));
            }
        return b;
    }

    private MeshBuilder BuildForest()
    {
        var b = new MeshBuilder();
        var random = new Random(24);
        var trunk = new Color(74, 48, 32, 255);
        int planted = 0;
        for (int tries = 0; tries < 4000 && planted < 460; tries++)
        {
            float x = -105 + 260 * (float)random.NextDouble(), z = -275 + 365 * (float)random.NextDouble();
            // Not on the flat, nor on the run, and thinner far away to the south where nobody looks.
            if (x > Flat.MinX - 34 && x < Flat.MaxX + 3 && z > -17 && z < Flat.MaxZ + 3) continue;
            double run = Course.Nearest(x, z).Distance;
            if (run < Course.HalfWidth + 3.2) continue;
            if (run > 60 && random.NextDouble() < 0.45) continue;
            float size = 0.75f + 0.75f * (float)random.NextDouble();
            var foot = new Vector3(x, (float)Ground.Height(x, z) - 0.25f, z);
            float turn = (float)random.NextDouble() * 6;
            float green = 0.8f + 0.35f * (float)random.NextDouble();
            var dark = new Color((byte)(26 * green), (byte)(74 * green), (byte)(54 * green), (byte)255);
            var light = new Color((byte)(44 * green), (byte)(104 * green), (byte)(74 * green), (byte)255);
            b.Cone(foot, 0.22f * size, 1.6f * size, 5, trunk, trunk, turn);
            for (int k = 0; k < 3; k++)
            {
                float r = (1.75f - 0.48f * k) * size, h = (2.3f - 0.3f * k) * size, y = (0.75f + 1.25f * k) * size;
                var at = foot + new Vector3(0, y, 0);
                b.Cone(at, r, h, 7, dark, light, turn + k);
                b.Cone(at + new Vector3(0, h * 0.47f, 0), r * 0.58f, h * 0.56f, 7, Snow(0.9f), Snow(1.06f), turn + k + 0.2f); // its cap of snow
            }
            planted++;
        }
        // The striped poles along the sled run, a light on top of each (see DrawAir).
        foreach (var p in PolePlaces())
            for (int k = 0; k < 6; k++)
                b.Cone(p + new Vector3(0, k * 0.28f - 0.1f, 0), 0.09f, 0.5f, 6, k % 2 == 0 ? new Color(190, 44, 50, 255) : Snow(1.05f), k % 2 == 0 ? new Color(190, 44, 50, 255) : Snow(1.05f));
        return b;
    }

    /// <summary>Trodden paths in the yard: from the doors round the big tree and down the lane, with a spur to every doorstep.</summary>
    private MeshBuilder BuildPaths()
    {
        var b = new MeshBuilder();
        var random = new Random(6);
        void Stone(float x, float z, float y)
        {
            float shade = 0.40f + 0.13f * (float)random.NextDouble();
            var c = new Color((byte)(210 * shade), (byte)(205 * shade), (byte)(225 * shade), (byte)255);
            b.Disc(new Vector3(x, y, z), 0.17f + 0.10f * (float)random.NextDouble(), 6, c);
        }
        void Path(Vector2 from, Vector2 to, float half)
        {
            var along = Vector2.Normalize(to - from);
            var side = new Vector2(-along.Y, along.X) * half;
            float length = Vector2.Distance(from, to);
            Vector3 V(Vector2 p, float y) => new(p.X, y, p.Y);
            b.Quad(V(from - side, 0.012f), V(from + side, 0.012f), V(to + side, 0.012f), V(to - side, 0.012f), Snow(0.72f));
            for (int i = 0; i < length * half * 4.2f; i++)
            {
                var p = from + along * (float)random.NextDouble() * length + side * (float)(random.NextDouble() * 1.8 - 0.9);
                Stone(p.X, p.Y, 0.02f + i % 5 * 0.0015f);
            }
        }
        b.Disc(new Vector3(29.5f, 0.010f, 0), 5.4f, 28, Snow(0.72f));
        for (int i = 0; i < 190; i++)
        {
            float a = (float)random.NextDouble() * MathF.Tau, r = 2.6f + 2.6f * (float)random.NextDouble();
            Stone(29.5f + MathF.Cos(a) * r, MathF.Sin(a) * r, 0.02f + i % 5 * 0.0015f);
        }
        Path(new(14.6f, -1), new(25, -0.5f), 1.9f);
        Path(new(34, 0), new(60.6f, 0), 2.1f);
        foreach (var (from, to) in new (Vector2, Vector2)[]
                 { (new(21, -2), new(21, -9)), (new(22, 1), new(22, 8.4f)), (new(31, -4), new(31, -13.8f)), (new(41.5f, -1.5f), new(41.5f, -8.2f)),
                   (new(43, 1.5f), new(43, 8.8f)), (new(54.8f, -1.5f), new(54.8f, -8.2f)), (new(53.8f, 1.5f), new(53.8f, 7.2f)) })
            Path(from, to, 0.9f);
        return b;
    }

    // ================================================================ drawing

    /// <summary>
    /// Everything solid outside, and the sky behind it. Call it after the solid things nearby, so the graphics card can skip
    /// whatever they hide. It leaves the outdoor light on (put another scene in use before drawing indoors).
    /// </summary>
    /// <param name="near">Out in the yard: also draw the small things that can't be made out from indoors.</param>
    /// <param name="shell">Draw the workshop from the outside (not when looking out of it).</param>
    public void Draw(Weather weather, double time, bool near, bool shell)
    {
        var camera = _world.Camera;
        float still = WorldEffects.ReducedMotion ? 0 : (float)time;
        float night = weather.Night, storm = weather.Storm;
        float aurora = (0.25f + 0.75f * night) * (1 - storm) * 1.0f;
        LightUp(weather);

        using (App.FrameProfiler.Time("village")) DrawProps(near, shell);
        if (near || camera.Position.Z < 0) DrawCourse();
        DrawFarLife(still);
        using (App.FrameProfiler.Time("hills"))
        {
            Raylib.DrawModel(_paths, Vector3.Zero, 1, Color.White);
            Raylib.DrawModel(_run, Vector3.Zero, 1, Color.White);
            Raylib.DrawModel(_forest, Vector3.Zero, 1, Color.White);
            Raylib.DrawModel(_hills, Vector3.Zero, 1, Color.White);
        }
        using (App.FrameProfiler.Time("sky")) _sky.Draw(camera.Position, night, storm, aurora, still);
    }

    /// <summary>Puts the outdoor light in use for the hour and weather: dusk is rosier and brighter; a storm closes the view in.</summary>
    public void LightUp(Weather weather)
    {
        float night = weather.Night, storm = weather.Storm, day = 1 - night;
        Light.AmbientSky = [0.23f + 0.22f * day, 0.29f + 0.11f * day, 0.48f + 0.04f * day];
        Light.AmbientGround = [0.12f + 0.12f * day, 0.13f + 0.07f * day, 0.21f + 0.05f * day];
        Light.DirectionalColor = [0.27f + 0.15f * day, 0.33f + 0.00f * day, 0.50f - 0.14f * day];
        Light.FogColor = [0.075f + 0.27f * day + 0.09f * storm, 0.10f + 0.17f * day + 0.10f * storm, 0.20f + 0.16f * day + 0.09f * storm];
        Light.FogDensity = 0.0042f + 0.020f * storm;
        _world.Lighting?.Use(Light);
    }

    private void DrawProps(bool near, bool shell)
    {
        foreach (var prop in _content.Winter.Yard.Props)
        {
            if (prop.Needs != null && !Has(prop.Needs)) continue;
            bool workshop = prop.Model == "village_workshop";
            if (workshop && !shell) continue;
            var at = new Vector3((float)prop.X, (float)prop.Y, (float)prop.Z);
            // A post or sign right in front of the camera would hide the elf: leave it out while it is that close.
            if (near && !prop.Model.StartsWith("village_") && Vector2.DistanceSquared(new(at.X, at.Z), new(_world.Camera.Position.X, _world.Camera.Position.Z)) < 2.1f * 2.1f) continue;
            // Small things are left out from far away: big buildings and trees always show.
            if (!near && !prop.Model.StartsWith("village_") && !prop.Model.Contains("lamp") && Vector3.DistanceSquared(at, _world.Camera.Position) > 26 * 26) continue;
            if (_assets.TryGetModel(AssetLibrary.PropFile(prop.Model), out var model))
                Raylib.DrawModelEx(model, at, Vector3.UnitY, (float)prop.Yaw, new Vector3((float)prop.Scale), Color.White);
        }
    }

    /// <summary>The start arch, gates, ramps and poles on the run.</summary>
    private void DrawCourse()
    {
        if (Course.Length <= 0) return;
        void Put(string name, double s, double x, Color tint, float scale = 1, bool flip = false)
        {
            if (s < RiddenTo - 0.8 && s > 20 || !_assets.TryGetModel(name, out var model)) return;
            var p = Course.Place(s, x);
            var at = new Vector3((float)p.X, (float)p.Y, (float)p.Z);
            if (Vector3.DistanceSquared(at, _world.Camera.Position) > 130 * 130) return;
            var c = Course.At(s);
            float yaw = MathF.Atan2((float)c.DirX, (float)c.DirZ) * 180f / MathF.PI + (flip ? 180 : 0);
            Raylib.DrawModelEx(model, at, Vector3.UnitY, yaw, new Vector3(scale), tint);
        }
        Put("yard_sled_hut.glb", 9, 0, Color.White, 1.75f);
        Put("yard_sled_hut.glb", Course.Length - 5, 0, Color.White, 1.75f);
        var d = Course.Data;
        for (int i = 0; i < d.Gates.Count; i++)
        {
            var tint = i % 2 == 0 ? new Color(225, 60, 60, 255) : new Color(60, 170, 90, 255);
            Put("yard_sled_gate.glb", d.Gates[i].S, d.Gates[i].X - d.Gates[i].W, tint, flip: true);
            Put("yard_sled_gate.glb", d.Gates[i].S, d.Gates[i].X + d.Gates[i].W, tint);
        }
        foreach (var r in d.Ramps) Put("yard_ramp.glb", r.S - 1.3, r.X, Color.White, 1.05f);
        foreach (var r in d.Drifts) // a mound of lumps, half sunk
            for (int k = 0; k < 4; k++)
                Put("yard_snowball.glb", r.S + 0.35 * Math.Sin(k * 2.4), r.X + 0.5 * Math.Cos(k * 2.4) * (k == 0 ? 0 : 1), Color.White, k == 0 ? 1.0f : 0.7f);
    }

    /// <summary>Dark shapes a long way off: reindeer trotting along a ridge, and now and then a sleigh crossing the sky.</summary>
    private void DrawFarLife(float time)
    {
        if (_assets.TryGetModel("yard_deer_shape.glb", out var deer))
        {
            for (int i = 0; i < 5; i++)
            {
                // Along a line on the hillside north of the workshop, there and back.
                float t = (time * 0.018f + i * 0.021f) % 2f;
                bool back = t > 1;
                float x = -55 + (back ? 2 - t : t) * 120, z = -62 + 9 * MathF.Sin(x * 0.05f);
                var (away, s) = Course.Nearest(x, z);
                float y = (float)Ground.Height(x, z) + 0.12f * MathF.Abs(MathF.Sin(time * 5 + i));
                if (away > Course.HalfWidth + 2) Raylib.DrawModelEx(deer, new Vector3(x, y, z), Vector3.UnitY, back ? 0 : 180, new Vector3(1.6f), Color.White);
            }
            // The sleigh: about once every minute and a half, right across the northern sky.
            float cross = time % 85f / 20f;
            if (cross < 1 && _assets.TryGetModel("yard_sleigh_shape.glb", out var sleigh))
            {
                float x = 130 - 260 * cross, y = 52 + 9 * MathF.Sin(cross * 3.1f), z = -118;
                float tilt = 6 * MathF.Cos(cross * 3.1f);
                Raylib.DrawModelEx(sleigh, new Vector3(x + 12, y, z), Vector3.UnitZ, -tilt, new Vector3(3.2f), Color.White);
                for (int i = 0; i < 6; i++)
                    Raylib.DrawModelEx(deer, new Vector3(x - i * 4.6f, y + 0.7f + 0.5f * MathF.Sin(time * 6 + i), z), Vector3.UnitZ, -tilt, new Vector3(2.4f), Color.White);
            }
        }
    }

    /// <summary>
    /// Soft lights and falling snow: call after everything solid. Flakes are camera-facing sprites in a box that travels with
    /// the camera; none are drawn inside the workshop.
    /// </summary>
    public void DrawAir(Weather weather, double time, bool indoors)
    {
        var camera = _world.Camera;
        float t = WorldEffects.ReducedMotion ? 0 : (float)time;
        Rlgl.DisableDepthMask();
        Raylib.BeginBlendMode(BlendMode.Additive);
        void Glow(Vector3 at, float size, Color c) => Raylib.DrawBillboard(camera, _soft, at, size, c);
        foreach (var l in _content.Winter.Yard.Lights)
        {
            if (l.Name == "range") continue; // it would hang in front of the targets
            float flicker = 1 - (float)l.Flicker * 0.4f * (0.5f + 0.5f * MathF.Sin(t * 9 + (float)l.X * 3));
            var c = new Color((byte)(255 * l.Color[0]), (byte)(235 * l.Color[1]), (byte)(200 * l.Color[2]), (byte)(85 * flicker));
            Glow(new Vector3((float)l.X, (float)l.Y, (float)l.Z), 1.5f, c);
        }
        for (int i = 0; i < _poles.Count; i++)
        {
            var at = _poles[i] + new Vector3(0, 1.7f, 0);
            if (Vector3.DistanceSquared(at, camera.Position) > 150 * 150) continue;
            float d = Vector3.Distance(at, camera.Position);
            Glow(at, 0.7f + d * 0.016f, i % 4 < 2 ? new Color(255, 90, 80, 150) : new Color(255, 235, 190, 150)); // bigger far off, so they still read
        }
        if (Has("tree_star")) Glow(new Vector3(29.5f, 8.9f, 0), 4.2f + 0.5f * MathF.Sin(t * 1.7f), new Color(255, 214, 120, 120));
        if (Has("tree_lights"))
            for (int i = 0; i < 46; i++)
            {
                float u = i / 46f, y = 1.05f + u * 6.6f, r = 2.68f * (1 - (y - 0.95f) / 7.6f), a = -u * MathF.Tau * 7;
                float blink = 0.5f + 0.5f * MathF.Sin(t * 2.1f + i * 2.4f);
                Color c = (i % 4) switch { 0 => new(255, 210, 110, 0), 1 => new(255, 80, 70, 0), 2 => new(100, 150, 255, 0), _ => new(90, 240, 130, 0) };
                Glow(new Vector3(29.5f + MathF.Cos(a) * r, y, MathF.Sin(a) * r), 0.5f, Palette.WithAlpha(c, (byte)(70 + 110 * blink)));
            }
        if (Has("fireworks") && !indoors) DrawFireworks(t, Glow);
        Raylib.EndBlendMode();

        Raylib.BeginBlendMode(BlendMode.Alpha);
        float storm = weather.Storm;
        int flakes = (int)(150 + 330 * storm);
        const float w = 26, h = 12;
        var centre = camera.Position;
        if (indoors) centre += Vector3.Normalize(camera.Target - camera.Position) * 12; // outside the glass, where it is looking
        float gust = 1.1f + 7f * storm, drop = 1.0f + 2.4f * storm;
        for (int i = 0; i < flakes; i++)
        {
            float a = Hash(i * 1.37f), b = Hash(i * 2.91f), c = Hash(i * 4.77f), speed = 0.7f + 0.6f * Hash(i * 6.13f);
            float x = Wrap(a * w - t * gust * speed * 0.6f + 0.6f * MathF.Sin(t * 0.9f + i), centre.X, w);
            float y = Wrap(b * h - t * drop * speed, centre.Y, h);
            float z = Wrap(c * w + t * gust * speed * 0.35f, centre.Z, w);
            if (x is > -14.7f and < 14.7f && z is > -7.6f and < 6.6f) continue; // the workshop has a roof
            float size = 0.035f + 0.035f * Hash(i * 8.3f);
            Raylib.DrawBillboard(camera, _soft, new Vector3(x, y, z), size * (1 + storm * 0.6f), new Color(240, 245, 255, 215));
        }
        Raylib.EndBlendMode();
        Rlgl.EnableDepthMask();
    }

    /// <summary>Repeats a coordinate every <paramref name="span"/> metres, giving the copy nearest <paramref name="centre"/>.</summary>
    private static float Wrap(float v, float centre, float span)
    {
        float d = (v - centre) % span;
        if (d < -span / 2) d += span;
        if (d > span / 2) d -= span;
        return centre + d;
    }

    private void DrawFireworks(float t, Action<Vector3, float, Color> glow)
    {
        if (WorldEffects.ReducedMotion) return;
        for (int k = 0; k < 3; k++)
        {
            float period = 5.2f + k * 1.7f, local = (t + k * 2.3f) % period;
            int burst = (int)((t + k * 2.3f) / period);
            float hx = Hash(burst * 3.1f + k), hy = Hash(burst * 5.7f + k * 2), hue = Hash(burst * 7.9f + k * 3);
            var at = new Vector3(22 + 40 * hx, 24 + 9 * hy, -48 - 16 * Hash(burst + k * 9f));
            if (local < 1.1f) // climbing
            {
                float u = local / 1.1f;
                glow(new Vector3(at.X, 2 + (at.Y - 2) * (1 - (1 - u) * (1 - u)), at.Z), 0.9f, new Color(255, 220, 150, 190));
                continue;
            }
            float age = local - 1.1f;
            if (age > 2.1f) continue;
            float fade = 1 - age / 2.1f, reach = 8.5f * (1 - MathF.Exp(-age * 2.6f));
            Color c = hue < 0.25f ? new(255, 90, 80, 0) : hue < 0.5f ? new(120, 255, 140, 0) : hue < 0.75f ? new(255, 214, 110, 0) : new(130, 170, 255, 0);
            c = Palette.WithAlpha(c, (byte)(230 * fade));
            for (int i = 0; i < 40; i++)
            {
                float y = 1 - 2 * (i + 0.5f) / 40, r = MathF.Sqrt(1 - y * y), a = i * 2.39996f;
                glow(at + new Vector3(MathF.Cos(a) * r, y, MathF.Sin(a) * r) * reach - new Vector3(0, age * age * 1.4f, 0), 0.95f, c);
            }
        }
    }

    /// <summary>The soft round sprite, for other views' puffs and glows.</summary>
    public Texture2D Soft => _soft;
}
