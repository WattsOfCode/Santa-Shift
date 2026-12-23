using System.Numerics;
using Raylib_cs;
using SantaShift.Core.Content;
using SantaShift.Core.Models;
using SantaShift.Core.Rules;
using SantaShift.Game.App;
using SantaShift.Game.Services;
using SantaShift.Game.Views.UI;

namespace SantaShift.Game.Views.World;

/// <summary>
/// The helper elves on the workshop floor: each in the vest and hat of its job, carrying what the rules say it carries, with a
/// name tag, a picture over its head when something is wrong, and a mutter now and then. Reads the state; never changes it.
/// </summary>
public sealed class HelperView(GameContent content, IAssetLibrary assets, WorldSpace world, ItemView items)
{
    private sealed class Look
    {
        public required ElfFigure Figure { get; init; }
        public Point2 Last, Now;
        public float Yaw;
        public string? Line;
        public double LineEnds, NextIdle;
    }

    private readonly Dictionary<Helper, Look> _looks = new();
    private readonly Random _random = new();

    /// <summary>Hat colours by job: with the vest, a helper's job can be told from across the room.</summary>
    public static Color HatOf(HelperRole role) => role switch
    {
        HelperRole.Runner => Palette.Hex("#3F7FB5"),
        HelperRole.Ribbon => Palette.Hex("#D9588A"),
        _ => Palette.Hex("#D8A13A"),
    };

    public static string VestOf(HelperRole role) => role switch
    {
        HelperRole.Runner => "elf_vest_runner.glb",
        HelperRole.Ribbon => "elf_vest_ribbon.glb",
        _ => "elf_vest_stocker.glb",
    };

    private Look LookOf(Helper h)
    {
        if (_looks.TryGetValue(h, out var look)) return look;
        look = new Look { Figure = new ElfFigure(assets) { Hat = HatOf(h.Role) }, Last = h.Position, Now = h.Position, NextIdle = Raylib.GetTime() + 8 + _random.NextDouble() * 20 };
        look.Figure.Worn.Add((VestOf(h.Role), Color.White, WornOn.Chest));
        return _looks[h] = look;
    }

    /// <summary>Call once per simulation step, after it: frames in between draw helpers part of the way along.</summary>
    public void AfterStep(RunState state)
    {
        foreach (var h in state.Helpers)
        {
            var look = LookOf(h);
            (look.Last, look.Now) = (look.Now, h.Position);
        }
    }

    /// <summary>Has a helper say something from helpers.json for an occasion.</summary>
    public void Say(Helper h, string occasion)
    {
        if (content.Helpers.Lines.GetValueOrDefault(occasion) is not { Length: > 0 } lines) return;
        var look = LookOf(h);
        look.Line = lines[_random.Next(lines.Length)];
        look.LineEnds = Raylib.GetTime() + 3.4;
        look.NextIdle = look.LineEnds + 12 + _random.NextDouble() * 25;
    }

    private Vector3 At(Look look)
    {
        double t = FrameClock.StepFraction;
        return world.ToWorld(new Point2(look.Last.X + (look.Now.X - look.Last.X) * t, look.Last.Y + (look.Now.Y - look.Last.Y) * t));
    }

    public void Draw(RunState state)
    {
        float dt = Raylib.GetFrameTime();
        bool cocoa = state.Events.CocoaActive(state.Tick);
        foreach (var h in state.Helpers)
        {
            var look = LookOf(h);
            float wanted = MathF.Atan2((float)h.Facing.X, (float)h.Facing.Y) * 180f / MathF.PI;
            float diff = (wanted - look.Yaw) % 360;
            if (diff > 180) diff -= 360;
            if (diff < -180) diff += 360;
            look.Yaw += diff * Math.Min(1, dt * 11);

            var at = At(look);
            Raylib.DrawCylinder(at + new Vector3(0, 0.011f, 0), 0.3f, 0.3f, 0.01f, 14, Palette.Shadow);
            var activity = h.Working && h.Job?.Kind == HelperJobKind.FetchCoal ? ElfActivity.Shovelling : ElfActivity.None;
            look.Figure.InHand = cocoa ? AssetLibrary.MugModel : null;
            var pose = new ElfPose(h.Walking && !cocoa, activity, 0, Carrying: h.Carried != null && !h.Working, Cheering: h.Phase == HelperPhase.Panic,
                Gesture: cocoa ? ElfMoves.Drinking(Raylib.GetTime(), h.Name.Sum(c => c) * 31) : ElfGesture.None);
            if (!look.Figure.Draw(at, look.Yaw, pose, dt)) continue;
            if (h.Carried != null)
            {
                if (h.Working) // tying: the toy stands on the ribbon table in front of it
                {
                    var dir = Vector3.Normalize(new Vector3((float)h.Facing.X, 0, (float)h.Facing.Y) + new Vector3(0, 0, 1e-5f));
                    items.Draw(h.Carried, at + dir * 0.75f + new Vector3(0, 0.85f, 0), 0.9f, look.Yaw + 180);
                }
                else if (look.Figure.TryHoldPoint(at, look.Yaw, out var hand)) items.Draw(h.Carried, hand + new Vector3(0, 0.02f, 0), PlayerView.HeldScale, look.Yaw);
            }
            if (h.Dropped != null) items.Draw(h.Dropped, world.ToWorld(h.DroppedAt), 0.75f, 40);
        }
    }

    // ================================================================ over their heads (UI pass)

    public void DrawTags(UiCanvas ui, RunState state, Helper? selected)
    {
        double now = Raylib.GetTime();
        foreach (var h in state.Helpers)
        {
            var look = LookOf(h);
            var head = At(look) + new Vector3(0, 1.3f, 0);
            float distance = world.DistanceFromCamera(head);
            if (!world.InFront(head) || distance > 17) continue;
            var p = world.ToUi(head);
            float size = Math.Clamp(7.5f / distance, 0.55f, 1.15f);
            float y = p.Y;

            if (distance < 8 || h == selected)
            {
                float w = ui.MeasureText(h.Name, 13) + 14;
                ui.FillRounded(p.X - w / 2, y - 17, w, 17, h == selected ? Palette.Gold : Palette.WithAlpha(Palette.Ink, 190), 0.5f);
                ui.Text(h.Name, p.X, y - 15, 13, h == selected ? Palette.Ink : HatOf(h.Role), Align.Center);
                y -= 21;
            }
            if (h.Emote != HelperEmote.None) { DrawEmote(ui, h.Emote, p.X, y - 19 * size, size, now); y -= 42 * size; }

            if (look.Line == null && h.Emote == HelperEmote.None && now > look.NextIdle) Say(h, "idle");
            if (look.Line != null && now > look.LineEnds) look.Line = null;
            if (look.Line != null && distance < 13)
            {
                float left = (float)(look.LineEnds - now);
                SpeechBubble.Draw(ui, look.Line, p.X, y - 2, Math.Min(1, Math.Min((3.4f - left) * 7, left * 5)), 13);
            }
        }
    }

    /// <summary>
    /// The picture over a helper's head, in a round badge: a spinning question mark, a ringing alarm bell, a crossed-out memo,
    /// a heart, a mug or a bead of sweat. Shape first, colour second.
    /// </summary>
    public static void DrawEmote(UiCanvas ui, HelperEmote emote, float cx, float cy, float s, double time)
    {
        bool still = WorldEffects.ReducedMotion;
        float t = still ? 0 : (float)time;
        float bob = still ? 0 : MathF.Sin(t * 5) * 1.5f;
        cy += bob;
        var ring = emote switch
        {
            HelperEmote.Alarm => Palette.Berry, HelperEmote.Crossed => Palette.Berry, HelperEmote.Question => Palette.Gold,
            HelperEmote.Happy => Palette.Hex("#D9588A"), _ => Palette.Ice,
        };
        ui.Circle(cx, cy, 17 * s, ring);
        ui.Circle(cx, cy, 14 * s, Palette.Snow);
        switch (emote)
        {
            case HelperEmote.Question: // turns on its own axis like a sign on a string
                float turn = still ? 1 : MathF.Cos(t * 3.2f);
                float half = Math.Max(1.2f, 7 * MathF.Abs(turn)) * s;
                ui.TextRotated("?", cx, cy, 24 * s, turn * 14, Palette.Ink);
                ui.Fill(cx - half, cy + 10.5f * s, half * 2, 2 * s, Palette.WithAlpha(Palette.Ink, 40));
                break;
            case HelperEmote.Alarm:
                float swing = still ? 0 : 0.45f * MathF.Sin(t * 24);
                Vector2 R(float x, float y) => new(cx + (x * MathF.Cos(swing) - y * MathF.Sin(swing)) * s, cy + (x * MathF.Sin(swing) + y * MathF.Cos(swing)) * s);
                ui.Triangle(R(-9, 6), R(9, 6), R(0, -11), Palette.Gold);
                ui.Triangle(R(-9, 6), R(9, 6), R(6, -4), Palette.Gold);
                ui.Triangle(R(-9, 6), R(9, 6), R(-6, -4), Palette.Gold);
                ui.Circle(R(0, 8).X, R(0, 8).Y, 3 * s, Palette.Ink);
                foreach (int side in new[] { -1, 1 }) ui.Line(cx + side * 19 * s, cy - 6 * s, cx + side * 23 * s, cy - 9 * s, 2 * s, Palette.Berry);
                break;
            case HelperEmote.Crossed: // a memo with a line through it
                ui.FillRounded(cx - 6 * s, cy - 8 * s, 12 * s, 16 * s, Palette.Hex("#D9CFB8"), 0.15f);
                for (int i = 0; i < 3; i++) ui.Line(cx - 3.5f * s, cy + (-4 + i * 4) * s, cx + 3.5f * s, cy + (-4 + i * 4) * s, 1.4f * s, Palette.Ink);
                ui.Line(cx - 10 * s, cy + 10 * s, cx + 10 * s, cy - 10 * s, 3 * s, Palette.Berry);
                break;
            case HelperEmote.Happy:
                float beat = still ? 1 : 1 + 0.12f * MathF.Sin(t * 8);
                var pink = Palette.Hex("#D9588A");
                ui.Circle(cx - 3.7f * s * beat, cy - 2.5f * s, 4.8f * s * beat, pink);
                ui.Circle(cx + 3.7f * s * beat, cy - 2.5f * s, 4.8f * s * beat, pink);
                ui.Triangle(new(cx - 8.2f * s * beat, cy - 0.4f * s), new(cx + 8.2f * s * beat, cy - 0.4f * s), new(cx, cy + 9 * s * beat), pink);
                break;
            case HelperEmote.Cocoa:
                ui.FillRounded(cx - 7 * s, cy - 3 * s, 12 * s, 12 * s, Palette.Berry, 0.25f);
                ui.Circle(cx + 6.5f * s, cy + 3 * s, 3.6f * s, Palette.Berry);
                ui.Circle(cx + 6.5f * s, cy + 3 * s, 1.8f * s, Palette.Snow);
                for (int i = 0; i < 3; i++)
                    ui.Line(cx + (-5 + i * 4) * s, cy - 5 * s, cx + (-5 + i * 4 + 1.5f * MathF.Sin(t * 4 + i)) * s, cy - 10 * s, 1.6f * s, Palette.WithAlpha(Palette.Ink, 120));
                break;
            case HelperEmote.Sweat:
                for (int i = 0; i < 2; i++)
                {
                    float fall = still ? 0.3f : (t * 1.4f + i * 0.5f) % 1;
                    float x = cx + (i == 0 ? -4 : 5) * s, y = cy + (-6 + 10 * fall) * s;
                    ui.Circle(x, y + 2 * s, 3.6f * s, Palette.Hex("#5AA6D6"));
                    ui.Triangle(new(x - 3.2f * s, y + 0.8f * s), new(x + 3.2f * s, y + 0.8f * s), new(x, y - 6 * s), Palette.Hex("#5AA6D6"));
                }
                break;
        }
    }
}
