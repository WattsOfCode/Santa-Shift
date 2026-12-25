using SantaShift.Core.Content;
using SantaShift.Core.Models;

namespace SantaShift.Core.Rules;

/// <summary>
/// Runs one shift. Call <see cref="Step"/> 60 times per simulated second.
/// The step order follows GDD section 11: shift end, events, new orders, movement and crafting,
/// interactions (shipping), then expirations.
/// </summary>
public sealed class Simulation
{
    public GameContent Content { get; }
    public RunState State { get; }

    private readonly PlayerMotion _motion;
    private readonly CraftingSystem _crafting;
    private readonly CartSystem _cart;
    private readonly OrderSystem _orders;
    private readonly EventSystem _events;
    private readonly HelperSystem _helpers;
    private readonly List<SimEvent> _pending = new();

    /// <param name="naughty">Children on the run's naughty list: their orders want coal from the fireplace.</param>
    /// <param name="modifiers">The run's perks, combined (see <see cref="RunProgress.Modifiers"/>).</param>
    /// <param name="cartParts">Toy cart parts built so far this run (see <see cref="RunProgress.CartParts"/>); the cart works with all of them.</param>
    /// <param name="crew">The helper elves on this shift (see <see cref="RunProgress.Crew"/>).</param>
    /// <param name="seed">Decides which memos Santa draws from the second round on.</param>
    public Simulation(GameContent content, GameMode mode, int round = 1, IEnumerable<string>? naughty = null,
        RunModifiers? modifiers = null, double? spirit = null, bool tutorial = false, int cartParts = 0,
        IEnumerable<HelperSpec>? crew = null, int seed = 0)
    {
        Content = content;
        State = new RunState
        {
            Mode = mode, Round = Math.Max(1, round), PlayerPosition = content.PlayerStart,
            NaughtyChildren = (naughty ?? []).ToHashSet(),
            LimitedKits = content.HasSupply,
            Modifiers = modifiers ?? RunModifiers.None,
            Tutorial = tutorial,
            RushShift = !tutorial && content.Tuning.Rounds.IsRushShift(Math.Max(1, round)),
            Spirit = Math.Clamp(spirit ?? content.Tuning.Spirit.Start, 0, content.Tuning.Spirit.Max),
            Cart = CartSystem.NewCart(content.Tuning, cartParts),
        };
        _motion = new PlayerMotion(content);
        _crafting = new CraftingSystem(content);
        _cart = new CartSystem(content);
        _orders = new OrderSystem(content);
        _events = new EventSystem(content);
        _helpers = new HelperSystem(content, _orders);
        _orders.PlanShift(State); // Santa's sack for the shift: decides the letters and fills the kit bins once
        _events.PlanEvents(State, seed);
        _helpers.Muster(State, crew ?? []);
    }

    public Tuning Tuning => Content.Tuning;
    public long RemainingShiftTicks => Math.Max(0, Tuning.ShiftTicks - State.Tick);
    public int Quota => Tuning.QuotaFor(State.Mode, State.Round);

    /// <summary>Santa's verdict on the shift, as a dialogue.json cue id (meaningful once the shift has ended).</summary>
    public string ReviewCueId =>
        State.SpiritOut ? "spirit_out"
        : State.Delivered < Quota ? "review_miss"
        : State.PunchedOut ? "punched_out" : "review_pass";

    public void Step(PlayerCommand cmd)
    {
        if (State.Phase != RunPhase.Playing) return;

        if (State.Tick >= Tuning.ShiftTicks) { EndShift(); return; }
        int firstEvent = _pending.Count;

        int shifts = State.RuleShifts.Count;
        _events.Update(State, _pending);
        for (int i = shifts; i < State.RuleShifts.Count; i++) _helpers.OnRuleShift(State, State.RuleShifts[i], _pending);
        _orders.SpawnScheduled(State, _pending);
        cmd = Settle(cmd);

        _motion.Move(State, cmd.MoveX, cmd.MoveY);
        _crafting.Update(State, cmd.IsMoving || cmd.Cancel, cmd.PartKey, _pending);
        _cart.Update(State, cmd.MoveX, cmd.MoveY, cmd.Cancel, cmd.PartKey, _pending);
        // "Ribbon applied" lasts while the elf stays at the ribbon station with that toy; coming back later says it already has one.
        if (State.FreshRibbonRevision is { } fresh && (State.CarriedItem?.Revision != fresh || SelectedStation()?.Type != StationType.Ribbon))
            State.FreshRibbonRevision = null;
        if (cmd.IsMoving || cmd.Cancel) State.RecyclePromptOpen = State.PunchPromptOpen = false;

        if (cmd.Interact)
        {
            int before = _pending.Count;
            Interact();
            if (_pending.Count > before) State.LastInteractTick = State.Tick;
            if (Busy && _walking) State.MoveLocked = true; // still walking as it set to work: that isn't walking off
        }
        if (State.Phase != RunPhase.Playing) return; // punched out: the shift is over

        _helpers.Update(State, _pending);
        if (State.Events.CocoaActive(State.Tick)) // a cocoa break: every waiting letter waits a little longer
            foreach (var order in State.LiveOrders) order.DeadlineTick++;
        foreach (var colour in State.RibbonUsed.Keys) // the ribbon rack fills itself back up, a spool every 12 seconds
            State.RibbonUsed[colour] = Math.Max(0, State.RibbonUsed[colour] - 1.0 / (12 * Tuning.TicksPerSecond));
        _orders.Expire(State, _pending);
        State.Tick++;
        if (UpdateSpirit(firstEvent)) EndShift(spiritOut: true);
    }

    /// <summary>The elf is in the middle of something that walking away would cancel.</summary>
    private bool Busy => State.IsWorking || State.RecyclePromptOpen || State.PunchPromptOpen || State.Cart.PickOpen;

    private bool _walking;

    /// <summary>
    /// Settles the raw input before the rules see it. A second press of use straight after one that did something is a
    /// bounce, not a choice. And if the elf was still walking when it set to work, the keys held then don't cancel the work:
    /// only letting go and moving again (or moving after a short moment) does.
    /// </summary>
    private PlayerCommand Settle(PlayerCommand cmd)
    {
        long lockTicks = Tuning.Ticks(Tuning.InteractDebounceSeconds);
        bool fresh = State.Tick - State.LastInteractTick < lockTicks;
        if (cmd.Interact && fresh) cmd = cmd with { Interact = false };
        _walking = cmd.IsMoving;
        if (!cmd.IsMoving || !Busy) State.MoveLocked = false;
        if (Busy && cmd.IsMoving && (State.MoveLocked || fresh)) cmd = cmd with { MoveX = 0, MoveY = 0 };
        return cmd;
    }

    /// <summary>The helper elf in reach who needs setting straight, when it is nearer than any station; else null.</summary>
    public Helper? SelectedHelper()
    {
        if (State.IsWorking || State.Cart.Pushing || _helpers.InReach(State) is not { } h) return null;
        double d = h.Position.DistanceTo(State.PlayerPosition);
        return d < NearestStation().Distance && !(_cart.Reach(State) is { } cart && cart < d) ? h : null;
    }

    /// <summary>Whether the bench lists the build combinations now (not in later rounds, nor while a memo hides them).</summary>
    public bool ShowRecipes => Tuning.Assembly.ShowRecipes(State.Mode, State.Round) && State.Tick >= State.Events.BenchHiddenEndTick;

    /// <summary>Returns and clears everything that happened since the last call.</summary>
    public IReadOnlyList<SimEvent> DrainEvents()
    {
        var copy = _pending.ToArray();
        _pending.Clear();
        return copy;
    }

    /// <summary>Pausing stops the clock and cancels a ribbon (the item is kept). The bench minigame just freezes.</summary>
    public void Pause()
    {
        if (State.Phase != RunPhase.Playing) return;
        CraftingSystem.CancelSilently(State, includeAssembly: false);
        State.RecyclePromptOpen = State.PunchPromptOpen = false;
        State.Cart.PickOpen = false;
        State.Phase = RunPhase.Paused;
    }

    public void Resume()
    {
        if (State.Phase == RunPhase.Paused) State.Phase = RunPhase.Playing;
    }

    /// <summary>
    /// The nearest station within reach; ties go to the smaller id so selection never flickers. Null when nothing is in
    /// reach, while pushing the cart, or when the parked toy cart is nearer (see <see cref="CartSelected"/>).
    /// </summary>
    public Station? SelectedStation()
    {
        if (State.Cart.Pushing) return null;
        var (station, distance) = NearestStation();
        return _cart.Reach(State) is { } cart && cart < distance ? null : station;
    }

    /// <summary>True when the parked, built toy cart is the nearest thing in reach (use then works on the cart).</summary>
    public bool CartSelected() => _cart.Reach(State) is { } cart && cart < NearestStation().Distance;

    private (Station? Station, double Distance) NearestStation()
    {
        Station? best = null;
        double bestDistance = double.MaxValue;
        foreach (var s in Content.Stations)
        {
            double distance = s.Interact.DistanceTo(State.PlayerPosition);
            if (distance > Tuning.InteractRange) continue;
            if (distance < bestDistance || (distance == bestDistance && string.CompareOrdinal(s.Id, best!.Id) < 0))
            {
                best = s;
                bestDistance = distance;
            }
        }
        return (best, bestDistance);
    }

    /// <summary>The prompt for the selected station, naming the actual action ("E  Assemble Train").</summary>
    public string? Prompt()
    {
        var d = Content.Dialogue;
        var item = State.CarriedItem;
        var station = SelectedStation();
        var cart = State.Cart;

        if (cart.PickOpen) return d.Message("cart_pick");
        if (cart.Pushing) return d.Message("prompt_cart_let_go", cart.Items.Count, Tuning.Cart.Capacity);
        if (CartSelected())
            return item == null
                ? d.Message(cart.Items.Count == 0 ? "prompt_cart_push" : "prompt_cart_open", cart.Items.Count, Tuning.Cart.Capacity)
                : item.Stage != ItemStage.Assembled ? d.Message("cart_toys_only")
                : cart.Items.Count >= Tuning.Cart.Capacity ? d.Message("cart_full", Tuning.Cart.Capacity)
                : d.Message("prompt_cart_load", ItemName(item), cart.Items.Count, Tuning.Cart.Capacity);

        if (State.Assembly != null) return d.Message("working_assemble", ToyName(item));
        if (State.RibbonPick != null) return d.Message("picking_ribbon");
        if (State.CraftingAction is { } timed)
            return timed.Type == CraftingType.Shovel ? d.Message("working_shovel") : d.Message("working_ribbon", ToyName(item));
        if (State.RecyclePromptOpen) return d.Message("prompt_recycle_confirm", ItemName(item));
        if (State.PunchPromptOpen)
            return State.Delivered >= Quota ? d.Message("prompt_punch_confirm") : d.Message("prompt_punch_confirm_short", State.Delivered, Quota);
        if (SelectedHelper() is { } helper) return d.Message(helper.StuckOn != null ? "prompt_helper_teach" : "prompt_helper_calm", helper.Name);
        if (station == null) return null;
        bool botched = item is { Stage: ItemStage.Botched };
        if (botched && station.Type is StationType.Bench or StationType.Ribbon or StationType.Shipping)
            return d.Message("botched_scrap_it");
        if (item is { IsCoal: true } && station.Type is StationType.Bench or StationType.Ribbon)
            return d.Message(station.Type == StationType.Bench ? "coal_not_a_kit" : "no_ribbon_for_coal");
        if (item is { IsSupply: true } && station.Type is StationType.Bench or StationType.Ribbon or StationType.Shipping)
            return d.Message("supply_goes_to_bin");

        return station.Type switch
        {
            StationType.Dispenser when item is not { IsSupply: true } && !Content.Toy(station.ToyId!).InRound(State.Round) =>
                d.Message("toy_not_yet", Content.Toy(station.ToyId!).Name, Content.Toy(station.ToyId!).FromRound),
            StationType.Dispenser => item is { IsSupply: true } ? d.Message("prompt_restock", Content.Toy(station.ToyId!).Name)
                : item != null ? d.Message("hands_full")
                : State.KitsLeft(station.ToyId!) is <= 0 ? d.Message("bin_empty", Content.Toy(station.ToyId!).Name)
                : d.Message("prompt_collect", Content.Toy(station.ToyId!).Name),
            StationType.Supply => item == null ? d.Message("prompt_supply") : d.Message("hands_full"),
            StationType.Bench => item is { Stage: ItemStage.Kit }
                ? d.Message("prompt_assemble", ToyName(item))
                : d.Message(item == null ? "bench_needs_kit" : "already_assembled"),
            StationType.Ribbon => item is { Stage: ItemStage.Assembled } and ({ HasRibbon: false } or { TiedByHelper: true })
                ? d.Message("prompt_ribbon", ToyName(item))
                : item is { HasRibbon: true } && item.Revision == State.FreshRibbonRevision ? RibbonApplied(item)
                : d.Message(item == null ? "ribbon_needs_toy" : item.HasRibbon ? "already_ribboned" : "assemble_first"),
            StationType.Tray => item is { Stage: ItemStage.Assembled or ItemStage.Coal }
                ? State.Tray.Count >= Tuning.Helpers.TrayCapacity ? d.Message("tray_full") : d.Message("prompt_tray_place", ItemName(item))
                : item != null ? d.Message("tray_finished_only")
                : State.Tray.Count > 0 ? d.Message("prompt_tray_take", ItemName(State.Tray[^1])) : d.Message("tray_empty"),
            StationType.Coal => item == null ? d.Message("prompt_coal") : d.Message("hands_full"),
            StationType.Clock => State.Delivered >= Quota ? d.Message("prompt_punch_out")
                : d.Message("prompt_punch_out_short", State.Delivered, Quota),
            StationType.Shipping => item is { Stage: ItemStage.Assembled or ItemStage.Coal }
                ? d.Message("prompt_ship", ItemName(item))
                : d.Message(item == null ? "nothing_to_ship" : "assemble_first"),
            StationType.Recycle when botched => d.Message("prompt_scrap_botched", ItemName(item)),
            StationType.Recycle => item != null
                ? d.Message("prompt_recycle", ItemName(item))
                : d.Message("nothing_to_recycle"),
            _ => null,
        };
    }

    /// <summary>"Train kit", "Train" or "Train with ribbon".</summary>
    public string ItemName(Item? item)
    {
        if (item == null) return Content.Dialogue.Message("empty_hands");
        if (item.IsCoal) return Content.Dialogue.Message("item_coal");
        if (item.IsSupply) return Content.Dialogue.Message("item_supply");
        string name = ToyName(item);
        if (item.Stage == ItemStage.Kit) return Content.Dialogue.Message("item_kit", name);
        if (item.Stage == ItemStage.Botched) return Content.Dialogue.Message("item_botched", name);
        if (!item.HasRibbon) return name;
        return Tuning.FindRibbon(item.RibbonColor) is { } colour
            ? Content.Dialogue.Message("item_ribboned_colour", name, colour.Name.ToLowerInvariant())
            : Content.Dialogue.Message("item_ribboned", name);
    }

    /// <summary>"Red ribbon applied! Ready to ship".</summary>
    private string RibbonApplied(Item item) => Tuning.FindRibbon(item.RibbonColor) is { } colour
        ? Content.Dialogue.Message("ribbon_applied_colour", colour.Name)
        : Content.Dialogue.Message("ribbon_applied");

    /// <summary>"Wheels", for a toy part id.</summary>
    public string PartName(string toyId, string partId) => _crafting.PartName(toyId, partId);

    /// <summary>The toy's name, or its variant's once built ("Big-Wheel Train").</summary>
    private string ToyName(Item? item) => item == null ? "" : Content.FindToy(item.ToyId)?.NameOf(item.Variant) ?? item.ToyId;

    /// <summary>The combinations a toy can be built with this round (the plain toy, plus any variants letters can ask for).</summary>
    public IReadOnlyList<ToyVariant> RecipesFor(Toy toy) => _crafting.RecipesFor(toy, State);

    private void Interact()
    {
        if (State.IsWorking) return; // already busy; ignore extra presses
        if (SelectedHelper() is { } helper) { _helpers.SetStraight(helper, State, _pending); return; }
        if (_cart.TryInteract(State, CartSelected(), _pending)) return;
        var station = SelectedStation();
        if (station == null) return;
        var d = Content.Dialogue;

        switch (station.Type)
        {
            case StationType.Dispenser:
                UseKitBin(station);
                break;

            case StationType.Supply:
                if (State.CarriedItem != null) { _pending.Add(new SimEvent(SimEventType.Rejected, d.Message("hands_full"))); break; }
                State.CarriedItem = Item.Supply(State.NextId());
                _pending.Add(new SimEvent(SimEventType.SupplyTaken));
                break;

            case StationType.Tray:
                UseTray();
                break;

            case StationType.Coal:
                _crafting.TryShovel(State, station, _pending);
                break;

            case StationType.Clock:
                // Punching out ends the shift at once, so it asks first (a second press confirms).
                if (!State.PunchPromptOpen) { State.PunchPromptOpen = true; _pending.Add(new SimEvent(SimEventType.PunchPrompt)); break; }
                State.PunchPromptOpen = false;
                PunchOut();
                break;

            case StationType.Bench or StationType.Ribbon or StationType.Shipping when State.CarriedItem is { IsSupply: true }:
                _pending.Add(new SimEvent(SimEventType.Rejected, d.Message("supply_goes_to_bin")));
                break;

            case StationType.Bench:
                _crafting.TryAssemble(State, station, _pending);
                break;

            case StationType.Ribbon:
                _crafting.TryRibbon(State, station, _pending);
                break;

            case StationType.Shipping:
                _orders.TryDeliver(State, _pending);
                break;

            case StationType.Recycle:
                if (State.CarriedItem == null) { _pending.Add(new SimEvent(SimEventType.Rejected, d.Message("nothing_to_recycle"))); break; }
                // A botched toy or a lump of coal is worth nothing, so it goes straight in without asking.
                if (!State.RecyclePromptOpen && State.CarriedItem.Stage is not (ItemStage.Botched or ItemStage.Coal or ItemStage.Supply)) { State.RecyclePromptOpen = true; _pending.Add(new SimEvent(SimEventType.RecyclePrompt)); break; }
                State.RecyclePromptOpen = false;
                string? wonky = State.CarriedItem.Stage == ItemStage.Botched ? State.CarriedItem.ToyId : null;
                State.CarriedItem = null;
                _pending.Add(new SimEvent(SimEventType.Recycled, d.Message("recycled"), ToyId: wonky)); // named only for a botched toy
                break;
        }
    }

    /// <summary>The out tray: a finished toy or coal goes down on it; empty hands take back the last thing put there.</summary>
    private void UseTray()
    {
        var d = Content.Dialogue;
        var item = State.CarriedItem;
        if (item == null)
        {
            if (State.Tray.Count == 0) { _pending.Add(new SimEvent(SimEventType.Rejected, d.Message("tray_empty"))); return; }
            State.CarriedItem = State.Tray[^1];
            State.Tray.RemoveAt(State.Tray.Count - 1);
            _pending.Add(new SimEvent(SimEventType.TrayTaken, ToyId: State.CarriedItem.ToyId));
            return;
        }
        if (item.Stage is not (ItemStage.Assembled or ItemStage.Coal)) { _pending.Add(new SimEvent(SimEventType.Rejected, d.Message("tray_finished_only"))); return; }
        if (State.Tray.Count >= Tuning.Helpers.TrayCapacity) { _pending.Add(new SimEvent(SimEventType.Rejected, d.Message("tray_full"))); return; }
        State.Tray.Add(item);
        State.CarriedItem = null;
        _pending.Add(new SimEvent(SimEventType.TrayPlaced, ToyId: item.ToyId));
    }

    /// <summary>
    /// A kit bin: hands out a kit (one less in stock when bins are limited), or takes a supply crate and restocks.
    /// </summary>
    private void UseKitBin(Station bin)
    {
        var d = Content.Dialogue;
        string toyId = bin.ToyId!;
        string name = Content.FindToy(toyId)?.Name ?? toyId;
        // A toy that comes later in the run (the boat): its bin gives no kits until then, but takes supply crates.
        if (State.CarriedItem is not { IsSupply: true } && Content.FindToy(toyId) is { } later && !later.InRound(State.Round))
        {
            _pending.Add(new SimEvent(SimEventType.Rejected, d.Message("toy_not_yet", name, later.FromRound), ToyId: toyId));
            return;
        }
        if (State.CarriedItem is { IsSupply: true })
        {
            State.CarriedItem = null;
            int kits = Tuning.ResupplyKits + State.Modifiers.ExtraSupplyKits;
            State.KitStock[toyId] = State.KitStock.GetValueOrDefault(toyId) + kits;
            _pending.Add(new SimEvent(SimEventType.Restocked, d.Message("restocked", name, kits), ToyId: toyId));
            return;
        }
        if (State.CarriedItem != null) { _pending.Add(new SimEvent(SimEventType.Rejected, d.Message("hands_full"))); return; }
        if (State.KitsLeft(toyId) is <= 0) { _pending.Add(new SimEvent(SimEventType.Rejected, d.Message("bin_empty", name), ToyId: toyId)); return; }

        if (State.LimitedKits) State.KitStock[toyId]--;
        State.CarriedItem = new Item { ToyId = toyId, Revision = State.NextId() };
        _pending.Add(new SimEvent(SimEventType.Collected, ToyId: toyId));
    }

    /// <summary>
    /// The Christmas Spirit meter reacts to what happened this step. Returns true when it has just run out.
    /// </summary>
    private bool UpdateSpirit(int firstEvent)
    {
        var s = Tuning.Spirit;
        if (!s.Enabled) return false;
        double change = 0;
        for (int i = firstEvent; i < _pending.Count; i++)
        {
            var e = _pending[i];
            change += e.Type switch
            {
                SimEventType.Delivered => e.ToyId == Item.CoalId ? s.CoalDelivered : s.Delivered,
                SimEventType.OrderExpired => -s.Missed,
                SimEventType.AssemblyBotched => -s.Botched,
                _ => 0,
            };
        }
        if (change == 0) return false;
        State.Spirit = Math.Clamp(State.Spirit + change, 0, s.Max);
        return State.Spirit <= 0;
    }

    /// <summary>
    /// The elf clocks off at the punch clock: the shift ends now, scored exactly as if time had run out (orders still
    /// open count as unfinished, letters not yet written never arrive). Short of quota, that ends the run.
    /// </summary>
    private void PunchOut()
    {
        State.PunchedOut = true;
        State.TicksLeftAtPunchOut = RemainingShiftTicks;
        EndShift();
    }

    private void EndShift(bool spiritOut = false)
    {
        State.SpiritOut = spiritOut;
        CraftingSystem.CancelSilently(State, includeAssembly: true);
        State.RecyclePromptOpen = State.PunchPromptOpen = false;
        _orders.CloseUnfinished(State);
        State.Phase = RunPhase.Results;

        var cue = Content.Dialogue.Cue(ReviewCueId);
        _pending.Add(new SimEvent(SimEventType.ShiftEnded, cue?.Text, cue?.Santa));
    }

    /// <summary>Puts the elf at a point without walking there (tests and tutorial resets).</summary>
    public void PlacePlayer(Point2 p) => State.PlayerPosition = p;
}
