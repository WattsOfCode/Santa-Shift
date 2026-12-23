using SantaShift.Core.Content;
using SantaShift.Core.Models;
using SantaShift.Core.Persistence;
using SantaShift.Core.Rules;

namespace SantaShift.Tests.Rules;

/// <summary>The winter break: the yard, the sled run, snowballs, snowmen, the tavern, and what is earned there.</summary>
public class WinterTests
{
    private static readonly GameContent Content = ContentLoader.LoadFromDirectory(Path.Combine(AppContext.BaseDirectory, "data"));
    private static WinterContent Winter => Content.Winter;

    // ---------------------------------------------------------------- the yard

    [Fact]
    public void Every_spot_in_the_yard_and_the_tavern_can_be_walked_to()
    {
        CanReach(Winter.Yard.Bounds, Winter.Yard.Colliders, Winter.Yard.Start, Winter.Yard.Spots, Winter.Yard.Nooks);
        foreach (var room in new InteriorLayout[] { Winter.Tavern, Winter.North.Santa, Winter.North.Quarters })
        {
            Assert.NotEmpty(room.Spots);
            CanReach(room.Bounds, room.Colliders, room.Start, room.Spots);
        }
    }

    /// <summary>Floods the floor in 25 cm steps from the start; every spot must have a flooded square within reach.</summary>
    private static void CanReach(MetreRect bounds, List<MetreBox> solid, MetrePoint start, List<YardSpot> spots, List<MetreRect>? nooks = null)
    {
        const double step = 0.25;
        var walk = new YardWalk(bounds, solid, 5, nooks);
        Assert.False(walk.Blocked(start.X, start.Z));
        var seen = new HashSet<(int, int)> { (0, 0) };
        var open = new Queue<(int X, int Z)>([(0, 0)]);
        while (open.TryDequeue(out var c))
            foreach (var n in new[] { (c.X + 1, c.Z), (c.X - 1, c.Z), (c.X, c.Z + 1), (c.X, c.Z - 1) })
                if (!walk.Blocked(start.X + n.Item1 * step, start.Z + n.Item2 * step) && seen.Add(n)) open.Enqueue(n);
        foreach (var s in spots)
            Assert.True(seen.Any(c => YardWalk.Nearest(spots, start.X + c.Item1 * step, start.Z + c.Item2 * step) == s), $"can't get to '{s.Id}'");
    }

    [Fact]
    public void The_punch_in_bell_is_in_reach_the_moment_the_break_starts()
    {
        var spot = YardWalk.Nearest(Winter.Yard.Spots, Winter.Yard.Start.X, Winter.Yard.Start.Z);
        Assert.Equal("bell", spot?.Id);
    }

    [Fact]
    public void The_ground_is_flat_in_the_village_and_the_run_comes_down_to_it()
    {
        var course = new SledCourse(Winter.Sled);
        var flat = new MetreRect { MinX = 14, MinZ = -14, MaxX = 124, MaxZ = 27 };
        var ground = new YardTerrain(course, flat, Winter.Yard.Nooks);
        foreach (var s in Winter.Yard.Spots) Assert.InRange(ground.Height(s.X, s.Z), -0.1, 0.1);
        Assert.InRange(ground.Height(course.At(course.Length).X, course.At(course.Length).Z), -0.2, 0.4);
        for (double s = 5; s < course.Length - 25; s += 7)
        {
            var c = course.At(s);
            Assert.InRange(ground.Height(c.X, c.Z), c.Y - 0.6, c.Y + 0.6);
        }
    }

    // ---------------------------------------------------------------- sledding

    [Fact]
    public void The_course_goes_downhill_and_everything_on_it_is_on_it()
    {
        var course = new SledCourse(Winter.Sled);
        Assert.InRange(course.Length, 250, 420);
        Assert.True(course.At(0).Y > 40);
        for (double s = 1; s < course.Length; s++) Assert.True(course.At(s).Y <= course.At(s - 1).Y + 0.02, $"uphill at {s}");
        var d = Winter.Sled;
        foreach (var f in d.Ramps.Concat(d.Gates).Concat(d.Tokens).Concat(d.Rings).Concat(d.Drifts))
        {
            Assert.InRange(f.S, 10, course.Length - 10);
            Assert.InRange(Math.Abs(f.X), 0, course.HalfWidth - 1);
        }
        // Nothing to trip over in the middle of a gate.
        foreach (var g in d.Gates) Assert.DoesNotContain(d.Drifts, x => Math.Abs(x.S - g.S) < 2 && Math.Abs(x.X - g.X) < g.W);
    }

    /// <summary>A rider who looks a little way ahead and steers for the next gate (or the middle).</summary>
    private static SledRun Ride(double skill, double wobble = 0, bool drift = false, bool tricks = false)
    {
        var run = new SledRun(new SledCourse(Winter.Sled), wobble);
        for (int i = 0; i < 60 * 120 && !run.Finished; i++)
        {
            double aim = 0;
            if (skill > 0)
            {
                var next = Winter.Sled.Gates.Select((g, n) => (g, n)).FirstOrDefault(p => !run.Gates.ContainsKey(p.n) && p.g.S > run.S);
                if (next.g != null && next.g.S - run.S < 22) aim = next.g.X;
            }
            double bend = run.Course.At(run.S + run.Speed * 0.3).Bend;
            double steer = Math.Clamp((aim - run.X) * 1.1 - run.SideSpeed * 0.35 + run.Speed * run.Speed * bend * 0.05, -1, 1) * Math.Max(0.35, skill);
            bool straight = Math.Abs(bend) < 0.02 && Math.Abs(aim - run.X) < 0.6;
            run.Update(new SledCommand(steer, skill > 0.8 && straight ? 1 : 0, drift && Math.Abs(bend) > 0.03, tricks && run.InAir && run.UpSpeed > 1));
        }
        return run;
    }

    [Fact]
    public void Nobody_gets_stuck_even_without_touching_the_controls()
    {
        var run = new SledRun(new SledCourse(Winter.Sled));
        for (int i = 0; i < 60 * 90 && !run.Finished; i++) run.Update(default);
        Assert.True(run.Finished, $"stopped at {run.S:0} of {run.Course.Length:0}");
        var worst = new SledRun(new SledCourse(Winter.Sled), 1);
        for (int i = 0; i < 60 * 120 && !worst.Finished; i++) worst.Update(new SledCommand(1, 0, true)); // drifting into the bank all the way
        Assert.True(worst.Finished);
    }

    [Fact]
    public void Medals_can_be_won_and_reward_better_riding()
    {
        var good = Ride(1);
        var lazy = Ride(0.36);
        Assert.True(good.Seconds < lazy.Seconds, $"good {good.Seconds:0.0} s, lazy {lazy.Seconds:0.0} s");
        Assert.True(good.GatesPassed >= 10, $"passed {good.GatesPassed} gates");
        Assert.True(good.Medal >= SledMedal.Silver, $"a good run took {good.Seconds:0.0} s");
        Assert.True(good.Seconds > Winter.Sled.MedalSeconds[0] - 4, $"gold is too easy: {good.Seconds:0.0} s");
        Assert.True(lazy.Medal <= SledMedal.Bronze, $"a lazy run took {lazy.Seconds:0.0} s");
    }

    [Fact]
    public void Ramps_launch_the_sled_and_a_spin_in_the_air_earns_a_token()
    {
        var run = new SledRun(new SledCourse(new SledData { Points = [[0, 30, 0], [0, 15, 60], [0, 0, 120], [0, 0, 160]], Ramps = [new SledFeature { S = 40 }] }));
        var events = new List<SledEventType>();
        for (int i = 0; i < 60 * 30 && !run.Finished; i++)
        {
            run.Update(new SledCommand(0, 1, false, run.InAir && run.UpSpeed > 2));
            events.AddRange(run.Drain().Select(e => e.Type));
        }
        Assert.Contains(SledEventType.Launched, events);
        Assert.Contains(SledEventType.Trick, events);
        Assert.Contains(SledEventType.Landed, events);
        Assert.Equal(1, run.Tricks);
        Assert.Equal(1, run.Tokens);
    }

    [Fact]
    public void Letting_go_of_a_long_drift_gives_a_shove()
    {
        var run = new SledRun(new SledCourse(new SledData { Points = [[0, 30, 0], [0, 0, 200]] }));
        for (int i = 0; i < 60; i++) run.Update(new SledCommand(i % 30 < 15 ? 1 : -1, 0, true));
        double before = run.Speed;
        run.Update(new SledCommand(0));
        Assert.True(run.Speed > before + 1);
        Assert.Contains(run.Drain(), e => e.Type == SledEventType.Boost);
    }

    [Fact]
    public void Each_better_medal_pays_once()
    {
        var p = new PlayerProgress();
        int[] pay = [10, 6, 3];
        Assert.Equal(3, p.RecordSled(3000, SledMedal.Bronze, pay, out bool best));
        Assert.True(best);
        Assert.Equal(0, p.RecordSled(3100, SledMedal.Bronze, pay, out best));
        Assert.False(best);
        Assert.Equal(16, p.RecordSled(2300, SledMedal.Gold, pay, out _));
        Assert.Equal(2300, p.BestSledTime);
        Assert.Equal(3, p.Count("sled_medal"));
    }

    // ---------------------------------------------------------------- snowballs and snowmen

    [Fact]
    public void A_ball_thrown_along_the_aiming_line_hits_what_the_line_goes_through()
    {
        var data = new RangeData { Seconds = 20, Targets = [new RangeTarget { Out = 8, Side = 0, Swing = 0, Points = 10 }] };
        var range = new SnowballRange(data);
        // The line that passes the target's chest.
        double pitch = Enumerable.Range(0, 80).Select(i => i * 0.01).First(p => range.Arc(0, p).Any(a => Math.Abs(a.Z - 8) < 0.6 && a.Y is > 0.5 and < 1.3));
        Assert.True(range.Throw(0, pitch));
        Assert.False(range.Throw(0, pitch)); // still reaching for the next one
        for (int i = 0; i < 120; i++) range.Update();
        Assert.Equal(1, range.Hits);
        Assert.Equal(10, range.Score);
        Assert.Equal(1, range.Tokens);
        range.Throw(1.2, 0.2);
        for (int i = 0; i < 60 * 20; i++) range.Update();
        Assert.Equal(1, range.Hits);
        Assert.True(range.Finished);
        Assert.Equal(0, range.Streak);
    }

    [Fact]
    public void A_snowman_takes_three_rolled_balls_and_the_yard_keeps_the_newest()
    {
        var b = new SnowmanBuilder();
        Assert.False(b.Stack());
        for (int tier = 0; tier < 3; tier++)
        {
            b.StartBall();
            b.Roll(1);
            Assert.False(b.BigEnough);
            b.Roll(SnowmanBuilder.RollMetres[tier]);
            Assert.True(b.BigEnough);
            Assert.Equal(tier == 2, b.Stack());
        }
        Assert.Equal(0, b.Tiers);

        var built = new List<Snowman>();
        for (int i = 0; i < 9; i++) SnowmanBuilder.Add(built, 6, i, ["#C8323A"], ["Keith"]);
        Assert.Equal(6, built.Count);
        Assert.Equal(6, built.Select(m => m.Spot).Distinct().Count());
    }

    // ---------------------------------------------------------------- Elf Row, Santa's house and the team

    [Fact]
    public void Trails_wind_to_every_doorstep_and_the_mounds_keep_off_them()
    {
        var paths = new YardPaths(Winter.Yard);
        Assert.InRange(paths.Mounds.Count, 120, 400);
        Assert.Contains(paths.Mounds, m => m.Height > 0.5); // drifts beyond the fence
        foreach (var s in Winter.Yard.Spots.Where(s => s.Id is not ("yeti" or "bell")))
        {
            Assert.True(paths.FromTrail(s.X, s.Z) < 1.6, $"no trail to '{s.Id}'");
            Assert.InRange(paths.Height(s.X, s.Z), 0, 0.05);
        }
        foreach (var trail in paths.Trails)
        {
            foreach (var t in trail) Assert.InRange(paths.Height(t.X, t.Z), 0, 0.05);
            // No square corners: from one spot to the next the way turns only a little.
            for (int i = 2; i < trail.Count; i++)
            {
                double a = Math.Atan2(trail[i - 1].Z - trail[i - 2].Z, trail[i - 1].X - trail[i - 2].X), b = Math.Atan2(trail[i].Z - trail[i - 1].Z, trail[i].X - trail[i - 1].X);
                Assert.True(Math.Abs(Math.IEEERemainder(b - a, 2 * Math.PI)) < 0.75, $"a sharp corner at {trail[i].X:0.0}, {trail[i].Z:0.0}");
            }
        }
        var walk = new YardWalk(Winter.Yard.Bounds, [], 5);
        Assert.All(paths.Mounds.Where(m => !walk.Blocked(m.X, m.Z)), m => Assert.True(m.Height < 0.42)); // low enough to walk over
    }

    [Fact]
    public void The_yeti_is_found_by_his_footprints_and_not_by_a_sign()
    {
        var yeti = Winter.North.Yeti;
        var last = Winter.Yard.Footprints[^1];
        var spot = Winter.Yard.Spot("yeti")!;
        Assert.True(Math.Sqrt(Math.Pow(last[0] - spot.X, 2) + Math.Pow(last[1] - spot.Z, 2)) < 3);
        Assert.True(yeti.ToySpots.Count >= 10 && yeti.First.Length >= 2 && yeti.Lines.Length >= 6);
        Assert.True(spot.Z < Winter.Yard.Bounds.MinZ); // out of the ordinary way
    }

    // ---------------------------------------------------------------- baking

    /// <summary>Bakes a batch: how far off the mark to cut, when to open the oven, and whether to read the icing card.</summary>
    private static CookieGame Bake(double sloppy, double openAt, bool read, int level = 0)
    {
        var game = new CookieGame(7, level);
        for (int i = 0; i < 60 * 120 && game.Phase != CookiePhase.Done; i++)
            game.Update(
                game.Phase == CookiePhase.Cut ? Math.Abs(game.Cutter - sloppy) < 0.06 : game.Phase == CookiePhase.Bake && game.Heat >= openAt,
                game.Phase == CookiePhase.Ice && i % 20 == 0 ? (read ? game.Icing[game.Current][game.Piped] + 1 : 1) : 0);
        Assert.Equal(CookiePhase.Done, game.Phase);
        return game;
    }

    [Fact]
    public void Careful_baking_earns_three_stars_and_careless_baking_still_makes_cookies()
    {
        var best = Bake(0, 0.8, read: true);
        Assert.Equal(3, best.Stars);
        Assert.True(best.Score >= 97);
        Assert.InRange(best.Seconds, 15, 60);
        Assert.Equal(3, Bake(0, 0.8, read: true, level: 5).Stars);
        var poor = Bake(0.8, 2, read: false); // burnt, crooked, all one colour
        Assert.Equal(1, poor.Stars);
        Assert.True(poor.Tokens >= 1);
    }

    [Fact]
    public void Leaving_the_kitchen_alone_still_finishes_the_batch_once_it_is_cut()
    {
        var game = new CookieGame(3);
        for (int i = 0; i < 60 * 200 && game.Phase != CookiePhase.Done; i++) game.Update(game.Phase == CookiePhase.Cut, 0);
        Assert.Equal(CookiePhase.Done, game.Phase); // it burns, and nobody ices them, but it ends
        Assert.Equal(1, game.Stars);
    }

    [Fact]
    public void Every_door_in_elf_row_has_somebody_behind_it()
    {
        var knocks = Winter.Yard.Spots.Where(s => s.Id.StartsWith("knock_")).Select(s => s.Id).Order().ToList();
        Assert.Equal(knocks, Winter.North.Homes.Select(h => h.Spot).Order());
        Assert.All(Winter.North.Homes, h => Assert.True(h.Lines.Length >= 3));
    }

    [Fact]
    public void The_team_is_nine_and_each_can_be_visited()
    {
        var team = Winter.North.Quarters.Team;
        Assert.Equal(9, team.Select(d => d.Name).Distinct().Count());
        foreach (var d in team)
        {
            var spot = Winter.North.Quarters.Spots.Single(s => s.Id == "deer:" + d.Name);
            Assert.InRange(Math.Abs(spot.X - d.X), 0, 0.1);
            Assert.True(d.Lines.Length >= 2 && d.About != "");
        }
    }

    [Fact]
    public void A_visit_is_worth_a_heart_up_to_five_and_meeting_all_nine_counts_once_each()
    {
        var p = new PlayerProgress();
        foreach (var d in Winter.North.Quarters.Team) Assert.Equal(1, p.Befriend(d.Name));
        for (int i = 0; i < 9; i++) p.Befriend("Comet");
        Assert.Equal(DeerQuarters.MaxHearts, p.Hearts("Comet"));
        Assert.Equal(9, p.Count("team_met"));
    }

    [Fact]
    public void The_flight_clears_the_hills_and_roofs_and_lands_by_itself()
    {
        var data = Winter.North.Flight;
        var flight = new SleighFlight(data);
        var ground = new YardTerrain(new SledCourse(Winter.Sled), new MetreRect { MinX = 14, MinZ = -14, MaxX = 124, MaxZ = 27 }, Winter.Yard.Nooks);
        for (int i = 0; i < 60 * 180 && !flight.Finished; i++)
        {
            flight.Update(i / 90 % 2 == 0 ? 1 : -1, -1); // hugging the ground as hard as it can
            var (x, y, z) = flight.Path.Place(flight.S, flight.X, flight.H);
            Assert.True(y > ground.Height(x, z) - 0.3, $"into the hill at {flight.S:0} m ({x:0}, {z:0}): {y:0.0} against {ground.Height(x, z):0.0}");
            if (Math.Abs(x) < 15 && Math.Abs(z) < 8) Assert.True(y > 9, "through the workshop roof");
            if (x > 103 && Math.Abs(z) < 13) Assert.True(y > 12, "through Santa's house");
        }
        Assert.True(flight.Finished);
        Assert.InRange(flight.Seconds, 30, 75);
        Assert.InRange(flight.Path.At(flight.S).Y, 0.5, 1.5);
    }

    [Fact]
    public void Steering_for_the_stars_catches_them()
    {
        var flight = new SleighFlight(Winter.North.Flight);
        while (!flight.Finished)
        {
            var next = flight.Stars.FirstOrDefault(s => s.S > flight.S - 1);
            flight.Update(Math.Clamp(next.X - flight.X, -1, 1), Math.Clamp(next.H - flight.H, -1, 1));
        }
        Assert.True(flight.Taken.Count >= flight.Stars.Count * 0.9, $"caught {flight.Taken.Count} of {flight.Stars.Count}");
        Assert.True(flight.Tokens >= 11);
    }

    // ---------------------------------------------------------------- the tavern

    [Fact]
    public void Somebody_speaks_every_six_to_twelve_seconds_and_sooner_after_the_bell()
    {
        var chat = new TavernChat(Winter.Tavern, ShiftMemory.None, 3);
        var starts = new List<double>();
        TavernChat.Bubble? last = null;
        for (int i = 0; i < 60 * 240; i++)
        {
            chat.Update(1 / 60.0);
            if (chat.Bubbles.LastOrDefault() is { } b && b != last) { last = b; starts.Add(b.Start); }
        }
        var gaps = starts.Zip(starts.Skip(1), (a, b) => b - a).Skip(5).ToList();
        Assert.All(gaps, g => Assert.InRange(g, 5.9, 12.2));
        chat.Ring();
        Assert.True(chat.Bubbles.Count >= 3);
    }

    [Fact]
    public void Patrons_talk_about_the_shift_just_worked()
    {
        var memory = new ShiftMemory { Round = 4, RuleShifts = [SantaEventType.RibbonColour], RushShift = true, Botched = 4, Missed = 1 };
        var about = Winter.Tavern.Gossip.Where(g => memory.Matches(g.Needs)).Select(g => g.Line).ToHashSet();
        Assert.Contains(about, l => l.Contains("ribbon colour"));
        Assert.DoesNotContain(Winter.Tavern.Gossip.First(g => g.Needs == "perfect").Line, about);
        var chat = new TavernChat(Winter.Tavern, memory, 1);
        var heard = new HashSet<string>();
        for (int i = 0; i < 60 * 60; i++) { chat.Update(1 / 60.0); foreach (var b in chat.Bubbles) heard.Add(b.Text); }
        Assert.Contains(heard, about.Contains);
        Assert.DoesNotContain(Winter.Tavern.Gossip, g => ShiftMemory.None.Matches(g.Needs)); // from the title there is no last shift
    }

    [Fact]
    public void Every_gossip_condition_means_something_and_every_seat_has_a_topic()
    {
        var everything = new ShiftMemory
        {
            Round = 4, RuleShifts = Enum.GetValues<SantaEventType>(), RushShift = true, Botched = 5, Missed = 2, Coal = 5, HelperDelivered = 5,
            HelpersCalmed = 2, Margin = 6, PunchedOut = true,
        };
        var quiet = new ShiftMemory { Round = 4 };
        foreach (var g in Winter.Tavern.Gossip) Assert.True(everything.Matches(g.Needs) || quiet.Matches(g.Needs), $"nothing sets off '{g.Needs}'");
        foreach (var s in Winter.Tavern.Seats) Assert.True(Winter.Tavern.Chat.ContainsKey(s.Topic), s.Topic);
        foreach (var g in Winter.North.Santa.About) Assert.True(everything.Matches(g.Needs) || quiet.Matches(g.Needs), $"nothing sets off '{g.Needs}'");
        foreach (var e in Winter.Yard.Elves) Assert.True(Winter.Tavern.Chat.ContainsKey(e.Topic), e.Topic);
        foreach (var w in Winter.Yard.Walkers) Assert.True(Winter.Tavern.Chat.ContainsKey(w.Topic), w.Topic);
        Assert.Equal(4, Winter.Tavern.Drinks.Select(d => d.Effect).Distinct().Count());
        foreach (var topic in new[] { "cookies", "wrapping", "assembly", "coal", "banter" }) Assert.True(Winter.Tavern.Chat[topic].Length >= 6);
    }

    // ---------------------------------------------------------------- progress

    [Fact]
    public void The_calendar_has_every_day_once_and_every_goal_can_be_counted()
    {
        Assert.Equal(Enumerable.Range(1, 24), Winter.Advent.Select(d => d.Day));
        Assert.All(Winter.Advent, d => Assert.True(d.Target >= 1 && d.Tokens >= 1 && d.Goal != "" && d.Inside != ""));
    }

    [Fact]
    public void A_door_opens_once_its_goal_is_met_and_pays_once()
    {
        var p = new PlayerProgress { ToysDelivered = 24 };
        var door = Winter.Advent.First(d => d.Count == "toys");
        Assert.False(p.OpenAdvent(door));
        p.ToysDelivered = 25;
        Assert.True(p.OpenAdvent(door));
        Assert.False(p.OpenAdvent(door));
        Assert.Equal(door.Tokens, p.Tokens);
    }

    [Fact]
    public void The_shop_can_be_bought_out_and_the_village_goes_up_in_order()
    {
        var p = new PlayerProgress();
        var star = Winter.Item("tree_star")!;
        p.EarnTokens(1000);
        Assert.False(p.Buy(star, Winter.Shop)); // the great star waits for the rest
        // Buying whatever is open, over and over, gets everything in the end.
        for (int round = 0; round < Winter.Shop.Count; round++)
            foreach (var item in Winter.Shop) p.Buy(item, Winter.Shop);
        Assert.Equal(Winter.Shop.Count, p.Owned.Count);
        Assert.Equal(1000 - Winter.Shop.Sum(i => i.Price), p.Tokens);
        Assert.False(p.Buy(star, Winter.Shop));
        foreach (var prop in Winter.Yard.Props.Where(x => x.Needs != null)) Assert.NotNull(Winter.Item(prop.Needs));
    }

    /// <summary>However much furniture goes in, a visitor can walk from the door to everything there is to do.</summary>
    [Fact]
    public void Every_spot_in_every_room_can_be_walked_to()
    {
        foreach (InteriorLayout room in new InteriorLayout[] { Winter.Tavern, Winter.North.Santa, Winter.North.Quarters })
        {
            const double step = 0.1;
            var walk = new YardWalk(room.Bounds, room.Colliders, 1);
            var start = ((int)Math.Round(room.Start.X / step), (int)Math.Round(room.Start.Z / step));
            Assert.False(walk.Blocked(room.Start.X, room.Start.Z), $"{room.Room}: the start is blocked");
            var seen = new HashSet<(int X, int Z)> { start };
            var next = new Queue<(int X, int Z)>(seen);
            while (next.TryDequeue(out var at))
                foreach (var to in new[] { (at.X + 1, at.Z), (at.X - 1, at.Z), (at.X, at.Z + 1), (at.X, at.Z - 1) })
                    if (!walk.Blocked(to.Item1 * step, to.Item2 * step) && seen.Add(to)) next.Enqueue(to);
            foreach (var spot in room.Spots)
                Assert.True(seen.Any(p => YardWalk.Nearest(room.Spots, p.X * step, p.Z * step) == spot), $"{room.Room}: nobody can get to {spot.Id}");
        }
    }

    // ---------------------------------------------------------------- people on their rounds

    private static IEnumerable<(string Place, NpcRounds Rounds, YardWalk Walk, List<NpcStop> Stops)> Crews()
    {
        var yard = Winter.Yard;
        var walk = new YardWalk(yard.Bounds, yard.Colliders, 1);
        yield return ("yard", new NpcRounds(yard.Stops, yard.Walkers, yard.Bounds, walk, 5, new YardPaths(yard).Height), walk, yard.Stops);
        foreach (InteriorLayout room in new InteriorLayout[] { Winter.Tavern, Winter.North.Santa, Winter.North.Quarters })
        {
            walk = new YardWalk(room.Bounds, room.Colliders, 1);
            yield return (room.Room, new NpcRounds(room.Stops, room.Walkers, room.Bounds, walk, 5), walk, room.Stops);
        }
    }

    [Fact]
    public void Every_stop_on_the_rounds_can_be_walked_to()
    {
        foreach (var (place, rounds, _, stops) in Crews())
        {
            var first = rounds.Beside(stops[0])!.Value;
            foreach (var s in stops)
            {
                var beside = rounds.Beside(s);
                Assert.True(beside != null, $"{place}: nowhere to stand by '{s.Do}' at {s.X}, {s.Z}");
                Assert.True(rounds.Route(first, beside.Value) != null, $"{place}: no way to '{s.Do}' at {s.X}, {s.Z}");
            }
        }
    }

    [Fact]
    public void People_get_about_keep_clear_of_the_furniture_and_never_share_a_stop()
    {
        foreach (var (place, rounds, walk, _) in Crews())
        {
            var been = rounds.All.ToDictionary(n => n, _ => new HashSet<string>());
            for (int tick = 0; tick < 60 * 60 * 8; tick++) // eight minutes
            {
                rounds.Update(1.0 / 60);
                foreach (var n in rounds.All)
                {
                    if (n.Doing != "") been[n].Add($"{n.X:F1},{n.Z:F1}");
                    if (n.Doing == "" && n.Walking && n.Y == 0 && tick % 20 == 0) Assert.False(!n.Settling && new[] { -0.06, 0.06 }.All(e => walk.Blocked(n.X + e, n.Z) && walk.Blocked(n.X, n.Z + e)), $"{place}: {n.Spec.Id} walks through something at {n.X:F2}, {n.Z:F2}");
                }
                if (tick % 60 == 0)
                    foreach (var pair in rounds.All.Where(n => n.Doing != "").GroupBy(n => $"{n.X:F2},{n.Z:F2}")) Assert.True(pair.Count() == 1, $"{place}: {pair.Count()} at {pair.Key}");
            }
            foreach (var (n, places) in been) Assert.True(places.Count >= 3, $"{place}: {n.Spec.Id} only got to {places.Count} stops");
        }
    }

    [Fact]
    public void They_wait_for_the_player_and_then_go_by()
    {
        NpcStop[] stops = [new() { Do = "look", X = -4, Z = 0, Seconds = [1, 1] }, new() { Do = "look", X = 4, Z = 0, Seconds = [1, 1] }];
        var bounds = new MetreRect { MinX = -6, MinZ = -3, MaxX = 6, MaxZ = 3 };
        var rounds = new NpcRounds(stops, [new NpcSpec { Id = "a" }], bounds, new YardWalk(bounds, [], 1), 3);
        var npc = rounds.All[0];
        int waited = 0, crossings = 0;
        string doing = "look";
        for (int tick = 0; tick < 60 * 60; tick++)
        {
            rounds.Update(1.0 / 60, (0, 0)); // the player stands right in the middle
            if (npc.Doing == "" && !npc.Walking && npc.Y == 0 && Math.Abs(npc.X) < 1) waited++;
            if (doing == "" && npc.Doing != "") crossings++;
            doing = npc.Doing;
        }
        Assert.True(waited > 30, "never waited");
        Assert.True(crossings >= 3, $"only {crossings} crossings: stuck behind the player");
    }

    [Fact]
    public void About_one_elf_in_ten_is_shorter()
    {
        var sizes = Winter.Yard.Elves.Select(_ => 1.0).Concat(Winter.Yard.Walkers.Select(w => w.Size)).Concat(Winter.Tavern.Seats.Select(s => s.Size)).Concat(Winter.Tavern.Walkers.Select(w => w.Size))
            .Concat(Winter.North.Santa.Walkers.Where(w => w.Id != "mrs").Select(w => w.Size)).Concat(Winter.North.Quarters.Walkers.Select(w => w.Size)).ToList();
        Assert.InRange(sizes.Count(s => s < 0.9) / (double)sizes.Count, 0.08, 0.15);
    }

    [Fact]
    public void Buying_a_hat_wears_it_and_wearing_it_again_takes_it_off()
    {
        var p = new PlayerProgress { Unlocked = ["hat_gold"], Hat = "hat_gold" };
        p.EarnTokens(50);
        var hat = Winter.Shop.First(i => i.Slot == ShopSlot.Hat);
        p.Buy(hat, Winter.Shop);
        Assert.Equal(hat.Id, p.Hat);
        Assert.Equal(hat.Id, p.Clamp().Hat); // survives a save and load
        p.Wear(hat);
        Assert.Equal("", p.Hat);
    }

    [Fact]
    public void One_of_each_sort_of_clothing_is_worn_at_once_and_it_is_all_saved()
    {
        var p = new PlayerProgress();
        p.EarnTokens(1000);
        var worn = Winter.Shop.Where(i => i.Slot is not (ShopSlot.Village or ShopSlot.Hat or ShopSlot.Scarf or ShopSlot.Sled)).ToList();
        foreach (var item in worn) Assert.True(p.Buy(item, Winter.Shop), item.Id);
        foreach (var slot in worn.GroupBy(i => i.Slot)) Assert.Equal(slot.Last().Id, Assert.Single(slot, p.Wearing).Id); // the newest took the last one's place
        var coat = worn.Last(i => i.Slot == ShopSlot.Coat);
        Assert.True(p.Clamp().Wearing(coat));
        p.Wear(coat);
        Assert.False(p.Wearing(coat));

        p.Outfit["Face"] = "not_bought";
        Assert.False(p.Clamp().Outfit.ContainsKey("Face"));
        p.Outfit = null!; // an older save
        Assert.Empty(p.Clamp().Outfit);
    }

    [Fact]
    public void Everything_to_wear_has_its_models()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!Directory.Exists(Path.Combine(root!.FullName, "source-assets"))) root = root.Parent;
        string models = Path.Combine(root.FullName, "src", "SantaShift.Game", "Content", "models");
        foreach (var item in Winter.Shop.Where(i => i.Slot is not (ShopSlot.Village or ShopSlot.Hat or ShopSlot.Scarf or ShopSlot.Sled)))
        {
            Assert.NotEmpty(item.Pieces);
            Assert.All(item.Pieces, piece => Assert.True(File.Exists(Path.Combine(models, piece.Model + ".glb")), piece.Model));
        }
    }

    [Fact]
    public void Strings_of_lights_hang_from_posts_that_are_solid_once_bought()
    {
        var strings = Winter.Yard.Props.Where(q => q.Model == "village_light_string").ToList();
        var posts = Winter.Yard.Colliders.Where(c => c.Name == "light post").ToList();
        Assert.DoesNotContain(Winter.Yard.Props, q => q.Model == "village_bunting");
        Assert.Equal(strings.Count * 2, posts.Count);
        foreach (var q in strings)
            foreach (int end in new[] { -1, 1 })
            {
                double a = q.Yaw * Math.PI / 180, x = q.X + end * 3.05 * q.Scale * Math.Cos(a), z = q.Z - end * 3.05 * q.Scale * Math.Sin(a);
                Assert.Contains(posts, c => c.Needs == q.Needs && Math.Abs(c.X - x) < 0.05 && Math.Abs(c.Z - z) < 0.05);
            }
    }

    [Fact]
    public void Progress_saved_before_the_update_loads_with_everything_kept()
    {
        string dir = Path.Combine(Path.GetTempPath(), "santashift-old-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            File.WriteAllText(Path.Combine(dir, "progress.json"), """
                { "schemaVersion": 1, "toysDelivered": 340, "coalDelivered": 88, "bestRound": 7, "roundsCleared": 33, "runsPlayed": 5,
                  "unlocked": ["perk_shovel", "hat_gold", "head_start"], "hat": "hat_gold" }
                """);
            var save = new SaveData(new JsonFileStore(dir));
            var p = save.LoadProgress();
            Assert.Equal((340, 88, 7, 33, 5), (p.ToysDelivered, p.CoalDelivered, p.BestRound, p.RoundsCleared, p.RunsPlayed));
            Assert.Equal("hat_gold", p.Hat);
            Assert.Equal(0, p.Tokens);
            p.EarnTokens(9);
            p.Tally("sled_runs", 2);
            SnowmanBuilder.Add(p.Snowmen, 6, 1, ["#C8323A"], ["Keith"]);
            save.SaveProgress(p);
            var again = save.LoadProgress();
            Assert.Equal((9, 2, 1), (again.Tokens, again.Count("sled_runs"), again.Snowmen.Count));
            Assert.Equal("Keith", again.Snowmen[0].Name);
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void Something_from_the_yard_lasts_one_shift_only()
    {
        var run = new RunProgress(GameMode.Standard);
        run.BoostNextShift(m => m with { RibbonTimeMultiplier = 0.9 });
        run.BoostNextShift(m => m with { Wobble = 1, ScoreMultiplier = m.ScoreMultiplier + 0.15 });
        Assert.Equal(0.9, run.ShiftModifiers.RibbonTimeMultiplier, 5);
        Assert.Equal(1.15, run.ShiftModifiers.ScoreMultiplier, 5);
        Assert.True(run.HasMittens && run.Tipsy);
        run.CompleteRound(new RunState { Delivered = 9 }, 9);
        Assert.Equal(0, run.ShiftModifiers.Wobble);
        Assert.Equal(1, run.ShiftModifiers.ScoreMultiplier, 5);
    }

    [Fact]
    public void Outdoor_keys_may_share_with_the_bench_but_not_with_walking()
    {
        var b = ControlBindings.Defaults();
        b.SetPad(ControlBindings.Part1, "RightTrigger1"); // the throw button too
        Assert.Equal("RightTrigger1", b.PadFor(ControlBindings.Throw));
        b.SetKey(ControlBindings.Throw, 0, "W");
        Assert.Equal("", b.KeyAt(ControlBindings.MoveUp, 0));
        var kept = b.Normalized();
        Assert.Equal("W", kept.KeyAt(ControlBindings.Throw, 0));
        Assert.Equal(kept.PadFor(ControlBindings.Part1), kept.PadFor(ControlBindings.Throw));
    }
}
