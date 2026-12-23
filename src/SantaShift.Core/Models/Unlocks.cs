namespace SantaShift.Core.Models;

/// <summary>The lifetime totals an unlock can be earned with.</summary>
public enum UnlockStat { ToysDelivered, CoalDelivered, BestRound, RoundsCleared, RunsPlayed }

/// <summary>
/// What an unlock gives: a perk added to Santa's offers, a hat colour for the elf, a perk before round 1, or a helper elf who is
/// on the crew from round 1 of every run.
/// </summary>
public enum UnlockReward { Perk, Hat, HeadStart, Helper }

/// <summary>Something earned across runs (unlocks.json): reach <see cref="Target"/> on <see cref="Stat"/> to unlock it.</summary>
public sealed class Unlock
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    public UnlockStat Stat { get; init; }
    public int Target { get; init; }
    public UnlockReward Reward { get; init; }

    /// <summary>Perk rewards: the perk id. Hat rewards: the hat colour as "#RRGGBB". Helper rewards: the job ("runner", "ribbon", "stocker").</summary>
    public string Value { get; init; } = "";
}

/// <summary>
/// Progress kept between runs (saved as progress.json): lifetime totals, what has been unlocked, and the chosen hat.
/// </summary>
public sealed class PlayerProgress
{
    public const int CurrentSchema = 1;

    public int SchemaVersion { get; set; } = CurrentSchema;
    public int ToysDelivered { get; set; }
    public int CoalDelivered { get; set; }
    public int BestRound { get; set; }
    public int RoundsCleared { get; set; }
    public int RunsPlayed { get; set; }
    public List<string> Unlocked { get; set; } = [];

    /// <summary>The unlocked hat the elf wears (an unlock id), or "" for the classic red one.</summary>
    public string Hat { get; set; } = "";

    // ---------------------------------------------------------------- the winter update

    /// <summary>Gift tokens to spend at the hat shop, and how many were ever earned.</summary>
    public int Tokens { get; set; }
    public int TokensEarned { get; set; }

    /// <summary>Things bought (shop.json ids). Village items show in the yard from then on.</summary>
    public List<string> Owned { get; set; } = [];

    /// <summary>The scarf and sled in use (shop.json ids), "" for none / the plain sled.</summary>
    public string Scarf { get; set; } = "";
    public string Sled { get; set; } = "";

    /// <summary>Everything else being worn, by slot (<see cref="ShopSlot"/> name: shop.json id): beard, nose, coat and so on.</summary>
    public Dictionary<string, string> Outfit { get; set; } = new();

    /// <summary>Advent calendar doors already opened, by day.</summary>
    public List<int> AdventOpened { get; set; } = [];

    public List<Snowman> Snowmen { get; set; } = [];

    /// <summary>Tallies and records by name ("sled_runs", "snowball_best"...), for the advent calendar and the signs.</summary>
    public Dictionary<string, int> Counts { get; set; } = new();

    /// <summary>The fastest sled run in hundredths of a second (0 = none yet), and the best medal (1 bronze to 3 gold).</summary>
    public int BestSledTime { get; set; }
    public int BestMedal { get; set; }

    /// <summary>A tally by name. Lifetime totals the workshop keeps can be asked for too: toys, coal, rounds, runs, best_round.</summary>
    public int Count(string name) => name switch
    {
        "toys" => ToysDelivered,
        "coal" => CoalDelivered,
        "rounds" => RoundsCleared,
        "runs" => RunsPlayed,
        "best_round" => BestRound,
        "sled_medal" => BestMedal,
        "tokens" => TokensEarned,
        "snowmen_standing" => Snowmen.Count,
        "owned" => Owned.Count,
        _ => Counts.GetValueOrDefault(name),
    };

    public void Tally(string name, int by = 1) => Counts[name] = Math.Max(0, Counts.GetValueOrDefault(name) + by);

    /// <summary>Keeps a record: true if this beats it.</summary>
    public bool Record(string name, int value)
    {
        if (value <= Counts.GetValueOrDefault(name)) return false;
        Counts[name] = value;
        return true;
    }

    /// <summary>Marks something as tried once ("drink:cider") and tallies how many different ones there are under a name.</summary>
    public void TallyOnce(string thing, string total)
    {
        if (Counts.ContainsKey(thing)) return;
        Counts[thing] = 1;
        Tally(total);
    }

    /// <summary>How many hearts a reindeer has (0 = not met yet).</summary>
    public int Hearts(string deer) => Count("deer:" + deer);

    /// <summary>A visit to a reindeer: one more heart, up to the most it can have. Returns the hearts it has now.</summary>
    public int Befriend(string deer)
    {
        string key = "deer:" + deer;
        if (Hearts(deer) == 0) Tally("team_met");
        Counts[key] = Math.Min(DeerQuarters.MaxHearts, Hearts(deer) + 1);
        return Counts[key];
    }

    public void EarnTokens(int n)
    {
        if (n <= 0) return;
        Tokens += n;
        TokensEarned += n;
    }

    public bool Owns(string itemId) => Owned.Contains(itemId);

    /// <summary>Village items bought so far.</summary>
    public int VillageItems(IEnumerable<ShopItem> shop) => shop.Count(i => i.Slot == ShopSlot.Village && Owns(i.Id));

    public bool CanBuy(ShopItem item, IEnumerable<ShopItem> shop) =>
        !Owns(item.Id) && Tokens >= item.Price && VillageItems(shop) >= item.AfterVillage;

    /// <summary>Pays for an item and puts it on (or up in the village). False when it can't be bought.</summary>
    public bool Buy(ShopItem item, IEnumerable<ShopItem> shop)
    {
        if (!CanBuy(item, shop)) return false;
        Tokens -= item.Price;
        Owned.Add(item.Id);
        if (item.Slot == ShopSlot.Village) Tally("village");
        else Wear(item);
        return true;
    }

    /// <summary>Puts on something owned, or takes it off when it is already on.</summary>
    public void Wear(ShopItem item)
    {
        if (!Owns(item.Id)) return;
        switch (item.Slot)
        {
            case ShopSlot.Hat: Hat = Hat == item.Id ? "" : item.Id; break;
            case ShopSlot.Scarf: Scarf = Scarf == item.Id ? "" : item.Id; break;
            case ShopSlot.Sled: Sled = Sled == item.Id ? "" : item.Id; break;
            case ShopSlot.Village: break;
            default:
                string slot = item.Slot.ToString();
                if (Wearing(item)) Outfit.Remove(slot);
                else Outfit[slot] = item.Id;
                break;
        }
    }

    public bool Wearing(ShopItem item) => item.Id == item.Slot switch
    {
        ShopSlot.Hat => Hat, ShopSlot.Scarf => Scarf, ShopSlot.Sled => Sled, _ => Outfit.GetValueOrDefault(item.Slot.ToString()),
    };

    public bool AdventReady(AdventDoor door) => !AdventOpened.Contains(door.Day) && Count(door.Count) >= door.Target;

    /// <summary>Opens a door whose goal is met: its tokens are the player's. False if it isn't ready.</summary>
    public bool OpenAdvent(AdventDoor door)
    {
        if (!AdventReady(door)) return false;
        AdventOpened.Add(door.Day);
        EarnTokens(door.Tokens);
        return true;
    }

    /// <summary>Records a finished sled run. Returns the tokens earned for a first medal (or a better one) on top of those picked up.</summary>
    public int RecordSled(int hundredths, Rules.SledMedal medal, int[] medalTokens, out bool best)
    {
        best = BestSledTime == 0 || hundredths < BestSledTime;
        if (best) BestSledTime = hundredths;
        int rank = (int)medal, bonus = 0;
        for (int r = BestMedal + 1; r <= rank; r++) // each step up pays once
            bonus += r <= medalTokens.Length ? medalTokens[medalTokens.Length - r] : 0;
        BestMedal = Math.Max(BestMedal, rank);
        return bonus;
    }

    /// <summary>The helpers this player has earned for good.</summary>
    public IEnumerable<HelperRole> PermanentHelpers(IEnumerable<Unlock> unlocks) => unlocks
        .Where(u => u.Reward == UnlockReward.Helper && Has(u.Id))
        .Select(u => Enum.TryParse<HelperRole>(u.Value, ignoreCase: true, out var role) ? role : HelperRole.Runner);

    public int Value(UnlockStat stat) => stat switch
    {
        UnlockStat.ToysDelivered => ToysDelivered,
        UnlockStat.CoalDelivered => CoalDelivered,
        UnlockStat.BestRound => BestRound,
        UnlockStat.RoundsCleared => RoundsCleared,
        UnlockStat.RunsPlayed => RunsPlayed,
        _ => 0,
    };

    public bool Has(string unlockId) => Unlocked.Contains(unlockId);

    /// <summary>
    /// Adds a finished round to the totals. <paramref name="round"/> is the round number it was; a failed round also
    /// ends the run. Returns the unlocks this earned, in list order.
    /// </summary>
    public IReadOnlyList<Unlock> RecordRound(RunState state, int round, bool passed, IEnumerable<Unlock> unlocks)
    {
        ToysDelivered += state.Delivered - state.CoalDelivered;
        CoalDelivered += state.CoalDelivered;
        Tally("helper_deliveries", state.HelperDelivered);
        Tally("calmed", state.HelpersCalmed);
        Tally("botched", state.Botched);
        if (passed && state.Botched == 0 && state.Missed == 0) Tally("perfect_shifts");
        if (passed && state.RushShift) Tally("rush_shifts");
        BestRound = Math.Max(BestRound, passed ? round + 1 : round);
        if (passed) RoundsCleared++;
        else RunsPlayed++;
        return Check(unlocks);
    }

    /// <summary>A run left from the results screen after a passed round still counts as played.</summary>
    public IReadOnlyList<Unlock> RecordRunLeft(IEnumerable<Unlock> unlocks)
    {
        RunsPlayed++;
        return Check(unlocks);
    }

    private List<Unlock> Check(IEnumerable<Unlock> unlocks)
    {
        var earned = new List<Unlock>();
        foreach (var u in unlocks)
        {
            if (Has(u.Id) || Value(u.Stat) < u.Target) continue;
            Unlocked.Add(u.Id);
            earned.Add(u);
        }
        return earned;
    }

    /// <summary>The perks Santa may offer: those no unlock holds back, plus those whose unlock has been earned.</summary>
    public IReadOnlyList<Perk> AvailablePerks(IEnumerable<Perk> perks, IEnumerable<Unlock> unlocks)
    {
        var locked = unlocks.Where(u => u.Reward == UnlockReward.Perk && !Has(u.Id)).Select(u => u.Value).ToHashSet();
        return perks.Where(p => !locked.Contains(p.Id)).ToList();
    }

    public bool HasHeadStart(IEnumerable<Unlock> unlocks) => unlocks.Any(u => u.Reward == UnlockReward.HeadStart && Has(u.Id));

    /// <summary>Fixes a hand-edited or old file.</summary>
    public PlayerProgress Clamp()
    {
        ToysDelivered = Math.Max(0, ToysDelivered);
        CoalDelivered = Math.Max(0, CoalDelivered);
        BestRound = Math.Max(0, BestRound);
        RoundsCleared = Math.Max(0, RoundsCleared);
        RunsPlayed = Math.Max(0, RunsPlayed);
        Unlocked = (Unlocked ?? []).Where(u => !string.IsNullOrWhiteSpace(u)).Distinct().ToList();
        Hat ??= "";
        Tokens = Math.Max(0, Tokens);
        TokensEarned = Math.Max(Tokens, TokensEarned);
        Owned = (Owned ?? []).Where(o => !string.IsNullOrWhiteSpace(o)).Distinct().ToList();
        AdventOpened = (AdventOpened ?? []).Where(d => d is >= 1 and <= 31).Distinct().ToList();
        Snowmen = (Snowmen ?? []).Where(m => m is { Spot: >= 0 }).GroupBy(m => m.Spot).Select(g => g.Last()).ToList();
        foreach (var m in Snowmen) { m.Hat = Math.Clamp(m.Hat, 0, 2); m.Scarf ??= ""; m.Name ??= ""; }
        Counts = (Counts ?? new()).Where(c => c.Value >= 0).ToDictionary(c => c.Key, c => c.Value);
        BestSledTime = Math.Max(0, BestSledTime);
        BestMedal = Math.Clamp(BestMedal, 0, 3);
        if (Scarf == null || !Owned.Contains(Scarf)) Scarf = "";
        if (Sled == null || !Owned.Contains(Sled)) Sled = "";
        Outfit = (Outfit ?? new()).Where(o => Owned.Contains(o.Value)).ToDictionary(o => o.Key, o => o.Value);
        if (Hat != "" && !Unlocked.Contains(Hat) && !Owned.Contains(Hat)) Hat = "";
        return this;
    }
}
