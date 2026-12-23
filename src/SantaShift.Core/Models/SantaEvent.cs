namespace SantaShift.Core.Models;

/// <summary>
/// RibbonWindow and Rush are the original pair. The rest are the memos Santa draws from the second round on:
/// RibbonColour (new orders all need a ribbon of one colour), ToyCraze (new orders all want one toy), CoalAudit (the next
/// two orders are coal), RetooledBench (the bench stops listing the combinations), CocoaBreak (deadlines stand still).
/// </summary>
public enum SantaEventType { RibbonWindow, Rush, RibbonColour, ToyCraze, CoalAudit, RetooledBench, CocoaBreak }

/// <summary>One of Santa's scheduled policy changes. Loaded from events.json (times in seconds).</summary>
public sealed class SantaEvent
{
    public string Id { get; init; } = "";
    public SantaEventType Type { get; init; }
    public double WarnAt { get; init; }
    public double StartAt { get; init; }

    /// <summary>
    /// The window includes StartAt and excludes EndAt. Ribbon windows need it; a rush event with it makes every order
    /// created in the window RUSH, and without it only the next order.
    /// </summary>
    public double? EndAt { get; init; }

    // Memos only (events.json > memos): they take over one of the shift's slots.
    /// <summary>How long it lasts, from the slot's start (0 = the slot's own length).</summary>
    public double Seconds { get; init; }

    /// <summary>The first round it can be drawn in, and the last (0 = no last round).</summary>
    public int FromRound { get; init; } = 2;
    public int ToRound { get; init; }

    public bool InRound(int round) => round >= FromRound && (ToRound <= 0 || round <= ToRound);

    public string? WarningCue { get; init; }
    public string? StartCue { get; init; }
}
