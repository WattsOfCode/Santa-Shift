using Raylib_cs;
using SantaShift.Core.Models;
using SantaShift.Game.App;
using SantaShift.Game.Services;
using SantaShift.Game.Views.UI;
using SantaShift.Game.Views.World;

namespace SantaShift.Game.Controllers;

/// <summary>
/// Between rounds: Santa offers a few perk cards and the player keeps one for the rest of the run, then the next round
/// starts. Left / right (or the mouse) to choose, confirm (or a click) to take it.
/// </summary>
public sealed class PerkPickController : IScreen
{
    private readonly GameServices _s;
    private readonly RunProgress _run;
    private readonly WorldView _world;
    private readonly PerkPickView _view;
    private int _selected;
    private System.Numerics.Vector2 _lastPointer;

    public IReadOnlyList<Perk> Offers { get; }

    /// <summary>True for the head start: the pick comes before round 1, so no round is cleared yet.</summary>
    public bool BeforeFirstRound { get; }

    public PerkPickController(GameServices services, RunProgress run, bool beforeFirstRound = false)
    {
        _s = services;
        _run = run;
        BeforeFirstRound = beforeFirstRound;
        _world = new WorldView(services.Content, services.Assets, services.World);
        _view = new PerkPickView();
        var t = services.Content.Tuning;
        var pool = services.Progress.AvailablePerks(services.Content.Perks, services.Content.Unlocks);
        int crew = run.Crew(services.Content, beforeFirstRound ? 1 : run.Round + 1).Count;
        Offers = run.OfferPerks(pool, t.PerkOffers, t.BonusPerkMargin, Random.Shared.Next(), crew, services.Content.HasTray ? t.Helpers.MaxCrew : 0);
    }

    /// <summary>The screen after a passed round: the perk pick if there is anything to offer, otherwise the next round.</summary>
    public static IScreen After(GameServices services, RunProgress run)
    {
        var pick = new PerkPickController(services, run);
        if (pick.Offers.Count > 0) return pick;
        run.StartNextRound();
        return NextShift(services, run);
    }

    /// <summary>What comes before the next shift: a break outside, or straight to work with Settings > Game > Winter breaks off.</summary>
    private static IScreen NextShift(GameServices services, RunProgress run) =>
        services.Content.Winter.HasYard && services.Settings.WinterBreaks ? new YardController(services, run) : new WorkshopController(services, run);

    public void FixedUpdate()
    {
        var input = _s.Input;
        if (input.ConsumePressed(InputAction.MenuLeft)) Move(-1);
        if (input.ConsumePressed(InputAction.MenuRight)) Move(+1);

        // The mouse picks a card only when it moves, so it never fights the arrow keys.
        var pointer = PointerUi();
        int hovered = _view.CardAt(pointer, Offers.Count);
        if (hovered >= 0 && System.Numerics.Vector2.Distance(pointer, _lastPointer) > 1) _selected = hovered;
        _lastPointer = pointer;

        bool click = input.ConsumePressed(InputAction.Click) && hovered >= 0;
        if (click) Take(Offers[hovered]);
        else if (input.ConsumePressed(InputAction.Confirm)) Take(Offers[_selected]);
    }

    private void Move(int step)
    {
        _selected = (_selected + step + Offers.Count) % Offers.Count;
        _s.Audio.Play(SoundIds.UiMove);
    }

    private void Take(Perk perk)
    {
        _s.Audio.Play(SoundIds.PerkPick);
        _run.AddPerk(perk);
        if (!BeforeFirstRound) _run.StartNextRound();
        _s.Scenes.Switch(BeforeFirstRound ? new WorkshopController(_s, _run) : NextShift(_s, _run));
    }

    private System.Numerics.Vector2 PointerUi() =>
        UiCanvas.FromScreen(_s.Input.Pointer(), Raylib.GetScreenWidth(), Raylib.GetScreenHeight());

    public void DrawWorld() => _world.DrawRoom();

    public void DrawUi(UiCanvas ui)
    {
        var t = _s.Content.Tuning;
        _view.Draw(ui, _s.Content.Dialogue, _run, Offers, _selected, Offers.Count > t.PerkOffers && !BeforeFirstRound,
            BeforeFirstRound, t.QuotaFor(_run.Mode, BeforeFirstRound ? 1 : _run.Round + 1), _s.Input, Raylib.GetTime(), _s.Settings.ReducedMotion,
            AssemblyWarning(t), HelperText);
    }

    /// <summary>For a card that hires: who it is and what they do ("Tinsel, ribbon elf. Ties ribbons...").</summary>
    private string? HelperText(Perk perk)
    {
        if (_run.WouldHire(perk, _s.Content) is not { } who) return null;
        var d = _s.Content.Dialogue;
        string role = who.Role.ToString().ToLowerInvariant();
        return $"{who.Name}, {d.Message("role_" + role)}. {d.Message($"helper_{role}_does")}";
    }

    /// <summary>The warning for next round's bench change, if the bench changes.</summary>
    private string? AssemblyWarning(Core.Content.Tuning t) =>
        BeforeFirstRound ? null : t.Assembly.PolicyChange(_run.Mode, _run.Round + 1) switch
        {
            "assembly_variants" => _s.Content.Dialogue.Message("assembly_warn_variants", _run.Round + 1),
            "assembly_memory" => _s.Content.Dialogue.Message("assembly_warn_memory", _run.Round + 1),
            _ => null,
        };
}
