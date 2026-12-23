using System.Numerics;
using Raylib_cs;
using SantaShift.Core.Rules;
using SantaShift.Game.App;
using SantaShift.Game.Services;
using SantaShift.Game.Views.UI;

namespace SantaShift.Game.Views.World;

/// <summary>The sled run from behind the sled: the rider, what there is to pick up, snow flying off the runners, and the speed.</summary>
public sealed class SledView(IAssetLibrary assets, WorldSpace world, YardView yard)
{
    private SledRun? _run;
    private (double S, double X, double Air, double Lean) _last, _now;
    private Vector3 _eye, _look;
    private bool _placed;
    private float _spin;

    /// <summary>Call after each simulation step.</summary>
    public void AfterStep(SledRun run)
    {
        if (_run != run) { _run = run; _placed = false; _now = (run.S, run.X, run.Air, run.Lean); }
        _last = _now;
        _now = (run.S, run.X, run.Air, run.Lean);
    }

    /// <summary>The sled where it is drawn this frame: between the last two steps.</summary>
    private (Vector3 At, CoursePoint Course, float Lean, float Air) Drawn(SledRun run)
    {
        double t = FrameClock.StepFraction;
        double L(double a, double b) => a + (b - a) * t;
        double s = L(_last.S, _now.S), x = L(_last.X, _now.X), air = L(_last.Air, _now.Air);
        var p = run.Course.Place(s, x, air);
        return (new Vector3((float)p.X, (float)p.Y, (float)p.Z), run.Course.At(s), (float)L(_last.Lean, _now.Lean), (float)air);
    }

    public void UpdateCamera(SledRun run, float dt)
    {
        var (at, c, lean, _) = Drawn(run);
        var dir = new Vector3((float)c.DirX, 0, (float)c.DirZ);
        var right = new Vector3(-dir.Z, 0, dir.X);
        var eye = at - dir * 5.0f + new Vector3(0, 2.5f, 0) - right * lean * 0.8f;
        // Never under the hillside behind.
        eye.Y = MathF.Max(eye.Y, (float)yard.Outdoors.Ground.Height(eye.X, eye.Z) + 1.1f);
        var look = at + dir * 7 + new Vector3(0, 0.35f - (float)c.Slope * 5.5f, 0);
        if (!_placed) (_eye, _look, _placed) = (eye, look, true);
        _eye = Vector3.Lerp(_eye, eye, 1 - MathF.Exp(-dt * 9));
        _look = Vector3.Lerp(_look, look, 1 - MathF.Exp(-dt * 11));
        float fast = WorldEffects.ReducedMotion ? 0 : (float)Math.Clamp((run.Speed - 9) / 14, 0, 1);
        world.Camera = new Camera3D { Position = _eye, Target = _look, Up = Vector3.UnitY, FovY = 58 + 14 * fast, Projection = CameraProjection.Perspective };
    }

    public void Draw(SledRun run, BreakElf elf, Color? sledColour, double time)
    {
        Raylib.ClearBackground(Palette.Ink);
        Raylib.BeginMode3D(world.Camera);
        yard.Outdoors.LightUp(WorldView.Weather);
        DrawPickups(run, time);

        var (at, c, lean, air) = Drawn(run);
        float yaw = MathF.Atan2((float)c.DirX, (float)c.DirZ) * 180 / MathF.PI - lean * 57.3f;
        float pitch = MathF.Atan((float)c.Slope) * 57.3f * (air > 0 ? 0.3f : 1);
        _spin = run.TrickLeft > 0 ? (float)(1 - run.TrickLeft / 0.55) * 360 : 0;
        Raylib.DrawCylinder(at - new Vector3(0, air - 0.04f, 0), 0.6f, 0.6f, 0.01f, 14, Palette.Shadow);
        Rlgl.PushMatrix();
        Rlgl.Translatef(at.X, at.Y + 0.05f, at.Z);
        Rlgl.Rotatef(yaw + _spin, 0, 1, 0);
        Rlgl.Rotatef(pitch, 1, 0, 0);
        Rlgl.Rotatef(lean * 24, 0, 0, 1);
        if (assets.TryGetModel("yard_sled.glb", out var sled)) Raylib.DrawModel(sled, Vector3.Zero, 1, sledColour ?? new Color(196, 142, 92, 255));
        var figure = yard.PlayerFigure;
        figure.InHand = null;
        bool wave = run.InAir || run.DazedLeft > 0;
        figure.Draw(new Vector3(0, 0.02f, -0.18f), 0, new ElfPose(false, ElfActivity.Sitting, 0, Cheering: wave), Raylib.GetFrameTime());
        Rlgl.PopMatrix();

        yard.Outdoors.RiddenTo = run.S;
        yard.Outdoors.Draw(WorldView.Weather, time, near: true, shell: true);
        yard.Outdoors.RiddenTo = double.NegativeInfinity;
        yard.Outdoors.DrawAir(WorldView.Weather, time, indoors: false);
        DrawSpray(run, at, c, lean, time);
        elf.At = at;
        elf.Yaw = yaw;
        yard.DrawSprites(elf, time);
        Raylib.EndMode3D();
    }

    private void DrawPickups(SledRun run, double time)
    {
        var d = run.Course.Data;
        float turn = WorldEffects.ReducedMotion ? 0 : (float)(time * 120 % 360);
        void Put(string name, double s, double x, double h, float yaw, float scale)
        {
            if (Math.Abs(s - run.S) > 90 || !assets.TryGetModel(name, out var model)) return;
            var p = run.Course.Place(s, x, h);
            Raylib.DrawModelEx(model, new Vector3((float)p.X, (float)p.Y, (float)p.Z), Vector3.UnitY, yaw, new Vector3(scale), Color.White);
        }
        for (int i = 0; i < d.Tokens.Count; i++)
            if (!run.TokensTaken.Contains(i)) Put("yard_token.glb", d.Tokens[i].S, d.Tokens[i].X, d.Tokens[i].H + 0.08 * Math.Sin(time * 3 + i), turn + i * 40, 1.5f);
        for (int i = 0; i < d.Rings.Count; i++)
        {
            if (run.RingsTaken.Contains(i)) continue;
            var c = run.Course.At(d.Rings[i].S);
            Put("yard_candy_ring.glb", d.Rings[i].S, d.Rings[i].X, d.Rings[i].H - 0.95 + 0.4, MathF.Atan2((float)c.DirX, (float)c.DirZ) * 180 / MathF.PI, 1.15f);
        }
    }

    /// <summary>Snow off the runners: a little always, a lot in a drift.</summary>
    private void DrawSpray(SledRun run, Vector3 at, CoursePoint c, float lean, double time)
    {
        if (run.InAir || WorldEffects.ReducedMotion) return;
        var back = -new Vector3((float)c.DirX, 0, (float)c.DirZ);
        var side = new Vector3(back.Z, 0, -back.X);
        int n = run.Drifting ? 26 : 8;
        Rlgl.DisableDepthMask();
        Raylib.BeginBlendMode(BlendMode.Alpha);
        for (int i = 0; i < n; i++)
        {
            float u = (float)((time * (run.Drifting ? 3.4 : 2.2) + i * 0.618) % 1), k = i % 2 == 0 ? 1 : -1;
            float kick = run.Drifting ? MathF.Sign(lean) * 1.5f : 0.25f * k;
            var p = at + back * (0.5f + u * 2.6f) + side * (0.26f * k + kick * u) + new Vector3(0, 0.05f + (run.Drifting ? 1.0f : 0.35f) * u * (1 - u) * 3, 0);
            Raylib.DrawBillboard(world.Camera, yard.Outdoors.Soft, p, 0.16f + 0.45f * u, new Color(246, 249, 255, (int)(190 * (1 - u))));
        }
        Raylib.EndBlendMode();
        Rlgl.EnableDepthMask();
    }

    // ================================================================ on screen

    public static string Clock(double seconds) => $"{(int)seconds}.{(int)(seconds * 10) % 10}";

    public void DrawHud(UiCanvas ui, SledRun run, string hint, int best, float hintAlpha)
    {
        ui.FillRounded(10, 10, 150, 58, Palette.WithAlpha(Palette.Ink, 205), 0.25f);
        ui.Text("TIME", 22, 16, 13, Palette.Ice);
        ui.Text(Clock(run.Seconds), 22, 30, 32, Palette.Snow);
        if (best > 0) ui.Text($"best {best / 100.0:0.0}", 150, 16, 13, Palette.Shade(Palette.Snow, 0.7f), Align.Right);

        ui.FillRounded(800, 10, 150, 58, Palette.WithAlpha(Palette.Ink, 205), 0.25f);
        TokenIcon(ui, 822, 39, 13);
        ui.Text($"{run.Tokens}", 842, 24, 28, Palette.Gold);
        ui.Text($"gates {run.GatesPassed}/{run.Course.Data.Gates.Count}", 940, 46, 13, Palette.Ice, Align.Right);
        if (run.GateStreak > 1) ui.Text($"x{run.GateStreak}", 940, 18, 20, Palette.Snow, Align.Right);

        // Speed, as a candy-striped bar that fills.
        float f = (float)Math.Clamp(run.Speed / 26, 0, 1);
        const float bx = 340, by = 500, bw = 280, bh = 16;
        ui.FillRounded(bx - 3, by - 3, bw + 6, bh + 6, Palette.WithAlpha(Palette.Ink, 205), 0.6f);
        for (int i = 0; i < 28; i++)
            if ((i + 1) / 28f <= f) ui.Fill(bx + i * bw / 28, by, bw / 28 - 1, bh, i % 4 < 2 ? Festive.CaneRed : Palette.Snow);
        ui.Text($"{run.Speed * 5:0} jingles an hour", bx + bw / 2, by - 24, 16, Palette.Snow, Align.Center);
        if (run.Drifting)
        {
            bool ready = run.DriftSeconds >= 0.6;
            ui.Text(ready ? "LET GO FOR A SHOVE!" : "DRIFT...", 480, 440, 20, ready ? Palette.Gold : Palette.Ice, Align.Center);
        }
        if (run.DazedLeft > 0) ui.Text("PFFT! SNOW IN THE FACE!", 480, 180, 26, Palette.Snow, Align.Center);
        if (hintAlpha > 0)
        {
            float w = ui.MeasureText(hint, 15) + 26;
            ui.FillRounded(480 - w / 2, 84, w, 26, Palette.WithAlpha(Palette.Ink, (byte)(205 * hintAlpha)), 0.5f);
            ui.Text(hint, 480, 89, 15, Palette.WithAlpha(Palette.Snow, (byte)(255 * hintAlpha)), Align.Center);
        }
    }

    /// <summary>A gift token: a little wrapped present.</summary>
    public static void TokenIcon(UiCanvas ui, float cx, float cy, float r)
    {
        ui.FillRounded(cx - r * 0.85f, cy - r * 0.55f, r * 1.7f, r * 1.4f, Palette.Berry, 0.15f);
        ui.Fill(cx - r * 0.2f, cy - r * 0.55f, r * 0.4f, r * 1.4f, Palette.Gold);
        ui.Fill(cx - r * 0.85f, cy - r * 0.05f, r * 1.7f, r * 0.34f, Palette.Gold);
        foreach (int s in new[] { -1, 1 })
            ui.Triangle(new Vector2(cx, cy - r * 0.5f), new Vector2(cx + s * r * 0.75f, cy - r * 1.15f), new Vector2(cx + s * r * 0.85f, cy - r * 0.55f), Palette.Gold);
    }
}
