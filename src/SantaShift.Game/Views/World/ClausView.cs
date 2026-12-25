using System.Numerics;
using Raylib_cs;
using SantaShift.Core.Rules;
using SantaShift.Game.Services;

namespace SantaShift.Game.Views.World;

/// <summary>A character in pieces (tools/blender/puppets.py): draws parts on a moving body, and bends arms so the hands reach where they should.</summary>
public sealed class Puppet(IAssetLibrary assets)
{
    private Matrix4x4 _body = Matrix4x4.Identity;

    /// <summary>Places the body: turned, leaning (degrees forward and to the side) and stretched a little by a breath.</summary>
    public void Stand(Vector3 at, float yaw, float lean = 0, float sway = 0, float breath = 1)
    {
        _body = Raymath.MatrixMultiply(Raymath.MatrixScale(1, breath, 1), Raymath.MatrixMultiply(Raymath.MatrixRotateZ(Rad(sway)), Raymath.MatrixRotateX(Rad(lean))));
        _body = Raymath.MatrixMultiply(_body, Raymath.MatrixMultiply(Raymath.MatrixRotateY(Rad(yaw)), Raymath.MatrixTranslate(at.X, at.Y, at.Z)));
    }

    private static float Rad(float degrees) => degrees * MathF.PI / 180;

    public void Part(string model, Vector3 at, float pitch = 0, float turn = 0, float roll = 0, float scale = 1)
    {
        var m = Raymath.MatrixMultiply(Raymath.MatrixScale(scale, scale, scale), Raymath.MatrixMultiply(Raymath.MatrixRotateZ(Rad(roll)), Raymath.MatrixMultiply(Raymath.MatrixRotateX(Rad(pitch)), Raymath.MatrixRotateY(Rad(turn)))));
        Draw(model, Raymath.MatrixMultiply(m, Raymath.MatrixTranslate(at.X, at.Y, at.Z)));
    }

    private void Draw(string name, Matrix4x4 local)
    {
        if (!assets.TryGetModel(name, out var model)) return;
        model.Transform = Raymath.MatrixMultiply(model.Transform, Raymath.MatrixMultiply(local, _body));
        Direct.DrawModel(model, Vector3.Zero, 1, Color.White);
    }

    /// <summary>A model drawn from one point towards another: its own "up" lies along the line.</summary>
    private void Along(string name, Vector3 from, Vector3 to)
    {
        var turn = Raymath.QuaternionToMatrix(Raymath.QuaternionFromVector3ToVector3(Vector3.UnitY, Vector3.Normalize(to - from)));
        Draw(name, Raymath.MatrixMultiply(turn, Raymath.MatrixTranslate(from.X, from.Y, from.Z)));
    }

    /// <summary>An arm from the shoulder to a hand's place, the elbow bent towards <paramref name="elbow"/>.</summary>
    /// <param name="upper">The upper arm's length; <paramref name="fore"/> runs from the elbow to the middle of the hand.</param>
    public void Arm(string upperModel, string foreModel, Vector3 shoulder, Vector3 hand, Vector3 elbow, float upper, float fore)
    {
        var reach = hand - shoulder;
        float d = Math.Clamp(reach.Length(), MathF.Abs(upper - fore) + 0.02f, upper + fore - 0.005f);
        var dir = Vector3.Normalize(reach);
        float along = (upper * upper - fore * fore + d * d) / (2 * d), out2 = upper * upper - along * along;
        var side = elbow - dir * Vector3.Dot(elbow, dir);
        var joint = shoulder + dir * along + Vector3.Normalize(side) * MathF.Sqrt(Math.Max(0, out2));
        Along(upperModel, shoulder, joint);
        Along(foreModel, joint, shoulder + dir * d);
    }
}

/// <summary>
/// Santa in his armchair and Mrs Claus about the house. Santa has a routine a minute long: cocoa, then the List (it unrolls down his knees and away
/// across the rug while he ticks names off), then a stroke of the beard and forty winks. Mrs Claus does her rounds (NpcRounds).
/// </summary>
public sealed class ClausView(IAssetLibrary assets)
{
    private readonly Puppet _santa = new(assets), _mrs = new(assets);

    private const float Routine = 62;
    private float _clock = 9; // the cocoa first, and the List soon after the player walks in

    /// <summary>Debug builds: starts Santa's minute somewhere else.</summary>
    public static float? DebugClock;

    // His right is at +x when he faces +z... seen from the front, the mug is on the right of the picture.
    private static readonly Vector3 MugRest = new(0.40f, 1.17f, 0.66f), LeftRest = new(-0.60f, 1.13f, 0.52f), ArmRest = new(0.63f, 1.19f, 0.36f);
    private static readonly Vector3 Lips = new(0.13f, 1.71f, 0.60f), HoldList = new(-0.27f, 1.40f, 0.86f), Write = new(0.14f, 1.33f, 0.92f), Beard = new(-0.10f, 1.50f, 0.58f);

    private static float Smooth(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }

    /// <summary>A value that moves smoothly from key to key.</summary>
    private static Vector3 Track(float t, ReadOnlySpan<(float At, Vector3 V)> keys)
    {
        for (int i = 1; i < keys.Length; i++)
            if (t < keys[i].At) return Vector3.Lerp(keys[i - 1].V, keys[i].V, Smooth((t - keys[i - 1].At) / (keys[i].At - keys[i - 1].At)));
        return keys[^1].V;
    }

    /// <param name="player">Where the player stands: he looks up when they come near.</param>
    public void DrawSanta(Vector3 chair, float yaw, bool talking, Vector3 player, float dt, float time)
    {
        if (DebugClock is { } start) (_clock, DebugClock) = (start, null);
        if (!talking) _clock = (_clock + dt) % Routine;
        float s = _clock;

        // Hands. 0-16 cocoa; 16-40 the List; 40-49 cocoa and the beard; 50-60 forty winks.
        ReadOnlySpan<(float, Vector3)> right = [(0, MugRest), (3.4f, MugRest), (4.6f, Lips), (6.0f, Lips), (7.2f, MugRest), (12, MugRest), (13.1f, Lips), (14.2f, Lips), (15.2f, MugRest),
            (16.6f, ArmRest), (17.1f, ArmRest), (18.4f, Write), (36.5f, Write), (38.2f, ArmRest), (38.8f, ArmRest), (40, MugRest), (61, MugRest)];
        ReadOnlySpan<(float, Vector3)> left = [(0, LeftRest), (17, LeftRest), (18.4f, HoldList), (36.8f, HoldList), (38.4f, LeftRest), (42, LeftRest), (43.2f, Beard), (47.5f, Beard), (48.8f, LeftRest)];
        var r = Track(s, right);
        var l = Track(s, left);
        bool reading = s is > 18.4f and < 36.5f, mugInHand = s is < 16.9f or > 38.5f;
        if (reading) // down the names, a quick tick at each
        {
            float beat = time % 1.9f;
            r += new Vector3(-0.10f + 0.05f * MathF.Sin(time * 0.9f), -0.05f * Smooth(((s - 19) % 6) / 6) * 2, 0);
            if (beat < 0.34f) r += new Vector3(0.05f * MathF.Sin(beat / 0.34f * MathF.PI), 0.05f * MathF.Sin(beat / 0.34f * MathF.Tau), 0);
        }
        if (s is > 43.2f and < 47.5f) l.Y += 0.09f * MathF.Sin((s - 43.2f) * 2.9f); // stroking the beard

        // The head: over the page, up to sip, round to a visitor, and slowly down for the nap.
        float sip = Math.Max(Smooth((s - 4) / 0.8f) * Smooth((6.6f - s) / 0.8f), Smooth((s - 12.6f) / 0.7f) * Smooth((14.8f - s) / 0.7f));
        float page = Smooth((s - 18) / 1.2f) * Smooth((37 - s) / 1.2f), nap = Smooth((s - 50) / 3) * Smooth((60.3f - s) / 0.5f);
        var to = player - chair;
        float visitor = Math.Clamp(Turned(MathF.Atan2(to.X, to.Z) * 57.3f - yaw), -42, 42) * (to.Length() < 4 ? 1 : 0) * (1 - page * 0.85f) * (1 - nap);
        _look += (visitor - _look) * Math.Min(1, dt * 3.5f);
        float pitch = -7 * sip + 17 * page + 23 * nap + 1.5f * MathF.Sin(time * 0.7f), turn = _look + page * 7 * MathF.Sin(time * 0.9f), roll = 6 * nap;
        if (reading && s % 7 < 0.9f) turn += 9 * MathF.Sin(s % 7 / 0.9f * MathF.Tau); // hm. No.
        float shake = 0;
        if (talking)
        {
            shake = 0.018f * MathF.Sin(time * 17);
            pitch = -4 + 5 * MathF.Sin(time * 5.1f);
            turn = _look;
            if (mugInHand) r = Vector3.Lerp(r, MugRest + new Vector3(0.06f * MathF.Sin(time * 3), 0.05f + 0.05f * MathF.Sin(time * 4.3f), 0), 0.7f);
        }

        float breath = 1 + (0.008f + 0.012f * nap) * MathF.Sin(time * (1.7f - 0.6f * nap));
        _santa.Stand(chair + new Vector3(0, shake, 0), yaw + (talking ? 2 * MathF.Sin(time * 2.3f) : 0), breath: breath);
        _santa.Part("santa_figure.glb", Vector3.Zero);
        _santa.Part("santa_head.glb", new Vector3(0, 1.72f, 0), pitch, turn, roll);
        _santa.Arm("santa_upper.glb", "santa_fore.glb", new Vector3(0.42f, 1.60f, -0.10f), r, new Vector3(1, -0.7f, -0.2f), 0.516f, 0.60f);
        _santa.Arm("santa_upper.glb", "santa_fore.glb", new Vector3(-0.42f, 1.60f, -0.10f), l, new Vector3(-1, -0.7f, -0.2f), 0.516f, 0.60f);
        _santa.Part("santa_mug.glb", mugInHand ? r + new Vector3(-0.02f, 0.03f, 0.09f) : new Vector3(0.63f, 1.18f, 0.44f), pitch: mugInHand ? -34 * sip : 0, turn: 200);

        float list = Smooth((s - 17.8f) / 0.7f) * Smooth((37.6f - s) / 0.6f);
        if (list <= 0.02f) return;
        // How much of it is out: a hand's breadth, then all of it, and wound in again at the end.
        float length = 0.3f + 3.5f * Smooth((s - 18.6f) / 4.2f) * Smooth((36.6f - s) / 2.6f);
        DrawList(length, list);
        if (reading) _santa.Part("santa_quill.glb", r + new Vector3(-0.08f, -0.07f, 0.07f), turn: 200);
    }

    // The way the List falls: held up to read, over the knees, down to the rug and away (y, z in front of him).
    private static readonly Vector2[] Fall = [new(1.56f, 0.90f), new(1.30f, 0.99f), new(1.06f, 1.02f), new(0.93f, 1.16f), new(0.62f, 1.44f), new(0.20f, 1.56f), new(0.05f, 1.68f), new(0.035f, 1.90f), new(0.035f, 6)];

    private void DrawList(float length, float scale)
    {
        const float piece = 0.14f;
        var at = Fall[0];
        int leg = 0;
        for (float done = 0; done < length; done += piece)
        {
            // Along the fall by one piece.
            var from = at;
            float left = piece;
            while (leg < Fall.Length - 1 && Vector2.Distance(at, Fall[leg + 1]) < left) { left -= Vector2.Distance(at, Fall[leg + 1]); at = Fall[++leg]; }
            if (leg < Fall.Length - 1) at += Vector2.Normalize(Fall[leg + 1] - at) * left;
            var mid = (from + at) / 2;
            float slope = MathF.Atan2(from.X - at.X, at.Y - from.Y) * 57.3f; // 90: hanging straight down
            _santa.Part("santa_page.glb", new Vector3(-0.02f + 0.03f * MathF.Sin(done * 2.2f), mid.X, mid.Y), pitch: slope, scale: scale);
        }
        _santa.Part("santa_roll.glb", new Vector3(-0.02f, at.X + 0.045f, at.Y + 0.03f), scale: scale);
        _santa.Part("santa_roll.glb", new Vector3(-0.02f, Fall[0].X + 0.02f, Fall[0].Y), scale: scale * 0.95f);
    }

    private float _look;

    private static float Turned(float d)
    {
        d %= 360;
        return d > 180 ? d - 360 : d < -180 ? d + 360 : d;
    }

    // ================================================================ Mrs Claus

    private float _mrsLook, _lean;
    private Vector3 _left = new(-0.25f, 1.02f, 0.46f), _right = new(0.25f, 1.02f, 0.46f);

    /// <param name="trayTable">Where the tray waits when she isn't carrying it.</param>
    public void DrawMrs(Walker npc, bool talking, Vector3 player, Vector3 trayTable, float dt, float time)
    {
        var at = new Vector3((float)npc.X, 0, (float)npc.Z);
        bool tray = npc.Doing is "offer" or "serve" || (npc.Doing == "" && (npc.Bound == "serve" || npc.Last == "serve"));
        float step = npc.Walking ? time * 7.5f : 0, lean = 0, pitch = 0;

        // Where the hands want to be; they get there smoothly.
        Vector3 l = new(-0.25f, 1.02f, 0.46f), r = new(0.25f, 1.02f, 0.46f);
        string? held = null;
        if (!tray)
        {
            (l, r) = npc.Walking
                ? (new Vector3(-0.36f, 0.86f, 0.10f + 0.12f * MathF.Sin(step)), new Vector3(0.36f, 0.86f, 0.10f - 0.12f * MathF.Sin(step)))
                : (new Vector3(-0.05f, 1.08f, 0.36f), new Vector3(0.05f, 1.08f, 0.36f));
            switch (npc.Doing)
            {
                case "stir":
                    (l, r) = (new(-0.33f, 0.98f, 0.14f), new Vector3(0.10f + 0.08f * MathF.Cos(time * 2.6f), 1.50f, 0.52f + 0.07f * MathF.Sin(time * 2.6f)));
                    (held, pitch) = ("mrs_spoon.glb", 10);
                    break;
                case "wash":
                    (l, r) = (new Vector3(-0.10f + 0.03f * MathF.Sin(time * 3), 1.05f, 0.47f), new Vector3(0.10f + 0.07f * MathF.Cos(time * 5), 1.07f, 0.47f + 0.06f * MathF.Sin(time * 5)));
                    (pitch, lean) = (16, 5);
                    break;
                case "dust":
                    (l, r) = (new(-0.33f, 0.98f, 0.14f), new Vector3(0.12f + 0.20f * MathF.Sin(time * 3.1f), 1.45f + 0.05f * MathF.Sin(time * 6.2f), 0.44f));
                    (held, pitch) = ("mrs_duster.glb", -8);
                    break;
                case "pet":
                    (l, r) = (new(-0.18f, 0.95f, 0.30f), new Vector3(0.08f, 0.72f + 0.02f * MathF.Sin(time * 3), 0.36f + 0.08f * MathF.Sin(time * 2.2f)));
                    (lean, pitch) = (24, 14);
                    break;
                case "admire": pitch = -16; break;
            }
        }
        float ease = Math.Min(1, dt * 7);
        (_left, _right) = (Vector3.Lerp(_left, l, ease), Vector3.Lerp(_right, r, ease));
        _lean += (lean - _lean) * Math.Min(1, dt * 4);
        var to = player - at;
        float look = npc.Doing is "stir" or "wash" or "pet" && !talking || to.Length() > 3.5f ? 0 : Math.Clamp(Turned(MathF.Atan2(to.X, to.Z) * 57.3f - (float)npc.Yaw), -50, 50);
        _mrsLook += (look - _mrsLook) * Math.Min(1, dt * 4);
        if (talking) pitch = 4 * MathF.Sin(time * 5.4f);

        Raylib.DrawCylinder(at + new Vector3(0, 0.03f, 0), 0.5f, 0.5f, 0.01f, 18, Palette.Shadow);
        _mrs.Stand(at + new Vector3(0, npc.Walking ? 0.022f * MathF.Abs(MathF.Sin(step)) : 0, 0), (float)npc.Yaw, _lean, npc.Walking ? 2.4f * MathF.Sin(step) : 0);
        _mrs.Part("mrs_claus.glb", Vector3.Zero);
        _mrs.Part("mrs_head.glb", new Vector3(0, 1.40f, 0), pitch, _mrsLook, npc.Doing == "admire" ? 5 * MathF.Sin(time * 0.5f) : 0);
        foreach (int s in new[] { -1, 1 }) _mrs.Part("mrs_foot.glb", new Vector3(0.13f * s, 0.02f + (npc.Walking ? 0.04f * Math.Max(0, MathF.Cos(step) * s) : 0), 0.20f + (npc.Walking ? 0.17f * MathF.Sin(step) * s : 0)));
        _mrs.Arm("mrs_upper.glb", "mrs_fore.glb", new Vector3(-0.24f, 1.28f, 0), _left, new Vector3(-1, -0.8f, -0.3f), 0.303f, 0.366f);
        _mrs.Arm("mrs_upper.glb", "mrs_fore.glb", new Vector3(0.24f, 1.28f, 0), _right, new Vector3(1, -0.8f, -0.3f), 0.303f, 0.366f);
        if (held != null) _mrs.Part(held, _right + new Vector3(0, 0, 0.02f), pitch: held == "mrs_duster.glb" ? 25 : 0);
        if (tray) _mrs.Part("mrs_tray.glb", (_left + _right) / 2 + new Vector3(0, 0.02f, 0.12f));
        else if (assets.TryGetModel("mrs_tray.glb", out var left)) Direct.DrawModelEx(left, trayTable, Vector3.UnitY, 90, Vector3.One, Color.White);
    }
}
