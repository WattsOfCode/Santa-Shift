namespace SantaShift.Core.Models;

/// <summary>
/// What a helper elf does. Runner: ships finished toys and coal from the out tray. Ribbon: ties the ribbons that toys on
/// the tray still need. Stocker: restocks bins that run dry and shovels coal for naughty children.
/// </summary>
public enum HelperRole { Runner, Ribbon, Stocker }

/// <summary>
/// A helper's state. The working loop is Idle, EvaluateNeeds, GoToSource, PerformAction, CarryTarget, Deliver; one of
/// Santa's rule changes can interrupt it with Panic (running about) or Confused (standing there, or doing the job the old
/// way) until it passes or the player sets them straight.
/// </summary>
public enum HelperPhase { Idle, EvaluateNeeds, GoToSource, PerformAction, CarryTarget, Deliver, Panic, Confused }

/// <summary>The picture floating over a helper's head.</summary>
public enum HelperEmote { None, Question, Alarm, Crossed, Happy, Cocoa, Sweat }

/// <summary>A helper on the run's crew: its name and job.</summary>
public sealed record HelperSpec(string Name, HelperRole Role);

/// <summary>A helper elf during a shift. <see cref="Rules.HelperSystem"/> changes it; views only read it.</summary>
public sealed class Helper
{
    public required HelperSpec Spec { get; init; }
    public HelperRole Role => Spec.Role;
    public string Name => Spec.Name;

    public Point2 Position { get; set; }

    /// <summary>Where it stands when there is nothing to do.</summary>
    public Point2 Home { get; init; }

    /// <summary>The way it faces: a floor direction (not normalised to anything when standing).</summary>
    public (double X, double Y) Facing { get; set; } = (0, 1);

    /// <summary>True if it moved this step (for the walk animation).</summary>
    public bool Walking { get; set; }

    public HelperPhase Phase { get; set; } = HelperPhase.Idle;

    /// <summary>When the current pause, action, panic or confusion ends.</summary>
    public long PhaseEndTick { get; set; }

    /// <summary>What it is carrying, or null.</summary>
    public Item? Carried { get; set; }

    /// <summary>An item it dropped in a panic, lying at <see cref="DroppedAt"/> until it picks it up again.</summary>
    public Item? Dropped { get; set; }
    public Point2 DroppedAt { get; set; }

    /// <summary>The job in hand (see <see cref="HelperJob"/>), or null.</summary>
    public HelperJob? Job { get; set; }

    /// <summary>Corner points still to walk through; the last is the destination.</summary>
    public Queue<Point2> Route { get; } = new();

    public HelperEmote Emote { get; set; }
    public long EmoteEndTick { get; set; }

    /// <summary>
    /// Ribbon elf: the colour it keeps tying because it missed Santa's memo, or null when it reads the letters properly.
    /// Stocker: the toy whose bin it keeps filling. Cleared when the player sets it straight or the rule change ends.
    /// </summary>
    public string? StuckOn { get; set; }

    /// <summary>The player can set this helper straight with the use key (it is panicking, confused or stuck on an old rule).</summary>
    public bool NeedsHelp => StuckOn != null || Phase is HelperPhase.Panic or HelperPhase.Confused;

    /// <summary>The last ribbon colour it tied, so that is the one it gets stuck on.</summary>
    public string? LastColour { get; set; }

    /// <summary>True while it works with its hands at a station (tying, shovelling), for the animation.</summary>
    public bool Working { get; set; }
}

public enum HelperJobKind { ShipFromTray, TieRibbon, RestockBin, FetchCoal, PickUpDropped, ReturnToTray }

/// <summary>One errand: where from, where to, and which item or bin it is about.</summary>
public sealed record HelperJob(HelperJobKind Kind, string SourceStation, string TargetStation, int ItemRevision = 0, string? ToyId = null,
    string? Colour = null);

/// <summary>A named spot helpers walk through (waypoints.json, in game-world metres) and the spots it links to.</summary>
public sealed class Waypoint
{
    public string Id { get; init; } = "";
    public double X { get; init; }
    public double Z { get; init; }
    public string[] Links { get; init; } = [];
}
