using System.Numerics;
using Raylib_cs;
using SantaShift.Core.Content;
using SantaShift.Core.Rules;
using SantaShift.Game.App;
using SantaShift.Game.Services;
using SantaShift.Game.Views.UI;

namespace SantaShift.Game.Views.World;

/// <summary>The flight with the team: nine reindeer galloping on nothing, the sleigh behind them, and a trail of stardust.</summary>
public sealed class FlightView(GameContent content, IAssetLibrary assets, WorldSpace world, YardView yard)
{
    private SleighFlight? _flight;
    private (double S, double X, double H) _last, _now;
    private Vector3 _eye, _look;
    private bool _placed;

    public void AfterStep(SleighFlight flight)
    {
        if (_flight != flight) { _flight = flight; _placed = false; _now = (flight.S, flight.X, flight.H); }
        _last = _now;
        _now = (flight.S, flight.X, flight.H);
    }

    private static Vector3 V((double X, double Y, double Z) p) => new((float)p.X, (float)p.Y, (float)p.Z);

    private (double S, double X, double H) Drawn()
    {
        double t = FrameClock.StepFraction;
        return (_last.S + (_now.S - _last.S) * t, _last.X + (_now.X - _last.X) * t, _last.H + (_now.H - _last.H) * t);
    }

    /// <summary>Heading and climb at a point along the line, in degrees.</summary>
    private static (float Yaw, float Climb) Heading(SledCourse path, double s)
    {
        var c = path.At(s);
        return (MathF.Atan2((float)c.DirX, (float)c.DirZ) * 57.3f, MathF.Atan((float)c.Slope) * 57.3f);
    }

    public void UpdateCamera(SleighFlight flight, float dt)
    {
        var (s, x, h) = Drawn();
        var path = flight.Path;
        var at = V(path.Place(s, x, h));
        var c = path.At(s);
        var dir = new Vector3((float)c.DirX, 0, (float)c.DirZ);
        var eye = at - dir * 9.5f + new Vector3(0, 5.2f, 0) - new Vector3(-dir.Z, 0, dir.X) * (float)flight.SideSpeed * 0.12f;
        eye.Y = MathF.Max(eye.Y, (float)yard.Outdoors.Ground.Height(eye.X, eye.Z) + 1.6f);
        var ahead = V(path.Place(s + 16, x * 0.8, h * 0.8));
        if (!_placed) (_eye, _look, _placed) = (eye, ahead, true);
        _eye = Vector3.Lerp(_eye, eye, 1 - MathF.Exp(-dt * 6));
        _look = Vector3.Lerp(_look, ahead + new Vector3(0, 0.4f, 0), 1 - MathF.Exp(-dt * 7));
        world.Camera = new Camera3D { Position = _eye, Target = _look, Up = Vector3.UnitY, FovY = 64, Projection = CameraProjection.Perspective };
    }

    public void Draw(SleighFlight flight, BreakElf elf, double time)
    {
        float t = (float)time;
        bool still = WorldEffects.ReducedMotion;
        var path = flight.Path;
        var (s, x, h) = Drawn();
        Raylib.ClearBackground(Palette.Ink);
        Raylib.BeginMode3D(world.Camera);
        yard.Outdoors.LightUp(WorldView.Weather);

        // The team: four pairs and Biscuit out in front, each following where the sleigh will be.
        var team = content.Winter.North.Quarters.Team;
        var places = new List<(Vector3 At, float Yaw, float Climb)>();
        float bank = Math.Clamp((float)flight.SideSpeed * 1.6f, -16, 16);
        for (int i = 0; i < team.Count; i++)
        {
            bool lead = team[i].Lit;
            int row = lead ? 4 : i / 2;
            double ds = 3.1 + row * 1.75, side = lead ? 0 : i % 2 == 0 ? -0.62 : 0.62, ease = Math.Max(0.55, 1 - row * 0.09);
            var at = V(path.Place(s + ds, x * ease + side, h * ease));
            float gallop = still ? 0 : (float)(flight.Speed / 23) * 0.13f * MathF.Sin(t * 13 + i * 2.2f);
            at.Y += gallop;
            var (yaw, climb) = Heading(path, s + ds);
            places.Add((at, yaw, climb));
            Rlgl.PushMatrix();
            Rlgl.Translatef(at.X, at.Y, at.Z);
            Rlgl.Rotatef(yaw - bank * 0.6f, 0, 1, 0);
            Rlgl.Rotatef(climb + (still ? 0 : 5 * MathF.Cos(t * 13 + i * 2.2f)), 1, 0, 0);
            if (assets.TryGetModel("yard_reindeer.glb", out var deer)) Direct.DrawModel(deer, Vector3.Zero, (float)team[i].Size, Palette.Hex(team[i].Coat));
            Rlgl.PopMatrix();
        }

        // The sleigh, banking into its turns, with the player at the reins.
        var here = V(path.Place(s, x, h));
        var (sy, sc) = Heading(path, s);
        Rlgl.PushMatrix();
        Rlgl.Translatef(here.X, here.Y, here.Z);
        Rlgl.Rotatef(sy - bank * 0.8f, 0, 1, 0);
        Rlgl.Rotatef(sc, 1, 0, 0);
        Rlgl.Rotatef(bank, 0, 0, 1);
        if (assets.TryGetModel("yard_sleigh.glb", out var sleigh)) Direct.DrawModel(sleigh, Vector3.Zero, 1, Color.White);
        yard.PlayerFigure.InHand = null;
        yard.PlayerFigure.Draw(new Vector3(0, 0.62f, 0.12f), 0, new ElfPose(false, ElfActivity.Sitting, 0, Cheering: _cheer > time), Raylib.GetFrameTime());
        Rlgl.PopMatrix();

        yard.Outdoors.SleighOut = true;
        yard.Outdoors.Draw(WorldView.Weather, time, near: true, shell: true);
        yard.Outdoors.SleighOut = false;

        // Reins from the sleigh to each pair.
        var bow = here + new Vector3(0, 0.75f, 0);
        foreach (var (at, _, _) in places) Raylib.DrawLine3D(bow, at + new Vector3(0, 0.85f, 0), Palette.Hex("#C9973F"));

        yard.Outdoors.DrawAir(WorldView.Weather, time, indoors: false);
        Rlgl.DisableDepthMask();
        Raylib.BeginBlendMode(BlendMode.Additive);
        void Glow(Vector3 at, float size, Color c) => Raylib.DrawBillboard(world.Camera, yard.Outdoors.Soft, at, size, c);
        for (int i = 0; i < flight.Stars.Count; i++)
        {
            if (flight.Taken.Contains(i)) continue;
            var (ss, sx, sh) = flight.Stars[i];
            if (ss < s - 4 || ss > s + 190) continue;
            var at = V(path.Place(ss, sx, sh));
            float d = Vector3.Distance(at, world.Camera.Position), pulse = still ? 1 : 1 + 0.18f * MathF.Sin(t * 4 + i);
            Glow(at, (2.6f + d * 0.012f) * pulse, new Color(255, 205, 100, 130));
            Glow(at, 0.9f + d * 0.006f, new Color(255, 248, 220, 245));
            for (int k = 0; k < 4; k++) // four long points, like a star on a card
            {
                float a = k * MathF.PI / 2 + (still ? 0 : t * 0.4f);
                var right = Vector3.Normalize(Vector3.Cross(world.Camera.Target - world.Camera.Position, Vector3.UnitY));
                for (int j = 1; j < 4; j++) Glow(at + (right * MathF.Cos(a) + Vector3.UnitY * MathF.Sin(a)) * j * 0.42f * pulse, 0.62f - j * 0.13f, new Color(255, 230, 150, 190));
            }
        }
        if (!still)
            for (int i = 0; i < 70; i++) // stardust off the runners
            {
                float u = (t * 0.8f + i * 0.618f) % 1;
                double back = s - 1.2 - u * 15;
                if (back < 0) continue;
                float wob = MathF.Sin(i * 12.9f);
                var at = V(path.Place(back, x + wob * (0.5f + u * 1.4f), h + 0.1 - u * 1.3 + 0.4 * MathF.Sin(i * 7.1f) * u));
                float tw = MathF.Max(0.15f, MathF.Sin(t * 9 + i * 3));
                Glow(at, 0.12f + 0.24f * tw * (1 - u), i % 3 == 0 ? new Color(150, 200, 255, (int)(220 * (1 - u))) : new Color(255, 215, 130, (int)(230 * (1 - u))));
            }
        int leader = team.FindIndex(d => d.Lit);
        if (leader >= 0)
        {
            var head = places[leader].At + new Vector3((float)path.At(s + 10).DirX, 0, (float)path.At(s + 10).DirZ) * 0.55f + new Vector3(0, 1.35f, 0);
            for (int i = 0; i < 8; i++)
            {
                Color c = (i % 4) switch { 0 => new(255, 210, 110, 0), 1 => new(255, 90, 80, 0), 2 => new(110, 160, 255, 0), _ => new(100, 240, 140, 0) };
                Glow(head + new Vector3(0.3f * MathF.Sin(i * 2.4f), 0.05f * i, 0.3f * MathF.Cos(i * 2.4f)), 0.36f, Palette.WithAlpha(c, (byte)(130 + 110 * MathF.Sin(t * 5 + i * 2))));
            }
            Glow(head, 2.6f, new Color(255, 200, 130, 70));
        }
        Raylib.EndBlendMode();
        Rlgl.EnableDepthMask();
        elf.At = here;
        yard.DrawPuffs();
        Raylib.EndMode3D();
    }

    private double _cheer;

    /// <summary>Arms up for a moment: a star caught, or take-off.</summary>
    public void Cheer(double seconds) => _cheer = Raylib.GetTime() + seconds;

    public static void DrawHud(UiCanvas ui, SleighFlight flight, string hint, float hintAlpha)
    {
        ui.FillRounded(800, 10, 150, 46, Palette.WithAlpha(Palette.Ink, 190), 0.3f);
        ui.Text("*", 822, 13, 40, Palette.Gold, Align.Center);
        ui.Text($"{flight.Taken.Count} / {flight.Stars.Count}", 938, 20, 24, Palette.Gold, Align.Right);
        if (hintAlpha <= 0) return;
        float w = ui.MeasureText(hint, 16) + 28;
        ui.FillRounded(480 - w / 2, 480, w, 28, Palette.WithAlpha(Palette.Ink, (byte)(200 * hintAlpha)), 0.5f);
        ui.Text(hint, 480, 486, 16, Palette.WithAlpha(Palette.Snow, (byte)(255 * hintAlpha)), Align.Center);
    }
}
