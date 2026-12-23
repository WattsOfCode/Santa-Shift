using SantaShift.Core.Models;

namespace SantaShift.Core.Content;

/// <summary>All loaded and validated data for the game. Built by <see cref="ContentLoader"/>.</summary>
public sealed class GameContent
{
    public required Tuning Tuning { get; init; }
    public required IReadOnlyList<Toy> Toys { get; init; }
    public required IReadOnlyList<ChildLetter> Letters { get; init; }
    public required IReadOnlyList<Station> Stations { get; init; }
    public required IReadOnlyList<SantaEvent> Events { get; init; }
    public required DialogueBook Dialogue { get; init; }

    /// <summary>The memos Santa may draw instead of a usual rule change from the second round (events.json > memos).</summary>
    public IReadOnlyList<SantaEvent> Memos { get; init; } = [];

    /// <summary>The spots helpers walk between (waypoints.json).</summary>
    public IReadOnlyList<Waypoint> Waypoints { get; init; } = [];

    private Rules.WaypointGraph? _graph;

    /// <summary>The helpers' map, worked out once.</summary>
    public Rules.WaypointGraph WaypointGraph => _graph ??= new Rules.WaypointGraph(this);

    /// <summary>The names helpers go by, in the order they are hired (helpers.json).</summary>
    public HelperBook Helpers { get; init; } = new();

    /// <summary>True when there is an out tray, so helpers have work to do.</summary>
    public bool HasTray => Stations.Any(s => s.Type == StationType.Tray);

    /// <summary>Everything about breaks: the yard, the sled run, the tavern, the shop and the advent calendar.</summary>
    public WinterContent Winter { get; init; } = new();

    /// <summary>The walkable area: from room_layout.json if present, otherwise tuning.json.</summary>
    public required FloorBounds Floor { get; init; }

    /// <summary>Where the elf starts: from room_layout.json if present, otherwise tuning.json.</summary>
    public required Point2 PlayerStart { get; init; }

    /// <summary>Extra solid obstacles from the Blender room (furniture, decorations).</summary>
    public IReadOnlyList<Box2> Colliders { get; init; } = [];

    /// <summary>Furniture and decorations from the Blender room, each drawn from its own model.</summary>
    public IReadOnlyList<Prop> Props { get; init; } = [];

    /// <summary>Point lights from the Blender room (drawing only).</summary>
    public IReadOnlyList<RoomLight> Lights { get; init; } = [];

    /// <summary>Halos around light sources from the room (tree bulbs, the star).</summary>
    public IReadOnlyList<RoomGlow> Glows { get; init; } = [];

    /// <summary>Workshop elves working at their own benches (scenery, from the Blender room).</summary>
    public IReadOnlyList<Npc> Npcs { get; init; } = [];

    /// <summary>True when the layout came from a Blender room export.</summary>
    public bool HasRoomLayout { get; init; }

    /// <summary>True when there is a coal station, so naughty children can be sent coal.</summary>
    public bool HasCoal => Stations.Any(s => s.Type == StationType.Coal);

    /// <summary>With a supply sled in the room, kit bins hold limited stock (see <see cref="Tuning.ResupplyKits"/>).</summary>
    public bool HasSupply => Stations.Any(s => s.Type == StationType.Supply);

    /// <summary>The perks Santa can offer between rounds (perks.json). Empty: rounds follow each other directly.</summary>
    public IReadOnlyList<Perk> Perks { get; init; } = [];

    /// <summary>Things earned across runs (unlocks.json): extra perks, hat colours, a head start.</summary>
    public IReadOnlyList<Unlock> Unlocks { get; init; } = [];

    /// <summary>Who made the game and what it is built with (credits.json), shown in Settings > Credits.</summary>
    public CreditsBook Credits { get; init; } = new();

    /// <summary>Non-fatal problems found while loading (for example a letter naming an unknown toy).</summary>
    public IReadOnlyList<string> Warnings { get; init; } = [];

    public Toy Toy(string id) => Toys.First(t => t.Id == id);
    public Toy? FindToy(string id) => Toys.FirstOrDefault(t => t.Id == id);
}

/// <summary>Content that the game cannot run without is missing or invalid.</summary>
public sealed class ContentException(string message, Exception? inner = null) : Exception(message, inner);
