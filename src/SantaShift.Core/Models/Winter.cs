namespace SantaShift.Core.Models;

// Data for the winter break: the courtyard, the village, the tavern and what there is to do there. Everything outdoors is in
// game-world metres (x east, z south, y up), the same axes as the workshop, whose courtyard doors open onto the yard.

/// <summary>Everything about breaks, loaded from yard.json, tavern.json, advent.json and shop.json.</summary>
public sealed class WinterContent
{
    public YardLayout Yard { get; init; } = new();
    public SledData Sled { get; init; } = new();
    public RangeData Range { get; init; } = new();
    public TavernBook Tavern { get; init; } = new();
    public IReadOnlyList<AdventDoor> Advent { get; init; } = [];
    public IReadOnlyList<ShopItem> Shop { get; init; } = [];

    /// <summary>True when there is a yard to go out into.</summary>
    public bool HasYard => Yard.Spots.Count > 0;

    public ShopItem? Item(string? id) => id == null ? null : Shop.FirstOrDefault(i => i.Id == id);
}

/// <summary>Names helpers go by, and what they mutter (helpers.json).</summary>
public sealed class HelperBook
{
    /// <summary>Names in hiring order, by job.</summary>
    public Dictionary<HelperRole, string[]> Names { get; init; } = new();

    /// <summary>Speech bubbles by occasion: "idle", "rush", "ribbonColour"... (rule-change names), "calmed".</summary>
    public Dictionary<string, string[]> Lines { get; init; } = new();

    public string NameFor(HelperRole role, int n)
    {
        string[] names = Names.GetValueOrDefault(role) ?? [];
        return names.Length == 0 ? $"{role} {n + 1}" : n < names.Length ? names[n] : $"{names[n % names.Length]} {n / names.Length + 1}";
    }
}

// ================================================================ the yard

/// <summary>Somewhere the elf can use: a circle on the ground with a prompt.</summary>
public sealed class YardSpot
{
    public string Id { get; init; } = "";
    public double X { get; init; }
    public double Z { get; init; }
    public double Reach { get; init; } = 1.6;
    public string Label { get; init; } = "";

    /// <summary>"[use]  Punch in" and so on; {0}... are filled in by the game.</summary>
    public string Prompt { get; init; } = "";

    /// <summary>Height of its floating label (metres).</summary>
    public double LabelHeight { get; init; } = 2;
}

/// <summary>A model standing in the yard.</summary>
public sealed class YardProp
{
    public string Model { get; init; } = "";
    public double X { get; init; }
    public double Y { get; init; }
    public double Z { get; init; }
    public double Yaw { get; init; }
    public double Scale { get; init; } = 1;

    /// <summary>Only there once this village decoration has been bought (a shop.json id).</summary>
    public string? Needs { get; init; }
}

/// <summary>An elf about the village, standing or strolling between two points.</summary>
public sealed class YardElf
{
    public double X { get; init; }
    public double Z { get; init; }
    public double Yaw { get; init; }
    public double? ToX { get; init; }
    public double? ToZ { get; init; }
    public string Hat { get; init; } = "";

    /// <summary>Which of the tavern's chat topics it mutters about.</summary>
    public string Topic { get; init; } = "banter";
    public string? Needs { get; init; }
}

public sealed class YardLayout
{
    /// <summary>Where the elf may walk.</summary>
    public MetreRect Bounds { get; init; } = new();
    public MetrePoint Start { get; init; } = new();
    public double WalkSpeed { get; init; } = 5.4;
    public List<YardSpot> Spots { get; init; } = [];
    public List<YardProp> Props { get; init; } = [];
    public List<MetreBox> Colliders { get; init; } = [];
    public List<RoomLight> Lights { get; init; } = [];
    public List<YardElf> Elves { get; init; } = [];

    /// <summary>Where finished snowmen stand, in the order they are built (the oldest melts when all are taken).</summary>
    public List<MetrePoint> SnowmanSpots { get; init; } = [];

    /// <summary>Where there is clean snow to roll a snowball in.</summary>
    public MetreRect SnowPatch { get; init; } = new();

    public YardSpot? Spot(string id) => Spots.FirstOrDefault(s => s.Id == id);
}

// ================================================================ sledding

/// <summary>The sled run: a line of points down the hill (metres), its width, and what is on it by distance along it.</summary>
public sealed class SledData
{
    public List<double[]> Points { get; init; } = [];
    public double HalfWidth { get; init; } = 4.2;
    public List<SledFeature> Ramps { get; init; } = [];
    public List<SledFeature> Gates { get; init; } = [];
    public List<SledFeature> Tokens { get; init; } = [];
    public List<SledFeature> Rings { get; init; } = [];

    /// <summary>Drifts of deep snow to steer round.</summary>
    public List<SledFeature> Drifts { get; init; } = [];

    /// <summary>Finishing times for a gold, silver and bronze medal (seconds).</summary>
    public double[] MedalSeconds { get; init; } = [24, 28, 34];

    /// <summary>Tokens for a first gold, silver or bronze.</summary>
    public int[] MedalTokens { get; init; } = [10, 6, 3];
}

/// <summary>Something on the course: S metres down it, X metres right of its middle, H metres up.</summary>
public sealed class SledFeature
{
    public double S { get; init; }
    public double X { get; init; }
    public double H { get; init; }

    /// <summary>Gates: half the gap between the poles.</summary>
    public double W { get; init; } = 1.5;
}

// ================================================================ snowball range

public sealed class RangeData
{
    public double Seconds { get; init; } = 40;

    /// <summary>Where the thrower stands (metres) and which way is downrange (degrees, 0 = +z).</summary>
    public double X { get; init; }
    public double Z { get; init; }
    public double Yaw { get; init; }
    public double ThrowSpeed { get; init; } = 15;
    public double ReloadSeconds { get; init; } = 0.35;
    public List<RangeTarget> Targets { get; init; } = [];
}

/// <summary>A target sliding from side to side, metres from the thrower: Out downrange, Side its middle, Swing how far it slides.</summary>
public sealed class RangeTarget
{
    /// <summary>"elf" or "deer".</summary>
    public string Kind { get; init; } = "elf";
    public double Out { get; init; }
    public double Side { get; init; }
    public double Swing { get; init; } = 1.5;

    /// <summary>Seconds for one full slide there and back.</summary>
    public double Period { get; init; } = 4;
    public double Phase { get; init; }
    public int Points { get; init; } = 10;
}

// ================================================================ the tavern

public enum DrinkEffect { Wobble, Foam, Warm, Sparkle }

/// <summary>Something to drink: harmless, brief and silly.</summary>
public sealed class Drink
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    public DrinkEffect Effect { get; init; }
    public double Seconds { get; init; } = 14;

    /// <summary>What the elf says after it, picked at random.</summary>
    public string[] Lines { get; init; } = [];

    public string Color { get; init; } = "#E8BB57";
}

/// <summary>A patron's line about the shift just worked. Needs names what must have happened (see <see cref="ShiftMemory"/>).</summary>
public sealed class GossipLine
{
    public string Needs { get; init; } = "";
    public string Line { get; init; } = "";
}

public sealed class TavernSeat
{
    public double X { get; init; }
    public double Z { get; init; }
    public double Yaw { get; init; }

    /// <summary>What this patron does all day: a key of <see cref="TavernBook.Chat"/>.</summary>
    public string Topic { get; init; } = "banter";
    public string Hat { get; init; } = "";

    /// <summary>Kept for one of the player's helpers when they have any.</summary>
    public bool Cameo { get; init; }

    /// <summary>Standing (behind the bar) instead of sitting.</summary>
    public bool Standing { get; init; }
}

public sealed class TavernBook
{
    public string Name { get; init; } = "The Tipsy Reindeer";
    public MetreRect Bounds { get; init; } = new();
    public MetrePoint Start { get; init; } = new();
    public List<YardSpot> Spots { get; init; } = [];
    public List<YardProp> Props { get; init; } = [];
    public List<MetreBox> Colliders { get; init; } = [];
    public List<RoomLight> Lights { get; init; } = [];
    public List<TavernSeat> Seats { get; init; } = [];
    public List<Drink> Drinks { get; init; } = [];

    /// <summary>Seconds between bubbles: at least and at most, and the same just after the bell or walking in.</summary>
    public double[] ChatSeconds { get; init; } = [6, 12];
    public double[] BusyChatSeconds { get; init; } = [1.2, 3];
    public double BubbleSeconds { get; init; } = 5;

    /// <summary>Lines by topic: cookies, wrapping, assembly, coal, banter...</summary>
    public Dictionary<string, string[]> Chat { get; init; } = new();
    public List<GossipLine> Gossip { get; init; } = [];

    /// <summary>What the room shouts when the counter bell is rung.</summary>
    public string[] BellLines { get; init; } = [];

    /// <summary>The bulletin board. {0} is the number of shifts since Santa last changed the ribbon rule.</summary>
    public string[] Notices { get; init; } = [];

    /// <summary>Letters from the pile at the post office.</summary>
    public string[] PostLetters { get; init; } = [];

    /// <summary>What the reindeer do when fed.</summary>
    public string[] ReindeerLines { get; init; } = [];
}

/// <summary>What happened on the last shift, for the tavern to talk about.</summary>
public sealed record ShiftMemory
{
    public static readonly ShiftMemory None = new();
    public int Round { get; init; }
    public bool Passed { get; init; } = true;
    public IReadOnlyList<SantaEventType> RuleShifts { get; init; } = [];
    public bool RushShift { get; init; }
    public int Botched { get; init; }
    public int Missed { get; init; }
    public int Coal { get; init; }
    public int HelperDelivered { get; init; }
    public int HelpersCalmed { get; init; }
    public int Margin { get; init; }
    public bool PunchedOut { get; init; }

    public static ShiftMemory From(RunState s, int quota) => new()
    {
        Round = s.Round, Passed = s.Delivered >= quota && !s.SpiritOut, RuleShifts = s.RuleShifts.ToList(), RushShift = s.RushShift,
        Botched = s.Botched, Missed = s.Missed, Coal = s.CoalDelivered, HelperDelivered = s.HelperDelivered,
        HelpersCalmed = s.HelpersCalmed, Margin = s.Delivered - quota, PunchedOut = s.PunchedOut,
    };

    /// <summary>Whether a gossip line's condition holds: a rule change by name, or one of the words below.</summary>
    public bool Matches(string needs) => needs switch
    {
        "" => true,
        _ when Round == 0 => false,
        "rushShift" => RushShift,
        "botched" => Botched > 0,
        "manyBotched" => Botched >= 3,
        "missed" => Missed > 0,
        "coal" => Coal >= 3,
        "helpers" => HelperDelivered >= 3,
        "calmed" => HelpersCalmed > 0,
        "bigMargin" => Margin >= 4,
        "scraped" => Margin == 0,
        "punchedOut" => PunchedOut,
        "perfect" => Botched == 0 && Missed == 0,
        _ => Enum.TryParse<SantaEventType>(needs, ignoreCase: true, out var type) && RuleShifts.Contains(type),
    };
}

// ================================================================ progress outdoors

/// <summary>A door on the advent calendar: reach a goal, open the door, get gift tokens (and what's written inside).</summary>
public sealed class AdventDoor
{
    public int Day { get; init; }
    public string Goal { get; init; } = "";

    /// <summary>What counts towards it (see <see cref="PlayerProgress.Count"/>).</summary>
    public string Count { get; init; } = "";
    public int Target { get; init; } = 1;
    public int Tokens { get; init; } = 3;
    public string Inside { get; init; } = "";
}

public enum ShopSlot { Hat, Scarf, Sled, Village }

/// <summary>Something to buy with gift tokens: looks only. Village items brighten the yard for good.</summary>
public sealed class ShopItem
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    public ShopSlot Slot { get; init; }
    public int Price { get; init; }

    /// <summary>Hats, scarves and sleds: the colour ("#RRGGBB").</summary>
    public string Color { get; init; } = "";

    /// <summary>Village items: only on offer once this many others have been bought.</summary>
    public int AfterVillage { get; init; }
}

/// <summary>A finished snowman: which spot it stands on and how it is dressed.</summary>
public sealed class Snowman
{
    public int Spot { get; set; }

    /// <summary>0 top hat, 1 Santa hat, 2 bucket.</summary>
    public int Hat { get; set; }
    public string Scarf { get; set; } = "";
    public string Name { get; set; } = "";
}
