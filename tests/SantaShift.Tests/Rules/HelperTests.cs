using SantaShift.Core.Content;
using SantaShift.Core.Models;
using SantaShift.Core.Rules;

namespace SantaShift.Tests.Rules;

/// <summary>The helper elves, the out tray and Santa's memos, in the shipped workshop.</summary>
public class HelperTests
{
    private static readonly GameContent Content = ContentLoader.LoadFromDirectory(Path.Combine(AppContext.BaseDirectory, "data"));

    private static Simulation Shift(int round, params HelperRole[] crew) =>
        new(Content, GameMode.Relaxed, round, crew: crew.Select((r, i) => new HelperSpec($"{r}{i}", r)), seed: 5);

    private static Order Letter(Simulation sim, string toy, string? ribbon = null, bool naughty = false, double seconds = 90)
    {
        var order = new Order
        {
            Id = sim.State.NextId(), ToyId = toy, RequiresRibbon = ribbon != null, RibbonColor = ribbon, Naughty = naughty,
            CreatedTick = sim.State.Tick, DeadlineTick = sim.State.Tick + sim.Tuning.Ticks(seconds), AllowedDurationTicks = sim.Tuning.Ticks(seconds),
        };
        sim.State.LiveOrders.Add(order);
        return order;
    }

    private static Item Toy(Simulation sim, string toy) => new() { ToyId = toy, Stage = ItemStage.Assembled, Revision = sim.State.NextId() };

    /// <summary>No letters of its own and no rule changes, so a test sees only what it sets up.</summary>
    private static Simulation Quiet(params HelperRole[] crew)
    {
        var sim = Shift(3, crew);
        sim.State.SpawnTicks = [];
        sim.State.EventPlan.Clear();
        sim.State.EventPlan.Add(new SantaEvent { Id = "never", WarnAt = 9999, StartAt = 9999 });
        sim.PlacePlayer(new Point2(480, 470));
        return sim;
    }

    // ---------------------------------------------------------------- the map

    [Fact]
    public void Every_waypoint_link_is_clear_of_furniture()
    {
        var map = Content.WaypointGraph;
        Assert.NotEmpty(map.Links);
        Assert.All(map.Nodes, n => Assert.False(map.Blocked(n), $"waypoint at {n} is inside something"));
        Assert.All(map.Links, l => Assert.True(map.Clear(map.Nodes[l.A], map.Nodes[l.B]),
            $"{Content.Waypoints[l.A].Id} to {Content.Waypoints[l.B].Id} goes through something"));
    }

    [Fact]
    public void Helpers_can_walk_clear_of_furniture_between_any_two_stations()
    {
        var map = Content.WaypointGraph;
        var stops = Content.Stations.Select(s => s.Interact).Where(p => !map.Blocked(p)).ToList();
        foreach (var from in stops)
            foreach (var to in stops)
            {
                var at = from;
                foreach (var next in map.Route(from, to))
                {
                    Assert.True(map.Clear(at, next), $"{from} to {to}: the leg {at} to {next} is blocked");
                    at = next;
                }
                Assert.Equal(to, at);
            }
    }

    // ---------------------------------------------------------------- the tray

    [Fact]
    public void The_tray_takes_finished_toys_and_coal_but_not_kits_and_gives_them_back()
    {
        var sim = Quiet();
        sim.State.CarriedItem = new Item { ToyId = "train", Revision = 1 };
        Assert.Contains(sim.Use("tray"), e => e.Type == SimEventType.Rejected);
        sim.State.CarriedItem = Toy(sim, "train");
        Assert.Contains(sim.Use("tray"), e => e.Type == SimEventType.TrayPlaced);
        Assert.Null(sim.State.CarriedItem);
        sim.State.CarriedItem = Item.Coal(7);
        sim.Use("tray");
        Assert.Equal(2, sim.State.Tray.Count);
        sim.Use("tray");
        Assert.True(sim.State.CarriedItem!.IsCoal); // the last one put down comes back first
    }

    [Fact]
    public void A_full_tray_says_so()
    {
        var sim = Quiet();
        for (int i = 0; i < sim.Tuning.Helpers.TrayCapacity; i++) sim.State.Tray.Add(Toy(sim, "bear"));
        sim.State.CarriedItem = Toy(sim, "bear");
        Assert.Contains(sim.Use("tray"), e => e.Type == SimEventType.Rejected);
        Assert.NotNull(sim.State.CarriedItem);
    }

    // ---------------------------------------------------------------- the jobs

    [Fact]
    public void A_runner_ships_a_toy_from_the_tray()
    {
        var sim = Quiet(HelperRole.Runner);
        Letter(sim, "train");
        sim.State.Tray.Add(Toy(sim, "train"));
        sim.WaitSeconds(12);
        Assert.Equal(1, sim.State.Delivered);
        Assert.Equal(1, sim.State.HelperDelivered);
        Assert.Empty(sim.State.Tray);
        Assert.Contains(sim.DrainEvents(), e => e.Type == SimEventType.Delivered && e.Helper == "Runner0");
    }

    [Fact]
    public void A_runner_leaves_toys_nobody_wants()
    {
        var sim = Quiet(HelperRole.Runner);
        Letter(sim, "bear");
        sim.State.Tray.Add(Toy(sim, "train"));
        sim.WaitSeconds(10);
        Assert.Single(sim.State.Tray);
        Assert.Equal(0, sim.State.Delivered);
    }

    [Fact]
    public void A_ribbon_elf_ties_the_colour_the_letter_asks_for_and_brings_the_toy_back()
    {
        var sim = Quiet(HelperRole.Ribbon);
        Letter(sim, "bear", ribbon: "gold");
        sim.State.Tray.Add(Toy(sim, "bear"));
        sim.WaitSeconds(16);
        var toy = Assert.Single(sim.State.Tray);
        Assert.Equal("gold", toy.RibbonColor);
        Assert.True(toy.TiedByHelper);
    }

    [Fact]
    public void The_whole_crew_fills_a_ribbon_order_between_them()
    {
        var sim = Quiet(HelperRole.Runner, HelperRole.Ribbon, HelperRole.Stocker);
        Letter(sim, "robot", ribbon: "red");
        sim.State.Tray.Add(Toy(sim, "robot"));
        sim.WaitSeconds(30);
        Assert.Equal(1, sim.State.HelperDelivered);
    }

    [Fact]
    public void A_stocker_refills_an_empty_bin_and_shovels_coal_for_a_naughty_child()
    {
        var sim = Quiet(HelperRole.Stocker);
        sim.State.KitStock["train"] = 0;
        Letter(sim, "train");
        sim.WaitSeconds(12);
        Assert.True(sim.State.KitsLeft("train") > 0);

        Letter(sim, "bear", naughty: true);
        sim.WaitSeconds(25);
        Assert.Contains(sim.State.Tray, i => i.IsCoal);
        Assert.Single(sim.State.Tray); // one naughty child, one lump
    }

    [Fact]
    public void Helpers_deliver_for_a_smaller_share_of_the_points()
    {
        int Points(bool helper)
        {
            var sim = Quiet(helper ? [HelperRole.Runner] : []);
            Letter(sim, "train", seconds: 100000);
            if (helper) { sim.State.Tray.Add(Toy(sim, "train")); sim.WaitSeconds(12); }
            else { sim.State.CarriedItem = Toy(sim, "train"); sim.Use("shipping"); }
            Assert.Equal(1, sim.State.Delivered);
            return sim.State.Score;
        }
        int mine = Points(false), theirs = Points(true);
        Assert.InRange(theirs, mine * 0.78, mine * 0.82);
    }

    [Fact]
    public void A_shift_with_a_crew_plays_out_the_same_every_time()
    {
        static (int, int, double) Play()
        {
            var sim = Shift(6, HelperRole.Runner, HelperRole.Ribbon, HelperRole.Stocker, HelperRole.Runner);
            for (int i = 0; i < 60 * 200; i++)
            {
                if (i % 400 == 0 && sim.State.LiveOrders.FirstOrDefault(o => !o.Naughty) is { } o && sim.State.Tray.Count < 4)
                    sim.State.Tray.Add(new Item { ToyId = o.ToyId, Variant = o.Variant, Stage = ItemStage.Assembled, Revision = sim.State.NextId() });
                sim.Step(PlayerCommand.None);
            }
            return (sim.State.HelperDelivered, sim.State.Score, sim.State.Helpers.Sum(h => h.Position.X * 3 + h.Position.Y));
        }
        var first = Play();
        Assert.True(first.Item1 >= 5, $"the crew shipped only {first.Item1}");
        Assert.Equal(first, Play());
    }

    [Fact]
    public void Helpers_step_aside_and_never_hold_the_player_up()
    {
        var sim = Quiet(HelperRole.Runner, HelperRole.Runner, HelperRole.Runner);
        var bench = sim.StationById("bench").Interact;
        foreach (var h in sim.State.Helpers) h.Position = new Point2(bench.X + 40, bench.Y + 6); // a crowd in the way
        sim.PlacePlayer(bench);
        for (int i = 0; i < 60; i++) sim.Step(new PlayerCommand(1, 0.05, false));
        Assert.True(sim.State.PlayerPosition.X > bench.X + 150);
        foreach (var a in sim.State.Helpers)
            foreach (var b in sim.State.Helpers)
                if (a != b) Assert.True(a.Position.DistanceTo(b.Position) > 8);
    }

    // ---------------------------------------------------------------- rule-shift comedy

    private static Simulation WithMemo(SantaEventType type, params HelperRole[] crew)
    {
        var sim = Quiet(crew);
        sim.State.EventPlan.Clear();
        sim.State.EventPlan.Add(new SantaEvent { Id = "memo", Type = type, WarnAt = 1, StartAt = 2, EndAt = type == SantaEventType.CocoaBreak ? 14 : 32, StartCue = "memo_colour" });
        sim.State.Events.DecreedColour = "red";
        sim.State.Events.CrazeToy = "bear";
        return sim;
    }

    [Fact]
    public void After_a_colour_memo_the_ribbon_elf_ties_the_old_colour_until_told()
    {
        var sim = WithMemo(SantaEventType.RibbonColour, HelperRole.Ribbon);
        sim.WaitSeconds(2.1);
        var elf = Assert.Single(sim.State.Helpers);
        Assert.NotNull(elf.StuckOn);
        Assert.NotEqual("red", elf.StuckOn);
        Assert.Equal(HelperEmote.Question, elf.Emote);

        var order = sim.State.LiveOrders.FirstOrDefault() ?? Letter(sim, "train", ribbon: "red");
        sim.State.Tray.Add(Toy(sim, order.ToyId));
        sim.WaitSeconds(16);
        Assert.NotEqual("red", Assert.Single(sim.State.Tray).RibbonColor);

        sim.PlacePlayer(elf.Position);
        Assert.Same(elf, sim.SelectedHelper());
        sim.State.LastInteractTick = -1000;
        sim.Step(new PlayerCommand(0, 0, Interact: true));
        Assert.Contains(sim.DrainEvents(), e => e.Type == SimEventType.HelperCalmed);
        Assert.Null(elf.StuckOn);
        Assert.Equal(1, sim.State.HelpersCalmed);

        sim.PlacePlayer(new Point2(480, 470));
        sim.WaitSeconds(16); // and it puts its own mistake right
        Assert.Equal("red", Assert.Single(sim.State.Tray).RibbonColor);
    }

    [Fact]
    public void A_rush_makes_a_runner_drop_what_it_carries_and_pick_it_up_again()
    {
        var sim = WithMemo(SantaEventType.Rush, HelperRole.Runner);
        Letter(sim, "train");
        sim.State.Tray.Add(Toy(sim, "train"));
        var runner = Assert.Single(sim.State.Helpers);
        runner.Position = sim.StationById("tray").Interact;
        sim.WaitSeconds(2.05);
        Assert.Equal(HelperPhase.Panic, runner.Phase);
        Assert.Equal(HelperEmote.Alarm, runner.Emote);
        Assert.Null(runner.Carried);
        sim.WaitSeconds(20);
        Assert.Null(runner.Dropped);
        Assert.Equal(1, sim.State.HelperDelivered);
    }

    [Fact]
    public void A_muddled_helper_comes_round_by_itself_when_the_memo_ends()
    {
        var sim = WithMemo(SantaEventType.ToyCraze, HelperRole.Stocker);
        sim.WaitSeconds(3);
        Assert.NotNull(sim.State.Helpers[0].StuckOn);
        sim.WaitSeconds(30);
        Assert.Null(sim.State.Helpers[0].StuckOn);
    }

    [Fact]
    public void Helpers_who_are_fine_do_not_get_in_the_way_of_the_use_key()
    {
        var sim = Quiet(HelperRole.Runner);
        sim.PlacePlayer(sim.State.Helpers[0].Position);
        Assert.Null(sim.SelectedHelper());
    }

    // ---------------------------------------------------------------- memos

    [Fact]
    public void A_colour_memo_puts_one_ribbon_on_every_new_order()
    {
        var sim = WithMemo(SantaEventType.RibbonColour);
        sim.State.SpawnTicks = Enumerable.Range(3, 8).Select(s => sim.Tuning.Ticks(s)).ToArray();
        sim.WaitSeconds(12);
        Assert.NotEmpty(Since(sim));
        Assert.All(Since(sim).Where(o => !o.Naughty), o => Assert.Equal("red", o.RibbonColor));
    }

    [Fact]
    public void A_toy_craze_asks_for_one_toy_and_moves_the_kits_to_its_bin()
    {
        var sim = WithMemo(SantaEventType.ToyCraze);
        int kits = sim.State.KitStock.Values.Sum(), bears = sim.State.KitsLeft("bear")!.Value;
        sim.State.SpawnTicks = Enumerable.Range(3, 6).Select(s => sim.Tuning.Ticks(s)).ToArray();
        sim.WaitSeconds(10);
        var asked = Since(sim).Where(o => !o.Naughty).ToList();
        Assert.NotEmpty(asked);
        Assert.All(asked, o => Assert.Equal("bear", o.ToyId));
        Assert.True(sim.State.KitsLeft("bear") > bears);
        Assert.Equal(kits, sim.State.KitStock.Values.Sum());
    }

    [Fact]
    public void A_coal_audit_makes_the_next_two_orders_coal()
    {
        var sim = WithMemo(SantaEventType.CoalAudit);
        sim.State.SpawnTicks = Enumerable.Range(3, 4).Select(s => sim.Tuning.Ticks(s)).ToArray();
        sim.WaitSeconds(6.1);
        Assert.True(Since(sim).Count >= 2);
        Assert.All(Since(sim).Take(2), o => Assert.True(o.Naughty));
        Assert.Equal(0, sim.State.Events.CoalOrdersLeft);
    }

    [Fact]
    public void A_cocoa_break_holds_every_deadline_still_while_it_lasts()
    {
        var sim = WithMemo(SantaEventType.CocoaBreak, HelperRole.Runner);
        var order = Letter(sim, "train", seconds: 20);
        sim.WaitSeconds(2.5);
        long left = order.RemainingTicks(sim.State.Tick);
        sim.WaitSeconds(8);
        Assert.Equal(left, order.RemainingTicks(sim.State.Tick));
        Assert.Equal(HelperEmote.Cocoa, sim.State.Helpers[0].Emote);
        sim.WaitSeconds(6);
        Assert.True(order.RemainingTicks(sim.State.Tick) < left);
    }

    [Fact]
    public void A_retooled_bench_hides_the_combinations_for_a_while()
    {
        var sim = WithMemo(SantaEventType.RetooledBench);
        Assert.True(sim.ShowRecipes);
        sim.WaitSeconds(3);
        Assert.False(sim.ShowRecipes);
        sim.WaitSeconds(31);
        Assert.True(sim.ShowRecipes);
    }

    [Fact]
    public void Round_one_keeps_the_usual_four_and_later_rounds_draw_memos_from_the_seed()
    {
        static List<string> Plan(int round, int seed) => new Simulation(Content, GameMode.Standard, round, seed: seed).State.EventPlan.Select(e => e.Id).ToList();
        Assert.Equal(["presentation", "executive", "compliance", "last_minute"], Plan(1, 9));
        for (int seed = 0; seed < 40; seed++)
            for (int round = 2; round <= 8; round++)
            {
                var sim = new Simulation(Content, GameMode.Standard, round, seed: seed);
                var plan = sim.State.EventPlan;
                Assert.Equal(4, plan.Count);
                Assert.Equal(4, plan.Select(e => e.Id).Distinct().Count());
                Assert.Contains(plan, e => e.Type == SantaEventType.RibbonWindow);
                if (!sim.State.RushShift) Assert.Contains(plan, e => e.Type == SantaEventType.Rush);
                Assert.InRange(plan.Count(e => e.Type is not (SantaEventType.RibbonWindow or SantaEventType.Rush)), 1, 3);
                Assert.All(plan.Zip(plan.Skip(1)), p => Assert.True(p.First.EndAt <= p.Second.WarnAt)); // never two at once
            }
        Assert.Equal(Plan(4, 3), Plan(4, 3));
        Assert.True(Enumerable.Range(0, 20).Select(s => string.Join(",", Plan(4, s))).Distinct().Count() > 5);
    }

    [Fact]
    public void Every_memo_has_its_words()
    {
        Assert.NotEmpty(Content.Memos);
        foreach (var m in Content.Memos)
        {
            Assert.NotNull(Content.Dialogue.Cue(m.WarningCue));
            Assert.NotNull(Content.Dialogue.Cue(m.StartCue));
        }
        foreach (var role in Enum.GetValues<HelperRole>()) Assert.True(Content.Helpers.Names[role].Length >= 2);
    }

    /// <summary>The orders written since the memo came in (the board always starts with one).</summary>
    private static List<Order> Since(Simulation sim) => sim.State.LiveOrders.Where(o => o.CreatedTick >= sim.Tuning.Ticks(2)).ToList();

    // ---------------------------------------------------------------- the crew over a run

    [Fact]
    public void Everybody_gets_a_runner_from_round_two_and_cards_fill_the_other_jobs()
    {
        var run = new RunProgress(GameMode.Standard);
        Assert.Empty(run.Crew(Content));
        Assert.Equal([HelperRole.Runner], run.Crew(Content, 2).Select(h => h.Role));

        var hire = Content.Perks.First(p => p.Effect == PerkEffect.HireHelper);
        Assert.Equal(HelperRole.Ribbon, run.WouldHire(hire, Content)!.Role);
        run.AddPerk(hire);
        run.AddPerk(hire);
        Assert.Equal([HelperRole.Runner, HelperRole.Ribbon, HelperRole.Stocker], run.Crew(Content, 2).Select(h => h.Role));
        run.AddPerk(Content.Perks.First(p => p.Effect == PerkEffect.DoubleShift));
        var crew = run.Crew(Content, 2);
        Assert.Equal(2, crew.Count(h => h.Role == HelperRole.Runner));
        Assert.Equal(4, crew.Select(h => h.Name).Distinct().Count());
    }

    [Fact]
    public void Helper_cards_wait_for_a_crew_and_stop_at_the_limit()
    {
        var run = new RunProgress(GameMode.Standard);
        var helped = Content.Perks.Where(p => p.Effect is PerkEffect.HireHelper or PerkEffect.HelperSpeed or PerkEffect.DoubleShift).ToList();
        Assert.Equal(3, helped.Count);
        Assert.Equal([PerkEffect.HireHelper], run.OfferPerks(helped, 9, 99, 1, crew: 0, maxCrew: 6).Select(p => p.Effect));
        Assert.Equal(3, run.OfferPerks(helped, 9, 99, 1, crew: 2, maxCrew: 6).Count);
        Assert.Equal([PerkEffect.HelperSpeed], run.OfferPerks(helped, 9, 99, 1, crew: 6, maxCrew: 6).Select(p => p.Effect));
    }

    [Fact]
    public void Helpers_earned_for_good_are_there_from_round_one()
    {
        var progress = new PlayerProgress { ToysDelivered = 500, CoalDelivered = 500, RoundsCleared = 50 };
        progress.RecordRunLeft(Content.Unlocks);
        var run = new RunProgress(GameMode.Relaxed) { PermanentHelpers = progress.PermanentHelpers(Content.Unlocks).ToList() };
        Assert.Equal([HelperRole.Runner, HelperRole.Ribbon, HelperRole.Stocker], run.Crew(Content).Select(h => h.Role).Order());
        Assert.Equal(3, run.Crew(Content, 2).Count); // the free runner isn't given twice
    }

    // ---------------------------------------------------------------- the use key

    [Fact]
    public void A_bounced_press_of_use_is_ignored()
    {
        var sim = Quiet();
        sim.PlacePlayer(sim.StationById("clock").Interact);
        sim.Step(new PlayerCommand(0, 0, Interact: true));
        Assert.True(sim.State.PunchPromptOpen);
        sim.Wait(3);
        sim.Step(new PlayerCommand(0, 0, Interact: true)); // 0.05 s later: a bounce, not a yes
        Assert.Equal(RunPhase.Playing, sim.State.Phase);
        sim.WaitSeconds(0.2);
        sim.Step(new PlayerCommand(0, 0, Interact: true));
        Assert.Equal(RunPhase.Results, sim.State.Phase);
    }

    [Fact]
    public void Walking_up_to_the_bench_with_the_key_still_held_does_not_cancel_the_build()
    {
        var sim = Quiet();
        sim.State.CarriedItem = new Item { ToyId = "train", Revision = 1 };
        sim.PlacePlayer(sim.StationById("bench").Interact);
        sim.Step(new PlayerCommand(0, -1, Interact: true));
        for (int i = 0; i < 60; i++) sim.Step(new PlayerCommand(0, -1, false)); // still leaning on the key
        Assert.NotNull(sim.State.Assembly);
        sim.Step(PlayerCommand.None);
        sim.Step(new PlayerCommand(0, 1, false)); // let go, then walked off: that does
        Assert.Null(sim.State.Assembly);
    }

    [Fact]
    public void The_same_goes_for_the_ribbon_counter()
    {
        var sim = Quiet();
        sim.State.CarriedItem = Toy(sim, "train");
        sim.PlacePlayer(sim.StationById("ribbon").Interact);
        sim.Step(new PlayerCommand(1, 0, Interact: true));
        for (int i = 0; i < 20; i++) sim.Step(new PlayerCommand(1, 0, false));
        Assert.NotNull(sim.State.RibbonPick);
    }
}
