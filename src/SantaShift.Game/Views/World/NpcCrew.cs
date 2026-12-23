using System.Numerics;
using Raylib_cs;
using SantaShift.Core.Models;
using SantaShift.Core.Rules;
using SantaShift.Game.Services;
using SantaShift.Game.Views.UI;

namespace SantaShift.Game.Views.World;

/// <summary>Draws the elves on their rounds in one place (see <see cref="NpcRounds"/>), acting out whatever each has stopped to do.</summary>
public sealed class NpcCrew(IAssetLibrary assets, NpcRounds rounds)
{
    private readonly Dictionary<Walker, ElfFigure> _figures = new();
    private readonly Dictionary<Walker, int> _swings = new();

    public NpcRounds Rounds => rounds;

    /// <summary>The figure for one of them: its hat, size and anything it wears.</summary>
    public ElfFigure Figure(Walker npc)
    {
        if (_figures.TryGetValue(npc, out var figure)) return figure;
        figure = new ElfFigure(assets) { Scale = (float)npc.Spec.Size };
        if (npc.Spec.Hat != "") figure.Hat = Palette.Hex(npc.Spec.Hat);
        return _figures[npc] = figure;
    }

    public static Vector3 At(Walker npc) => new((float)npc.X, (float)npc.Y, (float)npc.Z);

    /// <summary>Just over somebody's hat, for a speech bubble.</summary>
    public static Vector3 Head(Walker npc) => At(npc) + new Vector3(0, 1.45f * (float)npc.Spec.Size, 0);

    /// <param name="ground">How high the ground is at x, z (the snow); null indoors.</param>
    /// <param name="skip">Those drawn by somebody else (Mrs Claus).</param>
    public void Draw(double time, float dt, Func<double, double, double>? ground = null, string? skip = null)
    {
        foreach (var npc in rounds.All)
        {
            if (npc.Hidden || (skip != null && npc.Spec.Id == skip)) continue;
            var at = At(npc);
            float under = ground == null ? 0 : (float)ground(npc.X, npc.Z);
            at.Y += under;
            float size = (float)npc.Spec.Size, yaw = (float)npc.Yaw;
            if (npc.Y == 0) Raylib.DrawCylinder(at + new Vector3(0, 0.035f, 0), 0.3f * size, 0.3f * size, 0.01f, 12, Palette.Shadow);
            var figure = Figure(npc);
            double busy = npc.Busy;
            var (activity, gesture) = (ElfActivity.None, ElfGesture.None);
            figure.InHand = null;
            if (npc.Y > 0 && npc.Doing != "") (activity, gesture) = (npc.Doing == "lounge" ? ElfActivity.Lounging : ElfActivity.Sitting, ElfMoves.Sitting(busy, figure.GetHashCode()));
            switch (npc.Doing)
            {
                case "drink": (figure.InHand, gesture) = (AssetLibrary.MugModel, ElfMoves.Drinking(busy, figure.GetHashCode())); break;
                case "warm": gesture = busy % 9 < 6 ? ElfGesture.Rub : ElfGesture.None; break;
                case "play": (gesture, yaw) = (ElfGesture.Keys, yaw + 4 * MathF.Sin((float)time * 2.2f)); break;
                case "hammer": activity = ElfActivity.Hammering; Swing(npc, busy, 1.1); break;
                case "throw": activity = ElfActivity.Throwing; Swing(npc, busy, 2.4); break;
                case "shovel": if (busy % 2.1 < 1.75) activity = ElfActivity.Shovelling; break;
                case "dance": activity = ElfActivity.Dancing; yaw += busy % 8.5 > 7.4 ? (float)(busy % 8.5 - 7.4) / 1.1f * 360 : 0; break; // a twirl now and then
                case "cheer": gesture = busy % 6 < 3 ? ElfGesture.Cheer : ElfGesture.Clap; break;
                case "clap": gesture = busy % 8 < 6.4 ? ElfGesture.Clap : ElfGesture.Laugh; break;
                case "laugh": gesture = busy % 7 < 2.6 ? ElfGesture.Laugh : ElfGesture.Talk; break;
                case "talk": gesture = (busy % 11) switch { < 6.4 => ElfGesture.Talk, < 8 => ElfGesture.None, < 9.8 => ElfGesture.Laugh, _ => ElfGesture.None }; break;
                case "think": gesture = busy % 10 < 8 ? ElfGesture.Think : ElfGesture.None; break;
                case "wave": gesture = busy % 6 < 2.4 ? ElfGesture.Wave : ElfGesture.None; break;
                case "stretch": gesture = busy % 8 < 3 ? ElfGesture.Stretch : ElfGesture.None; break;
                case "look": yaw += 16 * MathF.Sin((float)busy * 0.8f); gesture = busy % 14 is > 5 and < 9.5 ? ElfGesture.Think : ElfGesture.None; break;
                case "ride": (at.Y, gesture) = (at.Y + 0.05f * MathF.Sin((float)time * 3.4f), busy % 7 < 2 ? ElfGesture.Cheer : ElfGesture.None); break;
            }
            figure.Draw(at, yaw, new ElfPose(npc.Walking, activity, _swings.GetValueOrDefault(npc), Carrying: npc.Loaded, Gesture: gesture), dt);
            if (npc.Loaded && figure.TryHoldPoint(at, yaw, out var hand) && assets.TryGetModel(Parcels[(npc.Spec.Id.Length + npc.Spec.Hat.Length) % Parcels.Length], out var parcel))
                Raylib.DrawModelEx(parcel, hand, Vector3.UnitY, yaw, new Vector3(0.75f * size), Color.White);
        }
    }

    private static readonly string[] Parcels = ["toy_bear.glb", "toy_train.glb", "toy_boat.glb"];

    private void Swing(Walker npc, double busy, double every) => _swings[npc] = (int)(busy / every);
}

/// <summary>What elves do with their hands, moment to moment, so that no two in a room do the same thing at the same time.</summary>
public static class ElfMoves
{
    private static readonly (ElfGesture Way, double Seconds)[] Sips =
        [(ElfGesture.Drink, 1.4), (ElfGesture.Blow, 3.2), (ElfGesture.Gulp, 2.65), (ElfGesture.Slurp, 2.8), (ElfGesture.Toast, 2.45)];

    private static int Pick(long turn, int who, int of) => (int)(((uint)(turn * 7919 + who * 104729L) * 2654435761u >> 8) % (uint)of);

    /// <summary>With a mug in hand: a sip every so often, each in a different way, and sometimes a laugh or a story between.</summary>
    public static ElfGesture Drinking(double time, int who)
    {
        who = Math.Abs(who % 9973);
        double cycle = 6.4 + who % 5 * 0.7;
        time += who % 101 * 0.37;
        long turn = (long)(time / cycle);
        double at = time - turn * cycle;
        var (way, seconds) = Sips[Pick(turn, who, Sips.Length)];
        if (at < seconds) return way;
        return at > 4.2 && at < cycle - 0.4 ? Pick(turn, who + 1, 6) switch { 0 => ElfGesture.Laugh, 1 => ElfGesture.Talk, _ => ElfGesture.None } : ElfGesture.None;
    }

    /// <summary>Sitting with nothing to hold.</summary>
    public static ElfGesture Sitting(double time, int who)
    {
        who = Math.Abs(who % 9973);
        time += who % 101 * 0.41;
        long turn = (long)(time / 5.2);
        return time - turn * 5.2 > 3 ? ElfGesture.None : Pick(turn, who, 7) switch { 0 => ElfGesture.Think, 1 => ElfGesture.Stretch, 2 => ElfGesture.Talk, 3 => ElfGesture.Rub, 4 => ElfGesture.Wave, _ => ElfGesture.None };
    }
}
