using SantaShift.Core.Content;
using SantaShift.Core.Models;
using SantaShift.Core.Rules;

namespace SantaShift.Tests.Rules;

/// <summary>
/// An ordinary player worked by the test (a second and a half to decide each step, a part a second at the bench) walks the shipped workshop and fills orders one at a time, to keep the
/// layout, the quotas and the helpers in proportion. It never plans ahead, so a person can do better.
/// </summary>
public class PaceTests
{
    private static readonly GameContent Content = ContentLoader.LoadFromDirectory(Path.Combine(AppContext.BaseDirectory, "data"));
    private static readonly FloorPath Paths = new(Content);
    private const int ThinkTicks = 90, PartTicks = 55;

    /// <summary>Plays a whole shift and returns what was delivered. Uses the out tray when there is a runner to empty it.</summary>
    private static RunState Play(int round, int seed, params HelperRole[] crew)
    {
        var sim = new Simulation(Content, GameMode.Standard, round, crew: crew.Select((r, i) => new HelperSpec($"{r}{i}", r)), seed: seed);
        var s = sim.State;
        long think = 0;
        string? goal = null;
        var route = new Queue<Point2>();
        bool runner = crew.Contains(HelperRole.Runner), ribbonElf = crew.Contains(HelperRole.Ribbon), stocker = crew.Contains(HelperRole.Stocker);
        while (s.Phase == RunPhase.Playing)
        {
            var none = PlayerCommand.None;
            if (s.Assembly is { } game) { sim.Step(s.Tick % PartTicks == 0 ? new PlayerCommand(0, 0, false, PartKey: game.NextKey) : none); continue; }
            if (s.RibbonPick != null)
            {
                var want = s.LiveOrders.Where(o => o.RequiresRibbon && o.ToyId == s.CarriedItem!.ToyId && o.Variant == s.CarriedItem.Variant).OrderBy(o => o.DeadlineTick).FirstOrDefault();
                sim.Step(s.Tick % 30 == 0 ? new PlayerCommand(0, 0, false, PartKey: 1 + Math.Max(0, Array.FindIndex(sim.Tuning.RibbonColors, c => c.Id == want?.RibbonColor))) : none);
                continue;
            }
            if (s.CraftingAction != null || s.Tick < think) { sim.Step(none); continue; }

            string? next = Next();
            if (next == null) { sim.Step(none); goal = null; continue; }
            var to = sim.StationById(next).Interact;
            if (goal != next) { goal = next; route = new Queue<Point2>(Paths.Find(s.PlayerPosition, to).Skip(1)); }
            if (s.PlayerPosition.DistanceTo(to) < 14 || route.Count == 0)
            {
                sim.Step(new PlayerCommand(0, 0, Interact: true));
                think = s.Tick + ThinkTicks;
                goal = null;
                continue;
            }
            var p = route.Peek();
            double dx = p.X - s.PlayerPosition.X, dy = p.Y - s.PlayerPosition.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (d < 5) { route.Dequeue(); continue; }
            var before = s.PlayerPosition;
            sim.Step(new PlayerCommand(dx / d, dy / d, false));
            if (s.PlayerPosition == before) route.Clear();
        }
        return s;

        string? Next()
        {
            var item = s.CarriedItem;
            var orders = s.LiveOrders.OrderBy(o => o.DeadlineTick).ToList();
            if (item == null)
            {
                foreach (var o in orders)
                {
                    if (o.Naughty) { if (stocker || s.Tray.Any(i => i.IsCoal)) continue; return "coal"; }
                    int made = s.Tray.Count(i => i.ToyId == o.ToyId && i.Variant == o.Variant) + s.Helpers.Count(h => h.Carried?.ToyId == o.ToyId && h.Carried.Variant == o.Variant);
                    if (made >= orders.Count(q => !q.Naughty && q.ToyId == o.ToyId && q.Variant == o.Variant)) continue;
                    return s.KitsLeft(o.ToyId) is <= 0 ? "supply" : "kits_" + o.ToyId;
                }
                return null;
            }
            if (item.IsSupply) return "kits_" + (orders.FirstOrDefault(o => !o.Naughty && s.KitsLeft(o.ToyId) is <= 0)?.ToyId ?? "train");
            if (item.Stage == ItemStage.Kit) return "bench";
            if (item.Stage == ItemStage.Botched) return "recycle";
            bool room = s.Tray.Count < sim.Tuning.Helpers.TrayCapacity;
            bool ships = item.IsCoal ? orders.Any(o => o.Naughty) : new OrderSystem(Content).FindMatch(s, item) != null;
            if (ships) return runner && room ? "tray" : "shipping";
            bool wantsRibbon = !item.HasRibbon && orders.Any(o => o.RequiresRibbon && o.ToyId == item.ToyId && o.Variant == item.Variant);
            if (wantsRibbon) return ribbonElf && runner && room ? "tray" : "ribbon";
            return item.IsCoal || !orders.Any(o => o.ToyId == item.ToyId) || item.HasRibbon ? "recycle" : room ? "tray" : "recycle";
        }
    }

    private static (double Delivered, double Missed) Average(int round, params HelperRole[] crew)
    {
        var shifts = Enumerable.Range(1, 3).Select(seed => Play(round, seed, crew)).ToList();
        return (shifts.Average(s => s.Delivered), shifts.Average(s => s.Missed));
    }

    [Fact]
    public void A_steady_player_makes_the_early_quotas_and_a_crew_carries_them_further()
    {
        var report = new List<string>();
        (double, double) At(int round, string who, params HelperRole[] crew)
        {
            var r = Average(round, crew);
            report.Add($"round {round} {who}: {r.Delivered:0.0} of {Content.Tuning.QuotaFor(GameMode.Standard, round)}, missed {r.Missed:0.0}");
            return r;
        }
        var alone1 = At(1, "alone");
        var alone3 = At(3, "alone");
        var pip2 = At(2, "+runner", HelperRole.Runner);
        var pip3 = At(3, "+runner", HelperRole.Runner);
        HelperRole[] full = [HelperRole.Runner, HelperRole.Ribbon, HelperRole.Stocker];
        var alone5 = At(5, "alone");
        var pip5 = At(5, "+runner", HelperRole.Runner);
        var crew5 = At(5, "+all three", full);
        string text = string.Join("\n", report);
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "pace.txt"), text);
        Assert.True(alone1.Item1 >= Content.Tuning.QuotaFor(GameMode.Standard, 1), text);
        Assert.True(pip2.Item1 >= Content.Tuning.QuotaFor(GameMode.Standard, 2), text);
        Assert.True(pip3.Item1 > alone3.Item1, text);
        Assert.True(pip5.Item1 > alone5.Item1 + 2, text);
        Assert.True(crew5.Item1 >= Content.Tuning.QuotaFor(GameMode.Standard, 5) - 1, text);
    }
}
