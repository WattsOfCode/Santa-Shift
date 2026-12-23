namespace SantaShift.Core.Models;

/// <summary>Santa's current policies during a run.</summary>
public sealed class EventState
{
    /// <summary>New orders need ribbons while the tick is below this value.</summary>
    public long RibbonWindowEndTick { get; set; } = -1;

    /// <summary>New orders are RUSH while the tick is below this value.</summary>
    public long RushWindowEndTick { get; set; } = -1;

    public bool RushActive(long tick) => tick < RushWindowEndTick;

    /// <summary>The next order actually created will be RUSH (a rush event with no end time).</summary>
    public bool PendingRush { get; set; }

    public HashSet<string> FiredEventIds { get; } = new();

    public bool RibbonActive(long tick) => tick < RibbonWindowEndTick;

    /// <summary>The memo in force (see <see cref="SantaEventType"/>) and when it ends, for the policy strip and the helpers.</summary>
    public SantaEventType? Memo { get; set; }
    public long MemoEndTick { get; set; } = -1;

    /// <summary>RibbonColour: every new order needs this ribbon until the memo ends.</summary>
    public string? DecreedColour { get; set; }

    /// <summary>ToyCraze: every new order wants this toy until the memo ends.</summary>
    public string? CrazeToy { get; set; }

    /// <summary>CoalAudit: this many of the next orders are coal, whoever wrote.</summary>
    public int CoalOrdersLeft { get; set; }

    public long BenchHiddenEndTick { get; set; } = -1;
    public long CocoaEndTick { get; set; } = -1;

    public bool MemoActive(SantaEventType type, long tick) => Memo == type && tick < MemoEndTick;
    public bool CocoaActive(long tick) => tick < CocoaEndTick;
}
