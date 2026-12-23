using SantaShift.Core.Content;
using SantaShift.Core.Models;

namespace SantaShift.Core.Rules;

/// <summary>Fires Santa's scheduled warnings and policy changes (GDD section 10).</summary>
public sealed class EventSystem(GameContent content)
{
    private readonly Tuning _t = content.Tuning;

    public void Update(RunState state, List<SimEvent> output)
    {
        long tick = state.Tick;
        var fired = state.Events.FiredEventIds;

        if (state.EventPlan.Count == 0) state.EventPlan.AddRange(content.Events);
        EndMemo(state, output);
        foreach (var e in state.EventPlan)
        {
            if (tick >= _t.Ticks(e.WarnAt) && fired.Add(e.Id + ":warn"))
                output.Add(CueEvent(SimEventType.PolicyWarning, e.WarningCue, WarningArgument(state, e)));

            if (tick >= _t.Ticks(e.StartAt) && fired.Add(e.Id + ":start"))
            {
                state.RuleShifts.Add(e.Type);
                if (e.Type is not (SantaEventType.RibbonWindow or SantaEventType.Rush)) { StartMemo(state, e, output); continue; }
                if (e.Type == SantaEventType.RibbonWindow)
                    state.Events.RibbonWindowEndTick = _t.Ticks(e.EndAt ?? e.StartAt);
                else if (e.EndAt is { } end)
                    state.Events.RushWindowEndTick = _t.Ticks(end); // a stretch of rush orders
                else
                    state.Events.PendingRush = true; // consumed only when an order is actually created

                if (e.StartCue != null) output.Add(CueEvent(SimEventType.PolicyStarted, e.StartCue));
            }
        }

        // Notices at the start of a shift, a moment after the first letters (so a naughty letter doesn't hide them).
        // The first shift with the finished toy cart says so, after the others.
        if (state.Cart.Built && state.Round == _t.Cart.Parts.Length + 1 && tick >= _t.Ticks(state.RushShift ? 13 : 7)
            && fired.Add("cart_ready"))
            output.Add(CueEvent(SimEventType.PolicyStarted, "cart_ready"));
        // The first shift with a helper says how to put them to work.
        if (state.Helpers.Count > 0 && state.Round == _t.Helpers.FirstHelperFromRound && tick >= _t.Ticks(8) && fired.Add("helper_first"))
            output.Add(CueEvent(SimEventType.PolicyStarted, "helper_first"));
        // A toy's first round (the boat): Santa introduces it, with its own cue ("new_toy_boat") when dialogue.json has one.
        foreach (var toy in content.Toys.Where(t => t.FromRound > 1 && t.FromRound == state.Round))
            if (tick >= _t.Ticks(7) && fired.Add("new_toy_" + toy.Id) && content.Dialogue.Cue("new_toy_" + toy.Id) != null)
                output.Add(CueEvent(SimEventType.PolicyStarted, "new_toy_" + toy.Id));
        if (state.RushShift && tick >= _t.Ticks(1) && fired.Add("rush_shift"))
            output.Add(CueEvent(SimEventType.PolicyStarted, "rush_shift"));
        if (tick >= _t.Ticks(state.RushShift ? 7 : 1) && fired.Add("assembly_policy")
            && _t.Assembly.PolicyChange(state.Mode, state.Round) is { } cue)
            output.Add(CueEvent(SimEventType.PolicyStarted, cue));
    }

    private SimEvent CueEvent(SimEventType type, string? cueId, string argument = "")
    {
        var cue = content.Dialogue.Cue(cueId);
        return new SimEvent(type, Text: cue?.Text.Replace("{0}", argument), SantaLine: cue?.Santa.Replace("{0}", argument));
    }

    // ================================================================ memos

    /// <summary>
    /// Decides a shift's rule changes. Round 1 and the lesson keep the usual four; from the second round Santa swaps two of
    /// them (three from round 5) for memos from the pool. One ribbon window or colour and one rush always stay, so every
    /// shift tests the basics. The same seed gives the same shift.
    /// </summary>
    public void PlanEvents(RunState state, int seed)
    {
        state.EventPlan.Clear();
        state.EventPlan.AddRange(content.Events.OrderBy(e => e.StartAt));
        if (state.Tutorial || state.Round < 2) return;
        var random = new Random(seed * 397 ^ state.Round);
        var pool = content.Memos.Where(m => m.InRound(state.Round) && Possible(state, m)).OrderBy(_ => random.Next()).ToList();
        // Swappable slots: at most one of the ribbon windows and one of the rushes to begin with.
        var ribbons = state.EventPlan.Where(e => e.Type == SantaEventType.RibbonWindow).OrderBy(_ => random.Next()).Skip(1);
        var rushes = state.EventPlan.Where(e => e.Type == SantaEventType.Rush).OrderBy(_ => random.Next()).Skip(state.RushShift ? 0 : 1);
        var slots = ribbons.Concat(rushes).OrderBy(e => e.StartAt).Take(state.Round >= 5 ? 3 : 2).ToList();
        foreach (var (slot, memo) in slots.Zip(pool))
        {
            double length = memo.Seconds > 0 ? memo.Seconds : (slot.EndAt ?? slot.StartAt + 30) - slot.StartAt;
            state.EventPlan[state.EventPlan.IndexOf(slot)] = new SantaEvent
            {
                Id = memo.Id, Type = memo.Type, WarnAt = slot.WarnAt, StartAt = slot.StartAt, EndAt = slot.StartAt + length,
                WarningCue = memo.WarningCue, StartCue = memo.StartCue,
            };
        }
        if (_t.RibbonColors.Length > 0) state.Events.DecreedColour = _t.RibbonColors[random.Next(_t.RibbonColors.Length)].Id;
        var toys = _t.ToySequence.Where(id => content.FindToy(id)?.InRound(state.Round) ?? false).ToArray();
        if (toys.Length > 0) state.Events.CrazeToy = toys[random.Next(toys.Length)];
    }

    private bool Possible(RunState state, SantaEvent memo) => memo.Type switch
    {
        SantaEventType.RibbonColour => _t.RibbonColors.Length > 1 && content.Stations.Any(s => s.Type == StationType.Ribbon),
        SantaEventType.CoalAudit => content.HasCoal,
        SantaEventType.RetooledBench => _t.Assembly.ShowRecipes(state.Mode, state.Round), // nothing to hide once it's from memory
        _ => true,
    };

    private string WarningArgument(RunState state, SantaEvent e) => e.Type switch
    {
        SantaEventType.RibbonColour => _t.FindRibbon(state.Events.DecreedColour)?.Name.ToUpperInvariant() ?? "",
        SantaEventType.ToyCraze => content.FindToy(state.Events.CrazeToy ?? "")?.Name ?? "",
        _ => "",
    };

    private void StartMemo(RunState state, SantaEvent e, List<SimEvent> output)
    {
        var ev = state.Events;
        ev.Memo = e.Type;
        ev.MemoEndTick = _t.Ticks(e.EndAt ?? e.StartAt + 30);
        switch (e.Type)
        {
            case SantaEventType.CoalAudit: ev.CoalOrdersLeft = 2; break;
            case SantaEventType.RetooledBench: ev.BenchHiddenEndTick = ev.MemoEndTick; break;
            case SantaEventType.CocoaBreak: ev.CocoaEndTick = ev.MemoEndTick; break;
        }
        if (e.StartCue != null) output.Add(CueEvent(SimEventType.PolicyStarted, e.StartCue, WarningArgument(state, e)));
    }

    private static void EndMemo(RunState state, List<SimEvent> output)
    {
        if (state.Events.Memo == null || state.Tick < state.Events.MemoEndTick) return;
        state.Events.Memo = null;
        state.Events.CoalOrdersLeft = 0;
        output.Add(new SimEvent(SimEventType.MemoEnded));
    }
}
