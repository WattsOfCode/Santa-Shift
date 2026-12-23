using SantaShift.Core.Content;
using SantaShift.Core.Models;

namespace SantaShift.Core.Rules;

/// <summary>
/// The helper elves. Each runs a small state machine (see <see cref="HelperPhase"/>): look for something to do, walk to
/// where it starts, do it, carry the result where it goes. They follow the fixed <see cref="WaypointGraph"/>, step aside
/// softly instead of colliding (so nobody can be trapped), and use the same delivery rules as the player.
///
/// Santa's rule changes throw them: a rush makes them panic and drop things, a new ribbon colour leaves the ribbon elf
/// tying the old one, a toy craze sends the stocker to the wrong bin. Using the use key beside one sets it straight.
/// Everything is worked out from the state and the tick, so a shift with the same seed always plays out the same.
/// </summary>
public sealed class HelperSystem(GameContent content, OrderSystem orders)
{
    private readonly Tuning _t = content.Tuning;
    private HelperTuning H => _t.Helpers;

    /// <summary>The map, shared by every shift with this content.</summary>
    private readonly WaypointGraph _map = content.WaypointGraph;

    private readonly Station? _tray = content.Stations.FirstOrDefault(s => s.Type == StationType.Tray);
    private readonly Station _shipping = content.Stations.First(s => s.Type == StationType.Shipping);
    private readonly Station? _ribbon = content.Stations.FirstOrDefault(s => s.Type == StationType.Ribbon);
    private readonly Station? _coal = content.Stations.FirstOrDefault(s => s.Type == StationType.Coal);
    private readonly Station? _supply = content.Stations.FirstOrDefault(s => s.Type == StationType.Supply);

    /// <summary>Puts the crew at their posts at the start of a shift. Without an out tray there is no work for them.</summary>
    public void Muster(RunState state, IEnumerable<HelperSpec> crew)
    {
        state.Helpers.Clear();
        if (_tray == null) return;
        int n = 0;
        foreach (var spec in crew)
        {
            var home = HomeFor(spec.Role, n++);
            state.Helpers.Add(new Helper { Spec = spec, Home = home, Position = home, PhaseEndTick = _t.Ticks(0.6 * n) });
        }
    }

    /// <summary>Waiting spots near each one's work, spread out so a big crew doesn't stand in a heap.</summary>
    private Point2 HomeFor(HelperRole role, int n)
    {
        var tray = _tray!;
        var anchor = role switch
        {
            HelperRole.Runner => new Point2(tray.Body.Right + 46, tray.Body.Y + 6),
            HelperRole.Ribbon when _ribbon != null => new Point2(_ribbon.Interact.X - 64, _ribbon.Interact.Y + 8),
            HelperRole.Stocker when _supply != null => new Point2(_supply.Interact.X + 26, _supply.Interact.Y + 34),
            _ => new Point2(tray.Body.Right + 60, tray.Body.Y + 40),
        };
        for (int k = 0; k < 24; k++) // the first free spot on a small spiral round the anchor
        {
            double a = (n + k) * 2.4, r = k == 0 ? (n % 3) * 14 : 10 + k * 5;
            var p = new Point2(anchor.X + Math.Cos(a) * r, anchor.Y + Math.Sin(a) * r);
            if (!_map.Blocked(p)) return p;
        }
        return anchor;
    }

    public void Update(RunState state, List<SimEvent> output)
    {
        if (state.Helpers.Count == 0) return;
        bool cocoa = state.Events.CocoaActive(state.Tick);
        foreach (var h in state.Helpers)
        {
            h.Walking = false;
            if (h.EmoteEndTick <= state.Tick && h.Emote != HelperEmote.None && h.StuckOn == null) h.Emote = HelperEmote.None;
            if (h.StuckOn != null && state.Tick >= state.Events.MemoEndTick) Recover(h, state); // the rule went back: right again by luck
            if (cocoa)
            {
                h.Working = false;
                Show(h, HelperEmote.Cocoa, state.Events.CocoaEndTick);
            }
            else Step(h, state, output);
            StepAside(h, state);
        }
    }

    // ================================================================ the state machine

    private void Step(Helper h, RunState state, List<SimEvent> output)
    {
        switch (h.Phase)
        {
            case HelperPhase.Idle:
                h.Working = false;
                Walk(h, state);
                if (state.Tick >= h.PhaseEndTick) h.Phase = HelperPhase.EvaluateNeeds;
                break;

            case HelperPhase.EvaluateNeeds:
                if (NextJob(h, state) is { } job)
                {
                    h.Job = job;
                    h.Phase = HelperPhase.GoToSource;
                    Go(h, job.Kind == HelperJobKind.PickUpDropped ? h.DroppedAt : Spot(job.SourceStation));
                }
                else
                {
                    if (h.Position.DistanceTo(h.Home) > 30 && h.Route.Count == 0) Go(h, h.Home);
                    Rest(h, state, 0.4);
                }
                break;

            case HelperPhase.GoToSource:
                if (!StillWorthIt(h, state)) { Give(h, state); break; }
                if (!Walk(h, state)) break;
                Face(h, h.Job!.SourceStation);
                h.Phase = HelperPhase.PerformAction;
                h.PhaseEndTick = state.Tick + _t.Ticks(h.Job.Kind == HelperJobKind.FetchCoal ? H.ShovelSeconds : H.PickUpSeconds);
                h.Working = h.Job.Kind == HelperJobKind.FetchCoal;
                break;

            case HelperPhase.PerformAction:
                if (state.Tick < h.PhaseEndTick) break;
                h.Working = false;
                if (!TakeFromSource(h, state)) { Give(h, state); break; }
                h.Phase = HelperPhase.CarryTarget;
                Go(h, Spot(h.Job!.TargetStation));
                break;

            case HelperPhase.CarryTarget:
                if (!Walk(h, state)) break;
                Face(h, h.Job!.TargetStation);
                h.Phase = HelperPhase.Deliver;
                h.Working = h.Job.Kind == HelperJobKind.TieRibbon;
                h.PhaseEndTick = state.Tick + _t.Ticks(h.Working ? H.RibbonSeconds : H.PutDownSeconds);
                break;

            case HelperPhase.Deliver:
                if (state.Tick < h.PhaseEndTick) break;
                h.Working = false;
                HandOver(h, state, output);
                break;

            case HelperPhase.Panic:
                if (state.Tick >= h.PhaseEndTick) { Settle(h, state); break; }
                // Tight little circles, arms in the air.
                double a = state.Tick * 0.14 + h.Name.Length;
                Move(h, Math.Cos(a), Math.Sin(a), Speed(state) * 0.9);
                break;

            case HelperPhase.Confused:
                if (state.Tick >= h.PhaseEndTick) { Settle(h, state); break; }
                h.Facing = (Math.Sin(state.Tick * 0.05 + h.Name.Length), Math.Cos(state.Tick * 0.05)); // looking about
                break;
        }
    }

    /// <summary>The most useful thing this helper can do now, or null.</summary>
    private HelperJob? NextJob(Helper h, RunState state)
    {
        if (h.Dropped != null) return new HelperJob(HelperJobKind.PickUpDropped, "", _shipping.Id, h.Dropped.Revision);
        if (h.Carried != null) return new HelperJob(HelperJobKind.ReturnToTray, _tray!.Id, _tray.Id, h.Carried.Revision);
        return h.Role switch
        {
            HelperRole.Runner => ShippingJob(h, state),
            HelperRole.Ribbon => RibbonJob(h, state),
            _ => StockJob(h, state),
        };
    }

    /// <summary>Runner: the item on the tray whose order runs out first.</summary>
    private HelperJob? ShippingJob(Helper h, RunState state)
    {
        Item? best = null;
        long deadline = long.MaxValue;
        foreach (var item in state.Tray)
            if (!Taken(item, h, state) && orders.FindMatch(state, item) is { } order && order.DeadlineTick < deadline)
                (best, deadline) = (item, order.DeadlineTick);
        return best == null ? null : new HelperJob(HelperJobKind.ShipFromTray, _tray!.Id, _shipping.Id, best.Revision);
    }

    /// <summary>
    /// Ribbon elf: a toy on the tray that no order takes as it is, but one would with a ribbon. It reads the colour off the
    /// letter, unless it is stuck on an old one: then that is the colour everything gets. Once set straight it also fixes
    /// toys it tied wrong.
    /// </summary>
    private HelperJob? RibbonJob(Helper h, RunState state)
    {
        if (_ribbon == null) return null;
        foreach (var item in state.Tray)
        {
            if (item.Stage != ItemStage.Assembled || Taken(item, h, state) || orders.FindMatch(state, item) != null) continue;
            if (item.HasRibbon && (!item.TiedByHelper || h.StuckOn != null)) continue;
            var wants = state.LiveOrders
                .Where(o => !o.Naughty && o.RequiresRibbon && o.ToyId == item.ToyId && o.Variant == item.Variant && o.DeadlineTick >= state.Tick)
                .OrderBy(o => o.DeadlineTick).FirstOrDefault();
            if (wants == null) continue;
            string? colour = h.StuckOn ?? wants.RibbonColor ?? _t.RibbonColors.FirstOrDefault()?.Id;
            return new HelperJob(HelperJobKind.TieRibbon, _tray!.Id, _ribbon.Id, item.Revision, Colour: colour);
        }
        return null;
    }

    /// <summary>Stocker: a bin that is short comes first, then coal for a naughty child, then topping up a low bin.</summary>
    private HelperJob? StockJob(Helper h, RunState state)
    {
        bool sled = _supply != null && state.LimitedKits;
        if (sled && h.StuckOn is { } wrong && BinFor(wrong) is { } wrongBin)
            return new HelperJob(HelperJobKind.RestockBin, _supply!.Id, wrongBin.Id, ToyId: wrong);
        if (sled)
            foreach (var bin in Bins(state))
                if (state.KitsLeft(bin.ToyId!) is <= 0 && !BeingStocked(bin.ToyId!, h, state)
                    && state.LiveOrders.Any(o => !o.Naughty && o.ToyId == bin.ToyId))
                    return new HelperJob(HelperJobKind.RestockBin, _supply!.Id, bin.Id, ToyId: bin.ToyId);
        if (_coal != null)
        {
            int wanted = state.LiveOrders.Count(o => o.Naughty);
            int ready = state.Tray.Count(i => i.IsCoal) + (state.CarriedItem is { IsCoal: true } ? 1 : 0)
                + state.Helpers.Count(o => o != h && (o.Carried is { IsCoal: true } || o.Job?.Kind == HelperJobKind.FetchCoal));
            if (wanted > ready && state.Tray.Count < H.TrayCapacity)
                return new HelperJob(HelperJobKind.FetchCoal, _coal.Id, _tray!.Id);
        }
        if (sled && state.Tick >= state.NextTopUpTick)
            foreach (var bin in Bins(state).OrderBy(b => state.KitsLeft(b.ToyId!)))
                if (state.KitsLeft(bin.ToyId!) is <= 1 && !BeingStocked(bin.ToyId!, h, state))
                {
                    state.NextTopUpTick = state.Tick + _t.Ticks(H.TopUpSeconds);
                    return new HelperJob(HelperJobKind.RestockBin, _supply!.Id, bin.Id, ToyId: bin.ToyId);
                }
        return null;
    }

    private IEnumerable<Station> Bins(RunState state) => content.Stations.Where(s =>
        s.Type == StationType.Dispenser && s.ToyId != null && content.FindToy(s.ToyId) is { } toy && toy.InRound(state.Round));

    private Station? BinFor(string toyId) => content.Stations.FirstOrDefault(s => s.Type == StationType.Dispenser && s.ToyId == toyId);

    private static bool BeingStocked(string toyId, Helper self, RunState state) =>
        state.Helpers.Any(o => o != self && o.Job is { Kind: HelperJobKind.RestockBin } j && j.ToyId == toyId);

    /// <summary>Another helper is already on its way for this item.</summary>
    private static bool Taken(Item item, Helper self, RunState state) =>
        state.Helpers.Any(o => o != self && o.Job is { } j && j.ItemRevision == item.Revision && o.Phase == HelperPhase.GoToSource);

    /// <summary>On the way to the tray: the item may be gone (the player took it) or its order may have run out.</summary>
    private bool StillWorthIt(Helper h, RunState state) => h.Job switch
    {
        { Kind: HelperJobKind.ShipFromTray } j => state.Tray.FirstOrDefault(i => i.Revision == j.ItemRevision) is { } item && orders.FindMatch(state, item) != null,
        { Kind: HelperJobKind.TieRibbon } j => state.Tray.Any(i => i.Revision == j.ItemRevision),
        { Kind: HelperJobKind.PickUpDropped } => h.Dropped != null,
        null => false,
        _ => true,
    };

    private bool TakeFromSource(Helper h, RunState state)
    {
        var job = h.Job!;
        switch (job.Kind)
        {
            case HelperJobKind.PickUpDropped:
                h.Carried = h.Dropped;
                h.Dropped = null;
                // Coal and finished toys go on to the chute if somebody still wants them; everything else back to the tray.
                h.Job = h.Carried != null && h.Role == HelperRole.Runner && orders.FindMatch(state, h.Carried) != null
                    ? new HelperJob(HelperJobKind.ShipFromTray, _tray!.Id, _shipping.Id, h.Carried.Revision)
                    : h.Carried is { IsSupply: true } && job.ToyId != null
                        ? new HelperJob(HelperJobKind.RestockBin, _supply!.Id, BinFor(job.ToyId)!.Id, ToyId: job.ToyId)
                        : new HelperJob(HelperJobKind.ReturnToTray, _tray!.Id, _tray.Id);
                return h.Carried != null;
            case HelperJobKind.RestockBin:
                h.Carried = Item.Supply(state.NextId());
                return true;
            case HelperJobKind.FetchCoal:
                h.Carried = Item.Coal(state.NextId());
                return true;
            case HelperJobKind.ReturnToTray:
                return h.Carried != null;
            default:
                int at = state.Tray.FindIndex(i => i.Revision == job.ItemRevision);
                if (at < 0) return false;
                h.Carried = state.Tray[at];
                state.Tray.RemoveAt(at);
                return true;
        }
    }

    private void HandOver(Helper h, RunState state, List<SimEvent> output)
    {
        var job = h.Job!;
        var item = h.Carried;
        h.Job = null;
        if (item == null) { Rest(h, state, RestSeconds(h.Role)); return; }
        switch (job.Kind)
        {
            case HelperJobKind.ShipFromTray:
                if (orders.FindMatch(state, item) is { } order)
                {
                    h.Carried = null;
                    state.HelperDelivered++;
                    orders.Complete(state, item, order, output, helper: h.Name);
                    Show(h, HelperEmote.Happy, state.Tick + _t.Ticks(1.2));
                    Rest(h, state, RestSeconds(h.Role));
                }
                else // the letter ran out on the way: take it back for somebody else
                {
                    Show(h, HelperEmote.Crossed, state.Tick + _t.Ticks(1.5));
                    TakeBack(h);
                }
                break;

            case HelperJobKind.TieRibbon:
                item.HasRibbon = true;
                item.TiedByHelper = true;
                item.RibbonColor = job.Colour;
                item.Revision = state.NextId();
                h.LastColour = job.Colour;
                state.UseRibbon(job.Colour, _t);
                output.Add(new SimEvent(SimEventType.HelperTied, ToyId: item.ToyId, Helper: h.Name));
                TakeBack(h);
                break;

            case HelperJobKind.RestockBin:
                h.Carried = null;
                state.KitStock[job.ToyId!] = state.KitStock.GetValueOrDefault(job.ToyId!) + _t.ResupplyKits + state.Modifiers.ExtraSupplyKits;
                output.Add(new SimEvent(SimEventType.HelperRestocked, ToyId: job.ToyId, Helper: h.Name));
                Rest(h, state, RestSeconds(h.Role));
                break;

            default: // coal, or an item coming back
                h.Carried = null;
                state.Tray.Add(item);
                output.Add(new SimEvent(SimEventType.HelperPlaced, ToyId: item.ToyId, Helper: h.Name));
                Rest(h, state, RestSeconds(h.Role) * (job.Kind == HelperJobKind.ReturnToTray ? 0.3 : 1));
                break;
        }
    }

    private void TakeBack(Helper h)
    {
        h.Job = new HelperJob(HelperJobKind.ReturnToTray, _tray!.Id, _tray.Id);
        h.Phase = HelperPhase.CarryTarget;
        Go(h, Spot(_tray.Id));
    }

    private double RestSeconds(HelperRole role) => role switch
    {
        HelperRole.Runner => H.RunnerRestSeconds,
        HelperRole.Ribbon => H.RibbonRestSeconds,
        _ => H.StockerRestSeconds,
    };

    private void Rest(Helper h, RunState state, double seconds)
    {
        h.Phase = HelperPhase.Idle;
        h.PhaseEndTick = state.Tick + _t.Ticks(seconds);
    }

    /// <summary>Drops the current errand (nothing in hand yet) and looks again shortly.</summary>
    private void Give(Helper h, RunState state)
    {
        h.Job = null;
        h.Route.Clear();
        Rest(h, state, 0.3);
    }

    // ================================================================ rule-shift comedy

    /// <summary>One of Santa's changes has just started: everyone reacts in their own way.</summary>
    public void OnRuleShift(RunState state, SantaEventType type, List<SimEvent> output)
    {
        foreach (var h in state.Helpers)
        {
            bool upset = true;
            switch (type)
            {
                case SantaEventType.Rush:
                    if (h.Role == HelperRole.Ribbon) Muddle(h, state, H.ConfusedSeconds * 0.5, HelperEmote.Sweat);
                    else Panic(h, state);
                    break;
                case SantaEventType.RibbonColour when h.Role == HelperRole.Ribbon:
                    // Misses the memo and carries on with an old colour until somebody says so.
                    string now = state.Events.DecreedColour ?? "";
                    h.StuckOn = h.LastColour is { } last && last != now ? last
                        : _t.RibbonColors.Select(c => c.Id).LastOrDefault(id => id != now);
                    Show(h, HelperEmote.Question, long.MaxValue);
                    break;
                case SantaEventType.ToyCraze when h.Role == HelperRole.Stocker:
                    h.StuckOn = Bins(state).Select(b => b.ToyId).FirstOrDefault(id => id != state.Events.CrazeToy);
                    Show(h, HelperEmote.Question, long.MaxValue);
                    break;
                case SantaEventType.CoalAudit when h.Role == HelperRole.Stocker:
                    Panic(h, state);
                    break;
                case SantaEventType.RibbonWindow when h.Role == HelperRole.Ribbon:
                    Muddle(h, state, H.ConfusedSeconds * 0.4, HelperEmote.Alarm);
                    break;
                case SantaEventType.CocoaBreak:
                    upset = false;
                    break;
                default: // it doesn't touch their job, but nobody likes a memo
                    Show(h, type == SantaEventType.RetooledBench ? HelperEmote.Crossed : HelperEmote.Question, state.Tick + _t.Ticks(2));
                    upset = false;
                    break;
            }
            if (upset) output.Add(new SimEvent(SimEventType.HelperUpset, Helper: h.Name));
        }
    }

    private void Panic(Helper h, RunState state)
    {
        Drop(h);
        h.Job = null;
        h.Route.Clear();
        h.Working = false;
        h.Phase = HelperPhase.Panic;
        h.PhaseEndTick = state.Tick + _t.Ticks(H.PanicSeconds);
        Show(h, HelperEmote.Alarm, h.PhaseEndTick);
    }

    private void Muddle(Helper h, RunState state, double seconds, HelperEmote emote)
    {
        Drop(h);
        h.Job = null;
        h.Route.Clear();
        h.Working = false;
        h.Phase = HelperPhase.Confused;
        h.PhaseEndTick = state.Tick + _t.Ticks(seconds);
        Show(h, emote, h.PhaseEndTick);
    }

    private static void Drop(Helper h)
    {
        if (h.Carried == null || h.Dropped != null) return;
        if (h.Carried.IsSupply) { h.Carried = null; return; } // crates are free: it fetches another
        (h.Dropped, h.DroppedAt, h.Carried) = (h.Carried, h.Position, null);
    }

    private void Settle(Helper h, RunState state)
    {
        h.Emote = HelperEmote.None;
        Rest(h, state, 0.2);
    }

    private void Recover(Helper h, RunState state)
    {
        h.StuckOn = null;
        h.Emote = HelperEmote.None;
        h.EmoteEndTick = state.Tick;
    }

    /// <summary>The nearest helper in reach that needs setting straight, or null.</summary>
    public Helper? InReach(RunState state)
    {
        Helper? best = null;
        double nearest = H.TalkRange;
        foreach (var h in state.Helpers)
        {
            double d = h.Position.DistanceTo(state.PlayerPosition);
            if (h.NeedsHelp && d < nearest) (best, nearest) = (h, d);
        }
        return best;
    }

    /// <summary>The player explains the new rule: the helper drops the old habit (or stops panicking) and gets on with it.</summary>
    public void SetStraight(Helper h, RunState state, List<SimEvent> output)
    {
        h.StuckOn = null;
        state.HelpersCalmed++;
        if (h.Phase is HelperPhase.Panic or HelperPhase.Confused) Rest(h, state, 0.2);
        else if (h.Phase == HelperPhase.GoToSource) Give(h, state); // on an errand for the old rule
        else if (h is { Phase: HelperPhase.CarryTarget or HelperPhase.Deliver, Job.Kind: HelperJobKind.TieRibbon, Carried: { } toy })
        {
            // Mid-ribbon: it switches to the colour the letters want.
            var wants = state.LiveOrders.Where(o => !o.Naughty && o.RequiresRibbon && o.ToyId == toy.ToyId && o.Variant == toy.Variant)
                .OrderBy(o => o.DeadlineTick).FirstOrDefault();
            if (wants?.RibbonColor != null) h.Job = h.Job with { Colour = wants.RibbonColor };
        }
        Show(h, HelperEmote.Happy, state.Tick + _t.Ticks(1.8));
        output.Add(new SimEvent(SimEventType.HelperCalmed, content.Dialogue.Message("helper_calmed", h.Name), Helper: h.Name));
    }

    private static void Show(Helper h, HelperEmote emote, long until) => (h.Emote, h.EmoteEndTick) = (emote, until);

    // ================================================================ walking

    private double Speed(RunState state) => H.Speed * state.Modifiers.HelperSpeedMultiplier / _t.TicksPerSecond;

    /// <summary>Where helpers stand to use a station: beside the player's spot (or across the tray), so they don't queue on it.</summary>
    private Point2 Spot(string stationId)
    {
        var s = content.Stations.First(st => st.Id == stationId);
        var across = new Point2(2 * s.Body.X - s.Interact.X, 2 * s.Body.Y - s.Interact.Y);
        double dx = s.Interact.X - s.Body.X, dy = s.Interact.Y - s.Body.Y, n = Math.Max(1, Math.Sqrt(dx * dx + dy * dy));
        var beside = new Point2(s.Interact.X - dy / n * 26, s.Interact.Y + dx / n * 26);
        var other = new Point2(s.Interact.X + dy / n * 26, s.Interact.Y - dx / n * 26);
        if (s.Type == StationType.Tray && !_map.Blocked(across)) return across;
        return !_map.Blocked(beside) ? beside : !_map.Blocked(other) ? other : s.Interact;
    }

    private void Go(Helper h, Point2 to)
    {
        h.Route.Clear();
        foreach (var p in _map.Route(h.Position, to)) h.Route.Enqueue(p);
    }

    private void Face(Helper h, string stationId)
    {
        if (content.Stations.FirstOrDefault(s => s.Id == stationId) is not { } s) return;
        h.Facing = (s.Body.X - h.Position.X, s.Body.Y - h.Position.Y);
    }

    /// <summary>One step along the route. True once there is nowhere left to go.</summary>
    private bool Walk(Helper h, RunState state)
    {
        double step = Speed(state);
        while (h.Route.TryPeek(out var next))
        {
            double d = h.Position.DistanceTo(next);
            // Corners only need to be brushed (being nudged aside must not make a helper turn back for one).
            if (d <= (h.Route.Count > 1 ? 14 : step)) { if (h.Route.Count == 1) h.Position = next; h.Route.Dequeue(); continue; }
            h.Position = new Point2(h.Position.X + (next.X - h.Position.X) / d * step, h.Position.Y + (next.Y - h.Position.Y) / d * step);
            h.Facing = (next.X - h.Position.X, next.Y - h.Position.Y);
            h.Walking = true;
            return false;
        }
        return true;
    }

    private void Move(Helper h, double dx, double dy, double step)
    {
        var p = new Point2(h.Position.X + dx * step, h.Position.Y + dy * step);
        h.Facing = (dx, dy);
        h.Walking = true;
        if (!_map.Blocked(p)) h.Position = p;
    }

    /// <summary>
    /// Soft pushback: a helper too close to the player or another helper slides away, more the closer they are. The
    /// player is never pushed or stopped, so a crew can't pin anyone against a table.
    /// </summary>
    private void StepAside(Helper h, RunState state)
    {
        double px = 0, py = 0;
        void From(Point2 other, double radius, int tieBreak)
        {
            double dx = h.Position.X - other.X, dy = h.Position.Y - other.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (d >= radius) return;
            if (d < 0.01) (dx, dy, d) = (Math.Cos(tieBreak), Math.Sin(tieBreak), 1); // exactly on top of each other
            double push = 1 - Math.Min(d, radius) / radius;
            px += dx / d * push;
            py += dy / d * push;
        }
        From(state.PlayerPosition, H.PersonalSpace + 4, 1);
        for (int i = 0; i < state.Helpers.Count; i++)
            if (state.Helpers[i] != h) From(state.Helpers[i].Position, H.PersonalSpace, i + h.Name.Length);
        if (px == 0 && py == 0) return;
        double strength = Speed(state) * 1.1;
        var p = new Point2(h.Position.X + px * strength, h.Position.Y + py * strength);
        if (!_map.Blocked(p)) h.Position = p;
    }
}
