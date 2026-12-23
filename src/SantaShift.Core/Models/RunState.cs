namespace SantaShift.Core.Models;

public enum RunPhase { Playing, Paused, Results }

/// <summary>Everything about one shift. Rules change it; views only read it.</summary>
public sealed class RunState
{
    public GameMode Mode { get; init; }

    /// <summary>1 for the first shift of a run; later rounds have a higher quota and shorter deadlines.</summary>
    public int Round { get; init; } = 1;

    public RunPhase Phase { get; set; } = RunPhase.Playing;

    /// <summary>Children on this run's naughty list. Their orders want coal, not toys.</summary>
    public IReadOnlySet<string> NaughtyChildren { get; init; } = new HashSet<string>();

    /// <summary>Simulation steps completed. 60 ticks = 1 second.</summary>
    public long Tick { get; set; }

    // Player
    public Point2 PlayerPosition { get; set; }
    public Item? CarriedItem { get; set; }
    public CraftingAction? CraftingAction { get; set; }

    /// <summary>The bench minigame, while the elf is building a toy.</summary>
    public AssemblyState? Assembly { get; set; }

    /// <summary>Choosing a ribbon colour at the ribbon station, before tying.</summary>
    public RibbonPickState? RibbonPick { get; set; }

    /// <summary>The toy cart (built over the run; it only works once every part is on).</summary>
    public ToyCart Cart { get; init; } = new();

    // The winter update: helpers, the out tray and Santa's memos
    /// <summary>The helper elves on this shift.</summary>
    public List<Helper> Helpers { get; } = [];

    /// <summary>Finished toys and coal waiting on the out tray, oldest first.</summary>
    public List<Item> Tray { get; } = [];

    /// <summary>The stocker tops up a low (not empty) bin no sooner than this.</summary>
    public long NextTopUpTick { get; set; }

    public int HelperDelivered { get; set; }
    public int HelpersCalmed { get; set; }
    public int Botched { get; set; }

    /// <summary>This shift's rule changes in time order: the usual four, some swapped for memos from the second round.</summary>
    public List<SantaEvent> EventPlan { get; } = [];

    /// <summary>The rule changes that have started this shift, for the tavern's gossip.</summary>
    public List<SantaEventType> RuleShifts { get; } = [];

    /// <summary>The last press of use that did something (see <see cref="Content.Tuning.InteractDebounceSeconds"/>).</summary>
    public long LastInteractTick { get; set; } = long.MinValue / 4;

    /// <summary>
    /// The move keys were already held when the elf started its work here, so they don't count as walking off until they
    /// are let go (or the start of the work would cancel it).
    /// </summary>
    public bool MoveLocked { get; set; }

    /// <summary>Ribbon taken from each colour's spare spools lately, for the rack (it restocks itself; ribbon never runs out).</summary>
    public Dictionary<string, double> RibbonUsed { get; } = new();

    public const int RibbonRackSpools = 6;

    /// <summary>Spare spools of a colour still on the rack, 1 to <see cref="RibbonRackSpools"/>.</summary>
    public int RibbonSpools(string colour) =>
        Math.Clamp(RibbonRackSpools - (int)Math.Ceiling(RibbonUsed.GetValueOrDefault(colour) - 0.001), 1, RibbonRackSpools);

    public void UseRibbon(string? colour, Content.Tuning t)
    {
        if (colour != null && t.FindRibbon(colour) != null)
            RibbonUsed[colour] = Math.Min(RibbonRackSpools - 1, RibbonUsed.GetValueOrDefault(colour) + 1);
    }

    /// <summary>True while the elf is busy at a station (building, choosing or tying a ribbon, shovelling).</summary>
    public bool IsWorking => CraftingAction != null || Assembly != null || RibbonPick != null;

    /// <summary>The Christmas Spirit meter (0 to <see cref="SpiritTuning.Max"/>), carried over from earlier rounds.</summary>
    public double Spirit { get; set; } = 100;

    /// <summary>True when the shift ended early because the spirit ran out.</summary>
    public bool SpiritOut { get; set; }

    /// <summary>Lumps of coal delivered to naughty children this shift.</summary>
    public int CoalDelivered { get; set; }

    /// <summary>The guided first round: arrows lead the way and the first orders are arranged as a lesson.</summary>
    public bool Tutorial { get; init; }

    /// <summary>The guided orders so far (ids), up to <see cref="Content.TutorialTuning.Orders"/>.</summary>
    public HashSet<int> TutorialOrderIds { get; } = [];

    /// <summary>The perks picked so far this run, combined.</summary>
    public RunModifiers Modifiers { get; init; } = RunModifiers.None;
    public bool RecyclePromptOpen { get; set; }

    /// <summary>The elf has pressed use at the punch clock once: pressing again ends the shift, moving away cancels.</summary>
    public bool PunchPromptOpen { get; set; }

    /// <summary>True when the elf punched out at the clock before the shift's time was up.</summary>
    public bool PunchedOut { get; set; }

    /// <summary>Ticks left on the shift clock when the elf punched out (0 when the shift ran its course).</summary>
    public long TicksLeftAtPunchOut { get; set; }

    // Kit bins
    /// <summary>True when kit bins hold limited stock (the room has a supply sled). Otherwise bins never run out.</summary>
    public bool LimitedKits { get; init; }

    /// <summary>Kits left in each bin, by toy id (only used when <see cref="LimitedKits"/>).</summary>
    public Dictionary<string, int> KitStock { get; } = new();

    /// <summary>Kits left in the bin for a toy, or null if bins are unlimited.</summary>
    public int? KitsLeft(string toyId) => LimitedKits ? KitStock.GetValueOrDefault(toyId) : null;

    // Orders
    public List<Order> LiveOrders { get; } = new();
    public List<Order> ClosedOrders { get; } = new();
    public int NextSpawnIndex { get; set; }

    /// <summary>When each planned letter arrives (ticks), from <see cref="Content.Tuning.SpawnTicksFor"/>.</summary>
    public long[] SpawnTicks { get; set; } = [];

    /// <summary>When the last letter arrived (early letters keep a gap from it).</summary>
    public long LastSpawnTick { get; set; } = long.MinValue / 4;

    /// <summary>A rush shift: every order created is RUSH (see <see cref="Content.RoundTuning.IsRushShift"/>).</summary>
    public bool RushShift { get; init; }

    /// <summary>The toy that has just had its ribbon tied, while the elf is still at the ribbon station.</summary>
    public int? FreshRibbonRevision { get; set; }
    public int OrdersCreated { get; set; }
    public int SkippedSpawns { get; set; }
    public Dictionary<string, int> LetterCursor { get; } = new();

    /// <summary>
    /// Who writes in this shift, decided when it starts: the toy, letter and naughty flag of the n-th order created. Santa
    /// stocks the kit bins from it once, at the start; nothing tops them up during the shift except supply crates.
    /// </summary>
    public List<PlannedOrder> OrderPlan { get; } = new();

    // Results
    public int Delivered { get; set; }
    public int Missed { get; set; }
    public int Unfinished { get; set; }
    public int Score { get; set; }
    public int Streak { get; set; }
    public int BestStreak { get; set; }
    public bool QuotaMetAnnounced { get; set; }

    public EventState Events { get; } = new();

    private int _nextId = 1;

    /// <summary>IDs increase within a run and restart with each new RunState.</summary>
    public int NextId() => _nextId++;
}

/// <summary>
/// One entry of a shift's <see cref="RunState.OrderPlan"/>: what the n-th order will ask for, including the toy variant
/// (null = the plain toy; never set for a naughty child, who gets coal).
/// </summary>
public sealed record PlannedOrder(string ToyId, ChildLetter? Letter, bool Naughty, string? Variant = null);
