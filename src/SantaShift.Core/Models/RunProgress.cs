using SantaShift.Core.Content;

namespace SantaShift.Core.Models;

/// <summary>
/// A whole run: a series of rounds (shifts). Meeting a round's quota starts the next, harder round;
/// missing it is game over. Score carries across rounds.
/// </summary>
public sealed class RunProgress(GameMode mode, NaughtyNiceList? list = null)
{
    public GameMode Mode { get; } = mode;

    /// <summary>Santa's list for this run, drawn when it starts and kept for every round.</summary>
    public NaughtyNiceList List { get; } = list ?? NaughtyNiceList.Empty;

    /// <summary>A fresh run with a newly drawn naughty and nice list.</summary>
    public static RunProgress Start(GameMode mode, IEnumerable<ChildLetter> letters, int naughtyCount, int seed) =>
        new(mode, NaughtyNiceList.Draw(letters, naughtyCount, seed));

    /// <summary>The round being played, or the last one played once the run is over.</summary>
    public int Round { get; private set; } = 1;

    private readonly List<Perk> _perks = [];

    /// <summary>The perks picked so far, in order (a perk picked twice appears twice).</summary>
    public IReadOnlyList<Perk> Perks => _perks;

    /// <summary>All picked perks combined, for the next round's simulation.</summary>
    public RunModifiers Modifiers => RunModifiers.From(_perks);

    /// <summary>How far over the quota the last passed round was (a good round earns an extra perk card).</summary>
    public int LastMargin { get; private set; }

    private double? _spirit;

    /// <summary>
    /// The Christmas Spirit to start the next round with: what the last round ended on plus a night's rest, or the
    /// starting amount for the first round.
    /// </summary>
    public double SpiritForNextRound(SpiritTuning t) =>
        _spirit is { } s ? Math.Min(t.Max, s + t.BetweenRounds) : t.Start;

    // ---------------------------------------------------------------- helpers and breaks

    /// <summary>Helpers this player always has (earned across runs), set when the run starts.</summary>
    public IReadOnlyList<HelperRole> PermanentHelpers { get; init; } = [];

    /// <summary>Decides Santa's memos for every shift of this run.</summary>
    public int Seed { get; init; }

    /// <summary>What happened on the last shift, for the tavern.</summary>
    public ShiftMemory LastShift { get; private set; } = ShiftMemory.None;

    /// <summary>
    /// The crew for a round: the player's permanent helpers, the runner everybody gets from the second round, then whoever
    /// the perk cards brought in. Jobs nobody does yet are filled first.
    /// </summary>
    public IReadOnlyList<HelperSpec> Crew(GameContent content, int? forRound = null)
    {
        if (!content.HasTray) return [];
        var t = content.Tuning.Helpers;
        var roles = PermanentHelpers.ToList();
        if (t.FirstHelperFromRound > 0 && (forRound ?? Round) >= t.FirstHelperFromRound && !roles.Contains(HelperRole.Runner)) roles.Add(HelperRole.Runner);
        foreach (var perk in _perks)
            if (perk.Effect == PerkEffect.HireHelper) roles.Add(NextHire(roles));
            else if (perk.Effect == PerkEffect.DoubleShift) roles.Add(NextDouble(roles));
        return Named(roles.Take(t.MaxCrew), content);
    }

    /// <summary>Who a perk card would bring in now, or null if it isn't that kind of card.</summary>
    public HelperSpec? WouldHire(Perk perk, GameContent content)
    {
        var crew = Crew(content, Round + 1).Select(h => h.Role).ToList();
        HelperRole? role = perk.Effect switch
        {
            PerkEffect.HireHelper => NextHire(crew),
            PerkEffect.DoubleShift => NextDouble(crew),
            _ => null,
        };
        return role is { } r ? Named(crew.Append(r), content)[^1] : null;
    }

    private static HelperRole NextHire(List<HelperRole> crew) =>
        Enum.GetValues<HelperRole>().OrderBy(r => crew.Count(c => c == r)).ThenBy(r => r).First();

    /// <summary>The first job with only one elf on it (a second runner before anything else).</summary>
    private static HelperRole NextDouble(List<HelperRole> crew) =>
        Enum.GetValues<HelperRole>().Where(crew.Contains).OrderBy(r => crew.Count(c => c == r)).ThenBy(r => r).FirstOrDefault();

    private static List<HelperSpec> Named(IEnumerable<HelperRole> roles, GameContent content)
    {
        var seen = new Dictionary<HelperRole, int>();
        var list = new List<HelperSpec>();
        foreach (var role in roles)
        {
            int n = seen.GetValueOrDefault(role);
            seen[role] = n + 1;
            list.Add(new HelperSpec(content.Helpers.NameFor(role, n), role));
        }
        return list;
    }

    private RunModifiers _nextShift = RunModifiers.None;

    /// <summary>Something from the yard that lasts for the next shift only (warm mittens, a tipsy dare).</summary>
    public void BoostNextShift(Func<RunModifiers, RunModifiers> change) => _nextShift = change(_nextShift);

    public bool HasMittens => _nextShift.RibbonTimeMultiplier < 1;
    public bool Tipsy => _nextShift.Wobble > 0;

    /// <summary>The run's perks together with anything picked up on the last break.</summary>
    public RunModifiers ShiftModifiers
    {
        get
        {
            var m = Modifiers;
            return m with
            {
                RibbonTimeMultiplier = m.RibbonTimeMultiplier * _nextShift.RibbonTimeMultiplier,
                ShovelTimeMultiplier = m.ShovelTimeMultiplier * _nextShift.ShovelTimeMultiplier,
                ScoreMultiplier = m.ScoreMultiplier + _nextShift.ScoreMultiplier - 1,
                Wobble = _nextShift.Wobble,
            };
        }
    }

    public int Stacks(string perkId) => _perks.Count(p => p.Id == perkId);

    public void AddPerk(Perk perk)
    {
        if (Stacks(perk.Id) >= perk.MaxStacks) throw new InvalidOperationException($"{perk.Id} is already at its limit.");
        _perks.Add(perk);
    }

    /// <summary>
    /// The perk cards Santa offers after a passed round: different perks, none already at its limit, drawn with
    /// <paramref name="seed"/>. One extra card when the round beat the quota by <paramref name="bonusMargin"/> or more.
    /// </summary>
    /// <param name="crew">How many helpers the next round will have (cards for helpers need one; hiring stops at the limit).</param>
    public IReadOnlyList<Perk> OfferPerks(IReadOnlyList<Perk> pool, int cards, int bonusMargin, int seed, int crew = 0, int maxCrew = 0)
    {
        int count = cards + (LastMargin >= bonusMargin ? 1 : 0);
        var random = new Random(seed);
        return pool.Where(p => Stacks(p.Id) < p.MaxStacks && (!p.NeedsHelper || crew > 0)
                && (p.Effect is not (PerkEffect.HireHelper or PerkEffect.DoubleShift) || crew < maxCrew)).OrderBy(_ => random.Next()).Take(count).ToList();
    }

    /// <summary>Toy cart parts built so far this run: one more for each passed round (see <see cref="CartTuning"/>).</summary>
    public int CartParts { get; private set; }

    /// <summary>The cart part the last passed round added, or null (none earned, or the cart was already complete).</summary>
    public string? NewCartPart { get; private set; }

    public int TotalScore { get; private set; }
    public int TotalDelivered { get; private set; }
    public int RoundsCleared { get; private set; }
    public bool IsOver { get; private set; }

    /// <summary>
    /// Records a finished round. Returns true if it was passed (the run continues). A passed round also adds the next toy
    /// cart part, when <paramref name="cart"/> is given and the cart isn't complete yet.
    /// </summary>
    public bool CompleteRound(RunState round, int quota, CartTuning? cart = null)
    {
        if (IsOver) throw new InvalidOperationException("The run is already over.");
        TotalScore += round.Score;
        LastShift = ShiftMemory.From(round, quota);
        _nextShift = RunModifiers.None; // used up
        TotalDelivered += round.Delivered;

        bool passed = round.Delivered >= quota && !round.SpiritOut;
        _spirit = round.Spirit;
        NewCartPart = null;
        if (passed && cart != null && CartParts < cart.Parts.Length) NewCartPart = cart.Parts[CartParts++];
        if (passed) RoundsCleared++;
        else IsOver = true;
        LastMargin = passed ? round.Delivered - quota : 0;
        return passed;
    }

    /// <summary>Moves on to the next round. Only valid after a passed round.</summary>
    public void StartNextRound()
    {
        if (IsOver) throw new InvalidOperationException("The run is over; start a new one.");
        Round++;
    }
}
