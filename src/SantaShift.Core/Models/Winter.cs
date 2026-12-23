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
    public NorthPole North { get; init; } = new();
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

    /// <summary>The same spot somewhere else, for somebody who walks about.</summary>
    public YardSpot MovedTo(double x, double z) => new() { Id = Id, X = x, Z = z, Reach = Reach, Label = Label, Prompt = Prompt, LabelHeight = LabelHeight };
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

/// <summary>A trail: points x, z and half its width.</summary>
public sealed class YardTrail
{
    public double Half { get; init; } = 1;
    public List<double[]> Points { get; init; } = [];
}

/// <summary>Somewhere people on their rounds stop to do something for a while (see <see cref="Rules.NpcRounds"/>).</summary>
public sealed class NpcStop
{
    public string Id { get; init; } = "";

    /// <summary>What is done here: sit, lounge, drink, warm, talk, look, think, cheer, dance, clap, laugh, stretch, wave, hammer, shovel, throw, play, ride,
    /// fetch (picks up a toy to carry), deliver, inside (gone through a door); and for Mrs Claus offer, serve, stir, wash, dust, pet, admire.</summary>
    public string Do { get; init; } = "look";
    public double X { get; init; }
    public double Z { get; init; }

    /// <summary>Above 0 for a seat: how far off the floor they sit. They are drawn sitting.</summary>
    public double Y { get; init; }
    public double Yaw { get; init; }

    /// <summary>How long they stay: at least and at most.</summary>
    public double[] Seconds { get; init; } = [10, 24];

    /// <summary>Only for this one (an <see cref="NpcSpec.Id"/>); empty for anybody.</summary>
    public string? For { get; init; }
}

/// <summary>Somebody with rounds to do.</summary>
public sealed class NpcSpec
{
    public string Id { get; init; } = "";
    public string Hat { get; init; } = "";

    /// <summary>1 is an ordinary elf. About one in ten is a head shorter.</summary>
    public double Size { get; init; } = 1;
    public double Speed { get; init; } = 1.4;

    /// <summary>Which of the tavern's chat topics they mutter about, out in the village.</summary>
    public string Topic { get; init; } = "banter";

    /// <summary>A stop kept for them, which they come back to between outings.</summary>
    public string? Home { get; init; }

    /// <summary>Goes only to stops marked for them.</summary>
    public bool Own { get; init; }
}

/// <summary>An elf about the village who stays put, or strolls between two points.</summary>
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

    /// <summary>Where the villagers on their rounds stop, and who they are.</summary>
    public List<NpcStop> Stops { get; init; } = [];
    public List<NpcSpec> Walkers { get; init; } = [];

    /// <summary>Where finished snowmen stand, in the order they are built (the oldest melts when all are taken).</summary>
    public List<MetrePoint> SnowmanSpots { get; init; } = [];

    /// <summary>More places to walk, joined on to the bounds (the hollow behind Santa's house).</summary>
    public List<MetreRect> Nooks { get; init; } = [];

    /// <summary>Trodden trails between the houses, as points to curve through.</summary>
    public List<YardTrail> Trails { get; init; } = [];

    /// <summary>How many snow mounds to heap up, and where to leave the snow flat for games.</summary>
    public int Mounds { get; init; }
    public List<MetreRect> KeepFlat { get; init; } = [];

    /// <summary>Extra fir trees: x, z, size.</summary>
    public List<double[]> Pines { get; init; } = [];

    /// <summary>Big footprints in the snow, leading somewhere: a line of points.</summary>
    public List<double[]> Footprints { get; init; } = [];

    /// <summary>Chimney tops that smoke.</summary>
    public List<YardProp> Smoke { get; init; } = [];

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

    /// <summary>Gets up now and then for a turn round the room, and comes back to this seat.</summary>
    public bool Roams { get; init; }

    /// <summary>1 is an ordinary elf.</summary>
    public double Size { get; init; } = 1;

    /// <summary>Up on the stage: this instrument (a model worn on the chest), played with some bounce.</summary>
    public string? Plays { get; init; }
    public double Y { get; init; }
}

/// <summary>Somewhere indoors to walk about on a break: metres from its own middle, z towards the door.</summary>
public class InteriorLayout
{
    /// <summary>The room's model.</summary>
    public string Room { get; init; } = "";
    public MetreRect Bounds { get; init; } = new();
    public MetrePoint Start { get; init; } = new();

    /// <summary>How high the camera may go.</summary>
    public double Ceiling { get; init; } = 2.75;
    public List<YardSpot> Spots { get; init; } = [];
    public List<YardProp> Props { get; init; } = [];
    public List<MetreBox> Colliders { get; init; } = [];
    public List<RoomLight> Lights { get; init; } = [];

    /// <summary>Where the people on their rounds stop in here, and who they are.</summary>
    public List<NpcStop> Stops { get; init; } = [];
    public List<NpcSpec> Walkers { get; init; } = [];
}

/// <summary>Elf Row, Santa's house, the Reindeer Quarters and the sleigh flight (northpole.json).</summary>
public sealed class NorthPole
{
    /// <summary>Front doors to knock on, by yard spot id.</summary>
    public List<ElfHome> Homes { get; init; } = [];
    public SantaHome Santa { get; init; } = new();
    public DeerQuarters Quarters { get; init; } = new();
    public FlightData Flight { get; init; } = new();
    public YetiHome Yeti { get; init; } = new();
}

/// <summary>
/// Mumbleflake, who lives in the hollow behind Santa's house and isn't on any sign. Every toy botched at the bench finds its way
/// to him; he mends them, more or less, and keeps them company.
/// </summary>
public sealed class YetiHome
{
    public string Name { get; init; } = "";
    public MetrePoint At { get; init; } = new();
    public double Yaw { get; init; }

    /// <summary>Tokens for finding him the first time.</summary>
    public int FirstTokens { get; init; } = 10;

    /// <summary>What he says the first time, then in turn on later visits. {0} is how many wonky toys he has taken in.</summary>
    public string[] First { get; init; } = [];
    public string[] Lines { get; init; } = [];

    /// <summary>Places for his toys to sit (x, z, yaw). Three are always there; one more for each toy ever botched.</summary>
    public List<double[]> ToySpots { get; init; } = [];
    public int ToysAtFirst { get; init; } = 3;
}

public sealed class ElfHome
{
    /// <summary>The yard spot ("knock_pip").</summary>
    public string Spot { get; init; } = "";

    /// <summary>What is called through the door, in turn.</summary>
    public string[] Lines { get; init; } = [];
}

public sealed class SantaHome : InteriorLayout
{
    /// <summary>What Santa says from his armchair, and what he says about the shift just worked (see <see cref="ShiftMemory"/>).</summary>
    public string[] Lines { get; init; } = [];
    public List<GossipLine> About { get; init; } = [];
    public string[] CookieLines { get; init; } = [];

    /// <summary>What Mrs Claus says of a batch: one star, two, three.</summary>
    public string[] BakingLines { get; init; } = [];

    /// <summary>Notes in the margins of the List, and what turns up when the globe is spun.</summary>
    public string[] ListNotes { get; init; } = [];
    public string[] GlobeLines { get; init; } = [];
    public MetrePoint SantaAt { get; init; } = new();
    public double SantaYaw { get; init; }

    /// <summary>Where Mrs Claus leaves her tray on the kitchen table.</summary>
    public MetrePoint TrayAt { get; init; } = new();
    public MetrePoint TreeAt { get; init; } = new();

    /// <summary>Tokens in the present under the tree (one after each shift).</summary>
    public int PresentTokens { get; init; } = 3;
}

/// <summary>One of the team that pulls the sleigh.</summary>
public sealed class TeamDeer
{
    public string Name { get; init; } = "";
    public double X { get; init; }
    public double Z { get; init; }
    public double Yaw { get; init; }
    public double Size { get; init; } = 1;

    /// <summary>A tint over its coat.</summary>
    public string Coat { get; init; } = "#FFFFFF";

    /// <summary>Fairy lights tangled in its antlers.</summary>
    public bool Lit { get; init; }
    public string About { get; init; } = "";
    public string[] Lines { get; init; } = [];
}

public sealed class DeerQuarters : InteriorLayout
{
    public List<TeamDeer> Team { get; init; } = [];
    public string[] MapNotes { get; init; } = [];

    /// <summary>Hearts a reindeer can have: one for each break it is visited on.</summary>
    public const int MaxHearts = 5;
}

/// <summary>The flight over the village: a line of points (x, height, z in metres) and how many stars hang along it.</summary>
public sealed class FlightData
{
    public List<double[]> Points { get; init; } = [];
    public int Stars { get; init; } = 27;
    public double Speed { get; init; } = 23;
}

public sealed class TavernBook : InteriorLayout
{
    public string Name { get; init; } = "The Tipsy Reindeer";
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

/// <summary>What an item is for. One of each can be worn at once; village items go up in the yard for good.</summary>
public enum ShopSlot { Hat, Scarf, Sled, Village, Topper, Face, Nose, Glasses, Coat, Back }

/// <summary>The part of the elf a worn piece moves with.</summary>
public enum WornOn { Chest, Head, Hips, UpperArmL, ForearmL, UpperArmR, ForearmR }

/// <summary>One model of something worn, made in the elf's rest pose.</summary>
public sealed class WornPiece
{
    public string Model { get; init; } = "";
    public WornOn On { get; init; }

    /// <summary>"#RRGGBB" for near-white models that are coloured by the game (sleeves), or "".</summary>
    public string Tint { get; init; } = "";
}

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

    /// <summary>Worn items other than hats and scarves: the models they are made of.</summary>
    public List<WornPiece> Pieces { get; init; } = [];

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
