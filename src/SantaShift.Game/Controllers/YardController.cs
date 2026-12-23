using System.Numerics;
using Raylib_cs;
using SantaShift.Core.Content;
using SantaShift.Core.Models;
using SantaShift.Core.Rules;
using SantaShift.Game.App;
using SantaShift.Game.Services;
using SantaShift.Game.Views;
using SantaShift.Game.Views.UI;
using SantaShift.Game.Views.World;

namespace SantaShift.Game.Controllers;

/// <summary>
/// The winter break between rounds: out of the courtyard doors into the yard, the village and the tavern, with a sled run and
/// a snowball range. The bell beside the doors is in reach from the first moment, so one press starts the next shift. With no
/// run (from the title) it is free play: everything is open for as long as the player likes, and the bell goes back in.
/// </summary>
public sealed class YardController : IScreen
{
    private enum Place { Yard, Sled, SledDone, Range, RangeDone, Tavern }
    private enum Panel { None, Advent, Shop, Drinks, Paper, Pause }

    private const float Dt = 1f / 60;

    private readonly GameServices _s;
    private readonly RunProgress? _run;
    private readonly WinterContent _winter;
    private readonly DialogueBook _d;
    private readonly Feedback _feedback = new();
    private readonly PlayerController _legs;
    private readonly MenuMouse _mouse;
    private readonly SettingsMenu _settings;
    private readonly WorldView _workshop;
    private readonly YardView _yard;
    private readonly SledView _sledView;
    private readonly TavernView _tavern;
    private readonly BreakPanels _panels;
    private readonly PromptView _prompt = new();
    private readonly SantaPanelView _santa = new();
    private readonly TavernChat _chat;
    private readonly Random _random = new();

    private readonly CameraController _yardCamera, _tavernCamera;
    private readonly YardWalk _yardWalk, _tavernWalk;

    private Place _place = Place.Yard;
    private Panel _panel = Panel.None;
    private int _selected;
    private bool _closeHot;

    private (double X, double Z) _at, _last;
    private float _lastFacing;
    private double _time;
    private float _fade = 1; // 1 = black; every change of place goes through it
    private Action? _afterFade;

    public YardController(GameServices services, RunProgress? run)
    {
        (_s, _run, _winter, _d) = (services, run, services.Content.Winter, services.Content.Dialogue);
        _legs = new PlayerController(services.Input, services.Settings, services.Render.Movement);
        _mouse = new MenuMouse(services.Input);
        _settings = new SettingsMenu(services);
        _workshop = new WorldView(services.Content, services.Assets, services.World);
        _workshop.Outdoors.Has = services.Progress.Owns;
        _yard = new YardView(services.Content, services.Assets, services.World, _workshop);
        _sledView = new SledView(services.Assets, services.World, _yard);
        var crew = run?.Crew(services.Content) ?? new RunProgress(GameMode.Relaxed)
            { PermanentHelpers = services.Progress.PermanentHelpers(services.Content.Unlocks).ToList() }.Crew(services.Content, 2);
        _tavern = new TavernView(services.Content, services.Assets, services.World, _yard, crew);
        _panels = new BreakPanels(services.Content, services.Input);
        _chat = new TavernChat(_winter.Tavern, run?.LastShift ?? ShiftMemory.None, _random.Next());
        _yardWalk = new YardWalk(_winter.Yard.Bounds, _winter.Yard.Colliders, _winter.Yard.WalkSpeed);
        _tavernWalk = new YardWalk(_winter.Tavern.Bounds, _winter.Tavern.Colliders, _winter.Yard.WalkSpeed * 0.7);
        _yardCamera = Camera(_winter.Yard.Bounds, 6, 9f, _winter.Yard.Colliders);
        _tavernCamera = Camera(_winter.Tavern.Bounds, -0.1, 2.75f, []);
        Dress();
        _at = _last = (_winter.Yard.Start.X, _winter.Yard.Start.Z);
        _legs.FaceInstantly(90); // out of the doors, towards the village
        _yardCamera.LookAlong(90);
    }

    private CameraController Camera(MetreRect r, double room, float maxHeight, List<MetreBox> solid)
    {
        var t = _s.Content.Tuning;
        var a = t.MetresToPixels(r.MinX - room, r.MinZ - room);
        var b = t.MetresToPixels(r.MaxX + room, r.MaxZ + room);
        return new CameraController(_s.Render.ChaseCamera, _s.Render.ShoulderCamera, _s.World,
            new FloorBounds { Left = a.X, Top = a.Y, Right = b.X, Bottom = b.Y }, maxHeight)
        { Solid = solid.Where(c => c.W > 1.6 && c.D > 1.6).Select(c => (c, 4.4)).ToList() };
    }

    private void Dress()
    {
        _yard.Dress(_s.HatColour, _s.ScarfColour);
        _workshop.PlayerHat = _s.HatColour;
    }

    private PlayerProgress Progress => _s.Progress;
    private bool FreePlay => _run == null;

    // ================================================================ sound and light

    public string? Music => _place == Place.Tavern ? MusicIds.Tavern : MusicIds.Yard;

    /// <summary>
    /// What can be heard besides the music: wind outside, the workshop's own tune muffled through its doors when near them, the
    /// tavern's hubbub near its door and inside, and the runners hissing on the sled run.
    /// </summary>
    public Ambience Ambience
    {
        get
        {
            float Near(double x, double z, double reach) => (float)Math.Clamp(1 - Math.Sqrt((_at.X - x) * (_at.X - x) + (_at.Z - z) * (_at.Z - z)) / reach, 0, 1);
            if (_place == Place.Tavern) return new Ambience(Wind: 0.06f, Crowd: 0.8f, Fire: Math.Clamp(1.1f - (float)Math.Sqrt((_at.X + 3.4) * (_at.X + 3.4) + (_at.Z + 2.6) * (_at.Z + 2.6)) / 7, 0.2f, 1));
            if (_place is Place.Sled && _sled is { } run)
                return new Ambience(Wind: (float)Math.Clamp(run.Speed / 24, 0.2, 1), Slide: run.InAir ? 0 : (float)Math.Clamp(run.Speed / 20, 0.15, 1) * (run.Drifting ? 1 : 0.6f));
            float doors = Near(14, -1, 13);
            return new Ambience(Wind: 0.35f + 0.4f * WorldView.Weather.Storm, Crowd: 0.4f * Near(41.5, -8.3, 9), Fire: doors * 0.5f, Workshop: doors * doors, Muffled: 1);
        }
    }

    public void Enter()
    {
        WorldView.Weather.Night = 0.85f;
        _yardCamera.Update(Vector2.Zero, Pixels(_at), null, 10);
        _feedback.ShowSanta(null, FreePlay ? _d.Message("yard_intro_free") : _d.Message("yard_intro", _run!.Round), 420);
        _s.Audio.Play(SoundIds.DoorsOpen);
        if (_debugPlace != null) DebugStart();
    }

    public void Exit()
    {
        _s.Input.SetMouseCaptured(false);
        _s.World.UseMenuCamera();
        _s.SaveProgress();
    }

    // ================================================================ every step

    public void FixedUpdate()
    {
        _time += Dt;
        _last = _at;
        _lastFacing = _legs.FacingDegrees;
        _feedback.Tick();
        if (_afterFade != null)
        {
            _fade = Math.Min(1, _fade + Dt / 0.22f);
            if (_fade >= 1) { var next = _afterFade; _afterFade = null; next(); _last = _at; _s.Input.Clear(); }
            return;
        }
        _fade = Math.Max(0, _fade - Dt / 0.3f);
        UpdateEffect();
        if (_place == Place.Tavern) _chat.Update(Dt);

        if (_panel != Panel.None) { UpdatePanel(); return; }
        if (_s.PauseOnFocusLoss && !Raylib.IsWindowFocused()) { OpenPause(); return; }

        switch (_place)
        {
            case Place.Yard: UpdateWalking(_yardWalk, _yardCamera, _winter.Yard.Spots); break;
            case Place.Tavern: UpdateWalking(_tavernWalk, _tavernCamera, _winter.Tavern.Spots); break;
            case Place.Sled: UpdateSled(); break;
            case Place.Range: UpdateRange(); break;
            case Place.SledDone or Place.RangeDone: UpdateResult(); break;
        }
    }

    private void GoTo(Action change) => _afterFade ??= change;

    private Point2 Pixels((double X, double Z) p) => _s.Content.Tuning.MetresToPixels(p.X, p.Z);

    private bool PausePressed() => _s.Input.ConsumePressed(InputAction.Back) | _s.Input.ConsumePressed(InputAction.Pause);

    // ================================================================ walking about

    private YardSpot? _near;

    private void UpdateWalking(YardWalk walk, CameraController camera, List<YardSpot> spots)
    {
        if (PausePressed()) { OpenPause(); return; }
        var move = _s.Input.Move();
        if (_stunned > 0) { _stunned -= Dt; move = Vector2.Zero; }
        // A drink too many: the way ahead wanders.
        if (_effect == DrinkEffect.Wobble && move != Vector2.Zero)
        {
            float a = 0.75f * EffectStrength * MathF.Sin((float)_time * 2.1f) * MathF.Sin((float)_time * 0.8f + 1);
            move = new Vector2(move.X * MathF.Cos(a) - move.Y * MathF.Sin(a), move.X * MathF.Sin(a) + move.Y * MathF.Cos(a));
        }
        var (dx, dz) = _legs.ReadMove(camera.ToFloorDirection(move), working: false, dt: Dt);
        bool rolling = _place == Place.Yard && _snow.Rolling;
        double pace = rolling ? 0.62 : _effect == DrinkEffect.Sparkle ? 1.3 : 1;
        var before = _at;
        _at = walk.Move(_at, dx * pace, dz * pace, Dt);
        double stepped = Math.Sqrt(Math.Pow(_at.X - before.X, 2) + Math.Pow(_at.Z - before.Z, 2));
        Footsteps(stepped);
        if (rolling)
        {
            _snow.Roll(stepped);
            if (stepped > 0.01 && (int)(_snow.Rolled * 1.6) != (int)((_snow.Rolled - stepped) * 1.6)) _s.Audio.Play(SoundIds.SnowRoll, 0.9f + 0.2f * (float)_random.NextDouble());
        }

        _near = YardWalk.Nearest(spots, _at.X, _at.Z);
        if (!_s.Input.ConsumePressed(InputAction.Interact) || _stunned > 0) return;
        if (_near != null && !rolling) { Use(_near); return; }
        if (_place == Place.Yard) UseSnow();
    }

    private double _strideLeft = 0.4;
    private int _lastStep;

    private void Footsteps(double metres)
    {
        if (metres <= 0.0001) { _strideLeft = 0.25; return; }
        _strideLeft -= metres;
        if (_strideLeft > 0) return;
        _strideLeft = 1.5;
        var set = _place == Place.Tavern ? SoundIds.Footsteps : SoundIds.SnowSteps;
        _lastStep = (_lastStep + 1 + _random.Next(set.Length - 1)) % set.Length;
        // Left and right feet sound from slightly either side.
        _s.Audio.Play(set[_lastStep], 0.93f + 0.14f * (float)_random.NextDouble(), pan: _lastStep % 2 == 0 ? 0.42f : 0.58f);
    }

    private void Use(YardSpot spot)
    {
        var winter = _winter.Tavern;
        switch (spot.Id)
        {
            case "bell":
                _s.Audio.Play(SoundIds.YardBell);
                Tally("bell");
                PunchIn();
                break;
            case "advent": Open(Panel.Advent, Math.Max(0, _winter.Advent.ToList().FindIndex(Progress.AdventReady))); break;
            case "shop": Open(Panel.Shop); break;
            case "cocoa":
                _s.Audio.Play(SoundIds.Sip);
                Tally("cocoa");
                _cocoaLeft = 14;
                string text = FreePlay ? _d.Message("cocoa_free") : _run!.HasMittens ? _d.Message("cocoa_again") : _d.Message("cocoa_sip");
                if (_run is { HasMittens: false }) _run.BoostNextShift(m => m with { RibbonTimeMultiplier = m.RibbonTimeMultiplier * 0.9, ShovelTimeMultiplier = m.ShovelTimeMultiplier * 0.9 });
                _feedback.ShowToast(text, ToastKind.Success, 200);
                break;
            case "sled": GoTo(StartSled); break;
            case "range": StartRange(); break;
            case "tavern":
                _s.Audio.Play(SoundIds.DoorCreak);
                GoTo(() =>
                {
                    _place = Place.Tavern;
                    _at = (winter.Start.X, winter.Start.Z);
                    _legs.FaceInstantly(180);
                    _tavernCamera.LookAlong(180);
                    Tally("tavern");
                });
                break;
            case "post":
                Tally("letters_read");
                _s.Audio.Play(SoundIds.Paper);
                Read("FROM THE PILE", [winter.PostLetters[Deal(ref _letters, winter.PostLetters.Length)]]);
                break;
            case "deer":
                Tally("deer_fed");
                _s.Audio.Play(SoundIds.Deer);
                _feedback.ShowToast(_d.Message("deer_fed", winter.ReindeerLines[Deal(ref _deerLines, winter.ReindeerLines.Length)]), ToastKind.Success, 220);
                break;

            // Inside the tavern
            case "door":
                _s.Audio.Play(SoundIds.DoorCreak);
                GoTo(() =>
                {
                    _place = Place.Yard;
                    var outside = _winter.Yard.Spot("tavern")!;
                    _at = (outside.X, outside.Z + 0.6);
                    _legs.FaceInstantly(0);
                    _yardCamera.LookAlong(0);
                    if (_effect == DrinkEffect.Wobble) _faceplantIn = 2.2f; // the cold air hits
                });
                break;
            case "bar": Open(Panel.Drinks); break;
            case "counter_bell":
                _s.Audio.Play(SoundIds.TavernBell);
                Tally("tavern_bell");
                _chat.Ring();
                break;
            case "notices":
                _s.Audio.Play(SoundIds.Paper);
                Read("NOTICE BOARD", winter.Notices.Select(n => n.Replace("{0}", ShiftsSinceRibbonRule().ToString())).ToArray());
                break;
        }
    }

    /// <summary>The safety poster's count: 0 when the last shift changed the ribbon rule, which it usually did.</summary>
    private int ShiftsSinceRibbonRule() =>
        _run is { LastShift: { Round: > 0 } last } && !last.RuleShifts.Any(r => r is SantaEventType.RibbonWindow or SantaEventType.RibbonColour) ? 1 : 0;

    /// <summary>The next index from a shuffled pack, so nothing repeats until everything has come up.</summary>
    private int Deal(ref Queue<int>? pack, int count)
    {
        if (pack is not { Count: > 0 }) pack = new Queue<int>(Enumerable.Range(0, count).OrderBy(_ => _random.Next()));
        return pack.Dequeue();
    }

    private Queue<int>? _letters, _deerLines;

    private void PunchIn() => GoTo(() => _s.Scenes.Switch(_run != null ? new WorkshopController(_s, _run) : new TitleController(_s)));

    /// <summary>Counts something for the advent calendar, and says so when that makes a door ready.</summary>
    private void Tally(string name, int by = 1) => Watch(() => Progress.Tally(name, by));

    private void Watch(Action change)
    {
        int ready = _winter.Advent.Count(Progress.AdventReady);
        change();
        if (_winter.Advent.Count(Progress.AdventReady) > ready) _doorChime = 1.4f;
    }

    private float _doorChime = -1;

    // ================================================================ snowmen

    private readonly SnowmanBuilder _snow = new();
    private Vector3? _snowBase;

    private bool OnSnowPatch
    {
        get
        {
            var p = _winter.Yard.SnowPatch;
            return _at.X >= p.MinX && _at.X <= p.MaxX && _at.Z >= p.MinZ && _at.Z <= p.MaxZ;
        }
    }

    private Vector3 BallSpot
    {
        get
        {
            var (at, facing) = Drawn();
            float a = facing * MathF.PI / 180, reach = 0.34f + (float)_snow.Radius;
            return at + new Vector3(MathF.Sin(a) * reach, 0, MathF.Cos(a) * reach);
        }
    }

    private void UseSnow()
    {
        if (_snow.Rolling)
        {
            if (!_snow.BigEnough) return;
            var ball = BallSpot;
            if (_snowBase is { } b && Vector3.Distance(b, ball) > 2.6f) { _feedback.ShowToast("Roll it over to the others", ToastKind.Info, 90); return; }
            _snowBase ??= ball with { Y = 0 };
            var at = _snowBase.Value;
            _s.Audio.Play(SoundIds.SnowThud);
            _yard.Puff(at + new Vector3(0, 0.6f, 0), 16);
            if (!_snow.Stack()) return;
            var scarves = _winter.Shop.Where(i => i.Slot == ShopSlot.Scarf).Select(i => i.Color).ToArray();
            string[] names = ["Keith", "Flurry", "Sir Melts", "Brenda", "Puddle", "Nigel", "Chilly Jean", "Drift", "Old Slushy", "Snowbert", "Icy Mike", "Winterbottom"];
            var man = SnowmanBuilder.Add(Progress.Snowmen, _winter.Yard.SnowmanSpots.Count, _random.Next(), scarves, names);
            var spot = _winter.Yard.SnowmanSpots[Math.Min(man.Spot, _winter.Yard.SnowmanSpots.Count - 1)];
            _yard.Puff(new Vector3((float)spot.X, 0.8f, (float)spot.Z), 26, 1.4f);
            _snowBase = null;
            Tally("snowmen");
            Earn(2);
            _feedback.ShowToast(_d.Message("snow_done", man.Name), ToastKind.Success, 240);
            _s.SaveProgress();
            return;
        }
        if (!OnSnowPatch) return;
        _snow.StartBall();
        _s.Audio.Play(SoundIds.SnowRoll);
    }

    // ================================================================ tokens

    private void Earn(int tokens)
    {
        if (tokens <= 0) return;
        Progress.EarnTokens(tokens);
        _s.Audio.Play(SoundIds.Token);
        _tokenPop = 1.2f;
        _tokenPopAmount = tokens;
    }

    private float _tokenPop;
    private int _tokenPopAmount;

    // ================================================================ drinks

    private DrinkEffect? _effect;
    private double _effectLeft, _effectLength = 1;
    private float _cocoaLeft, _stunned, _faceplantIn = -1, _drinking;
    private string? _line;
    private double _lineStart, _lineEnd;

    private float EffectStrength => _effect == null ? 0 : (float)Math.Clamp(_effectLeft / 2.5, 0, 1);

    private void Say(string line, double seconds = 3.2) => (_line, _lineStart, _lineEnd) = (line, _time, _time + seconds);

    private void Order(Drink drink)
    {
        (_effect, _effectLeft, _effectLength) = (drink.Effect, drink.Seconds, drink.Seconds);
        _drinking = 1.4f;
        _s.Audio.Play(SoundIds.Sip);
        _pendingLine = (drink.Lines[_random.Next(drink.Lines.Length)], drink.Effect, _time + 1.5);
        Watch(() => { Progress.Tally("drinks"); Progress.TallyOnce("drink:" + drink.Id, "drinks_tried"); });
        ClosePanel();
    }

    private (string Line, DrinkEffect Effect, double At)? _pendingLine;

    private void UpdateEffect()
    {
        if (_doorChime > 0 && (_doorChime -= Dt) <= 0)
        {
            _s.Audio.Play(SoundIds.Unlock);
            _feedback.ShowToast("An advent calendar door is ready to open!", ToastKind.Success, 200);
        }
        _tokenPop = Math.Max(0, _tokenPop - Dt);
        _drinking = Math.Max(0, _drinking - Dt);
        _cocoaLeft = Math.Max(0, _cocoaLeft - Dt);
        if (_line != null && _time > _lineEnd) _line = null;
        if (_pendingLine is { } p && _time >= p.At)
        {
            _pendingLine = null;
            Say(p.Line);
            _s.Audio.Play(p.Effect switch { DrinkEffect.Foam => SoundIds.Burp, DrinkEffect.Wobble => SoundIds.Giggle, DrinkEffect.Sparkle => SoundIds.Sparkle, _ => SoundIds.Sip });
        }
        if (_faceplantIn > 0 && _place == Place.Yard && _panel == Panel.None && (_faceplantIn -= Dt) <= 0) Faceplant();
        if (_effect == null) return;
        _effectLeft -= Dt;
        // Eggnog keeps the giggles coming.
        if (_effect == DrinkEffect.Wobble && _line == null && _pendingLine == null && _effectLeft > 3 && _random.NextDouble() < Dt / 4)
        {
            Say(_winter.Tavern.Drinks.First(d => d.Effect == DrinkEffect.Wobble).Lines[_random.Next(4)], 2);
            _s.Audio.Play(SoundIds.Giggle, 0.9f + 0.3f * (float)_random.NextDouble());
        }
        if (_effectLeft <= 0) _effect = null;
    }

    /// <summary>Sober Up with Snow: the wobble ends in a drift.</summary>
    private void Faceplant()
    {
        _effect = null;
        _stunned = 1.3f;
        _s.Audio.Play(SoundIds.SnowThud);
        _yard.Puff(Drawn().At + new Vector3(0, 0.5f, 0), 40, 1.7f);
        Say("Pfffft!", 2);
        _feedback.ShowToast(_d.Message("drink_faceplant"), ToastKind.Info, 200);
    }

    // ================================================================ sledding

    private SledRun? _sled;
    private BreakPanels.GameResult? _result;
    private float _sledHint;

    private void StartSled()
    {
        _sled = new SledRun(_yard.Outdoors.Course, _effect == DrinkEffect.Wobble ? 1 : 0);
        _place = Place.Sled;
        _sledHint = 7;
        _sledView.AfterStep(_sled);
        _s.Audio.Play(SoundIds.SledBoost);
        if (_effect == DrinkEffect.Wobble) Say("Whoooaaa...", 2.5);
    }

    private void UpdateSled()
    {
        var run = _sled!;
        if (PausePressed()) { OpenPause(); return; }
        _sledHint = Math.Max(0, _sledHint - Dt);
        var move = _s.Input.Move();
        bool trick = _s.Input.ConsumePressed(InputAction.Interact);
        run.Update(new SledCommand(move.X, Math.Max(0, -move.Y), _s.Input.IsHeld(ControlBindings.Drift) || move.Y > 0.6f, trick));
        _sledView.AfterStep(run);
        foreach (var e in run.Drain())
            switch (e.Type)
            {
                case SledEventType.Launched: _s.Audio.Play(SoundIds.SledJump); break;
                case SledEventType.Landed: _s.Audio.Play(SoundIds.SnowThud, 1.1f); _yard.Puff(SledAt(run), 22, 1.2f); break;
                case SledEventType.Trick: _s.Audio.Play(SoundIds.Sparkle); break;
                case SledEventType.Token: _s.Audio.Play(SoundIds.Token, 1 + 0.02f * run.Tokens); break;
                case SledEventType.Ring: _s.Audio.Play(SoundIds.Token, 1.35f); break;
                case SledEventType.GatePassed: _s.Audio.Play(SoundIds.Gate, 1 + 0.06f * Math.Min(8, e.Value)); break;
                case SledEventType.Boost: _s.Audio.Play(SoundIds.SledBoost); break;
                case SledEventType.Bump: _s.Audio.Play(SoundIds.SnowThud, 0.85f); _yard.Puff(SledAt(run), 34, 1.6f); break;
                case SledEventType.Finished: GoTo(FinishSled); break;
            }
    }

    private Vector3 SledAt(SledRun run)
    {
        var p = run.Course.Place(run.S, run.X, run.Air + 0.3);
        return new Vector3((float)p.X, (float)p.Y, (float)p.Z);
    }

    private void FinishSled()
    {
        var run = _sled!;
        int time = (int)Math.Round(run.Seconds * 100), medalPay = 0;
        bool best = false;
        Watch(() =>
        {
            Progress.Tally("sled_runs");
            Progress.Tally("tricks", run.Tricks);
            Progress.Record("sled_tokens_best", run.Tokens);
            if (run.AllGates) Progress.Tally("sled_clean");
            medalPay = Progress.RecordSled(time, run.Medal, _winter.Sled.MedalTokens, out best);
        });
        int earned = run.Tokens + medalPay;
        Earn(earned);
        _s.SaveProgress();
        var gold = Palette.Hex("#E8BB57");
        _result = new BreakPanels.GameResult(_d.Message("sled_done_title"), $"{run.Seconds:0.00} s",
            run.Medal switch { SledMedal.Gold => "GOLD", SledMedal.Silver => "SILVER", SledMedal.Bronze => "BRONZE", _ => "" },
            run.Medal switch { SledMedal.Gold => gold, SledMedal.Silver => Palette.Hex("#C6CDD6"), _ => Palette.Hex("#C08552") },
            [("Gates", $"{run.GatesPassed} of {_winter.Sled.Gates.Count}"), ("Spins", run.Tricks.ToString()), ("Longest jump", $"{run.BestAirTenths / 10.0:0.0} s"),
             ("Best time", $"{Progress.BestSledTime / 100.0:0.00} s")],
            earned, medalPay > 0 ? $"{medalPay} of them for the medal!" : best ? "Your best time yet!" : "");
        _s.Audio.Play(run.Medal >= SledMedal.Silver ? SoundIds.RoundClear : SoundIds.PerkPick);
        _selected = 0;
        var sign = _winter.Yard.Spot("sled")!;
        _at = (sign.X - 0.4, sign.Z + 1.2);
        _legs.FaceInstantly(0);
        _yardCamera.LookAlong(0);
        _place = Place.SledDone;
    }

    // ================================================================ snowballs

    private SnowballRange? _range;
    private float _aimYaw, _aimPitch = 0.16f;
    private bool _aiming;
    private int _throws;

    private void StartRange()
    {
        _range = new SnowballRange(_winter.Range);
        _place = Place.Range;
        (_aimYaw, _aimPitch, _aiming) = (0, 0.16f, false);
        _at = (_winter.Range.X, _winter.Range.Z);
        _legs.FaceInstantly((float)_winter.Range.Yaw);
        _s.Audio.Play(SoundIds.PunchClock);
    }

    private void UpdateRange()
    {
        var range = _range!;
        if (PausePressed()) { LeaveRange(); return; }
        // Hold to aim, let go to throw: the same on the mouse, a key or a controller button.
        bool held = _s.Input.IsHeld(ControlBindings.Throw);
        if (_aiming && !held && range.Throw(_aimYaw, _aimPitch)) { _throws++; _s.Audio.Play(SoundIds.SnowThrow, 0.95f + 0.1f * (float)_random.NextDouble()); }
        _aiming = held;
        range.Update();
        foreach (var e in range.Drain())
            switch (e.Type)
            {
                case SnowballEventType.Hit:
                    _s.Audio.Play(SoundIds.SnowHit, 1 + 0.05f * Math.Min(8, range.Streak));
                    _yard.Puff(_yard.FromRange(e.X, e.Y, e.Z), 18);
                    _feedback.ShowToast(range.Streak > 1 ? $"+{e.Points}   x{range.Streak}" : $"+{e.Points}", ToastKind.Success, 40);
                    break;
                case SnowballEventType.Missed:
                    _s.Audio.Play(SoundIds.SnowThud, 1.4f);
                    _yard.Puff(_yard.FromRange(e.X, e.Y, e.Z), 8, 0.6f);
                    break;
                case SnowballEventType.TimeUp: FinishRange(); break;
            }
    }

    private void LeaveRange()
    {
        _place = Place.Yard;
        _range = null;
        _yardCamera.LookAlong((float)_winter.Range.Yaw);
    }

    private void FinishRange()
    {
        var range = _range!;
        bool best = false;
        Watch(() =>
        {
            Progress.Tally("snow_hits", range.Hits);
            best = Progress.Record("snowball_best", range.Score);
        });
        Earn(range.Tokens);
        _s.SaveProgress();
        _s.Audio.Play(SoundIds.ShiftEnd);
        _result = new BreakPanels.GameResult(_d.Message("range_done_title"), range.Score.ToString(), "", Palette.Gold,
            [("Hits", $"{range.Hits} of {range.Thrown}"), ("Best score", Progress.Count("snowball_best").ToString())], range.Tokens, best && range.Score > 0 ? "Your best score yet!" : "");
        _selected = 0;
        _place = Place.RangeDone;
    }

    private void UpdateResult()
    {
        _mouse.Update();
        int hit = _panels.Hits.At(_mouse.At);
        if (_mouse.Moved && hit is 0 or 1) _selected = hit;
        if (_s.Input.ConsumePressed(InputAction.MenuLeft) | _s.Input.ConsumePressed(InputAction.MenuRight)) { _selected ^= 1; _s.Audio.Play(SoundIds.UiMove); }
        bool back = _s.Input.ConsumePressed(InputAction.Back);
        bool go = _s.Input.ConsumePressed(InputAction.Confirm) || (_mouse.Clicked && hit is 0 or 1 && (_selected = hit) >= 0);
        if (!go && !back) return;
        _s.Input.Clear();
        bool again = go && !back && _selected == 0;
        bool sled = _place == Place.SledDone;
        _result = null;
        if (again && sled) GoTo(StartSled);
        else if (again) StartRange();
        else if (sled) _place = Place.Yard;
        else LeaveRange();
    }

    // ================================================================ panels

    private string _paperTitle = "";
    private string[] _pages = [];

    private void Open(Panel panel, int selected = 0)
    {
        (_panel, _selected, _closeHot) = (panel, selected, false);
        _panels.Hits.Clear();
        _s.Input.Clear();
        if (panel != Panel.Paper) _s.Audio.Play(SoundIds.UiConfirm);
    }

    private void Read(string title, string[] pages)
    {
        (_paperTitle, _pages) = (title, pages);
        Open(Panel.Paper);
    }

    private void ClosePanel()
    {
        _panel = Panel.None;
        _s.Input.Clear();
    }

    private void OpenPause() => Open(Panel.Pause);

    private string[] PauseItems => ["Carry on", FreePlay ? "Back to the title" : $"Punch in: round {_run!.Round}", "Settings", .. FreePlay ? Array.Empty<string>() : ["End run"]];

    private void UpdatePanel()
    {
        if (_settings.IsOpen) { _settings.Update(); if (!_settings.IsOpen) _s.Input.Clear(); return; }
        var input = _s.Input;
        _mouse.Update();
        int hit = _panels.Hits.At(_mouse.At);
        _closeHot = hit == BreakPanels.CloseHit;
        bool back = input.ConsumePressed(InputAction.Back) | input.ConsumePressed(InputAction.Pause);
        if (back || (_mouse.Clicked && _closeHot)) { _s.Audio.Play(SoundIds.UiMove); ClosePanel(); return; }

        int count = _panel switch
        {
            Panel.Advent => _winter.Advent.Count, Panel.Shop => _panels.Shelves.Count,
            Panel.Drinks => _winter.Tavern.Drinks.Count + (FreePlay ? 0 : 1), Panel.Paper => _pages.Length, _ => PauseItems.Length,
        };
        int columns = _panel switch { Panel.Advent => BreakPanels.AdventColumns, Panel.Shop => BreakPanels.ShopColumns, Panel.Pause => 1, _ => count };
        int step = 0;
        if (input.ConsumePressed(InputAction.MenuLeft)) step -= 1;
        if (input.ConsumePressed(InputAction.MenuRight)) step += 1;
        if (input.ConsumePressed(InputAction.MenuUp) && columns < count) step -= columns;
        if (input.ConsumePressed(InputAction.MenuDown) && columns < count) step += columns;
        if (_panel == Panel.Pause && columns == 1 && step is > 1 or < -1) step = Math.Sign(step);
        if (step != 0)
        {
            int next = _selected + step;
            _selected = Math.Abs(step) == 1 ? (next + count) % count : next < 0 || next >= count ? _selected : next;
            _s.Audio.Play(_panel == Panel.Paper ? SoundIds.Paper : SoundIds.UiMove);
        }
        bool onItem = hit >= 0 && hit < count;
        if (_mouse.Moved && onItem && hit != _selected) { _selected = hit; _s.Audio.Play(SoundIds.UiMove); }
        bool clicked = _mouse.Clicked && (onItem || hit == BreakPanels.ActionHit);
        if (clicked && onItem) _selected = hit;
        if (!clicked && !input.ConsumePressed(InputAction.Confirm)) return;

        switch (_panel)
        {
            case Panel.Paper:
                if (_pages.Length > 1 && _selected < _pages.Length - 1) { _selected++; _s.Audio.Play(SoundIds.Paper); }
                else ClosePanel();
                break;
            case Panel.Advent:
                var door = _winter.Advent[_selected];
                if (Progress.OpenAdvent(door))
                {
                    _s.Audio.Play(SoundIds.PerkPick);
                    (_tokenPop, _tokenPopAmount) = (1.4f, door.Tokens);
                    _s.SaveProgress();
                }
                else _s.Audio.Play(SoundIds.ActionRejected);
                break;
            case Panel.Shop: Shop(_panels.Shelves[_selected]); break;
            case Panel.Drinks:
                if (_selected < _winter.Tavern.Drinks.Count) Order(_winter.Tavern.Drinks[_selected]);
                else Dare();
                break;
            case Panel.Pause: PauseChoice(); break;
        }
    }

    private void Shop(ShopItem item)
    {
        if (Progress.Owns(item.Id))
        {
            if (item.Slot == ShopSlot.Village) return;
            Progress.Wear(item);
            _s.Audio.Play(SoundIds.UiConfirm);
        }
        else
        {
            bool bought = false;
            Watch(() => bought = Progress.Buy(item, _winter.Shop));
            _s.Audio.Play(bought ? SoundIds.Unlock : SoundIds.ActionRejected);
            if (!bought) return;
            bool all = item.Slot == ShopSlot.Village && _winter.Shop.Where(i => i.Slot == ShopSlot.Village).All(i => Progress.Owns(i.Id));
            _feedback.ShowToast(all ? _d.Message("village_full") : _d.Message("shop_bought", item.Name), ToastKind.Success, 240);
        }
        Dress();
        _s.SaveProgress();
    }

    /// <summary>The Tipsy Shift: opt in (or back out) before the bell rings.</summary>
    private void Dare()
    {
        if (_run == null) return;
        bool on = !_run.Tipsy;
        _run.BoostNextShift(m => m with { Wobble = on ? 1 : 0, ScoreMultiplier = m.ScoreMultiplier + (on ? 0.15 : -0.15) });
        _s.Audio.Play(on ? SoundIds.Giggle : SoundIds.UiConfirm);
        _feedback.ShowToast(_d.Message(on ? "drink_dare_on" : "drink_dare_off"), on ? ToastKind.Success : ToastKind.Info, 200);
    }

    private void PauseChoice()
    {
        switch (_selected)
        {
            case 0: ClosePanel(); break;
            case 1: ClosePanel(); PunchIn(); break;
            case 2: _settings.Open(canResetProgress: false); break;
            default:
                // Leaving a run on a break counts it, like leaving from the results screen.
                _s.Best.Submit(_run!.Mode, _run.TotalScore, _run.Round);
                _s.Save.SaveBest(_s.Best);
                Progress.RecordRunLeft(_s.Content.Unlocks);
                ClosePanel();
                GoTo(() => _s.Scenes.Switch(new TitleController(_s)));
                break;
        }
    }

    // ================================================================ every frame

    private (Vector3 At, float Facing) Drawn()
    {
        double t = FrameClock.StepFraction;
        float turn = PlayerController.AngleDiff(_legs.FacingDegrees * MathF.PI / 180, _lastFacing * MathF.PI / 180) * 180 / MathF.PI;
        return (new Vector3((float)(_last.X + (_at.X - _last.X) * t), 0, (float)(_last.Z + (_at.Z - _last.Z) * t)), _lastFacing + turn * (float)t);
    }

    private readonly BreakElf _elf = new();

    public void FrameUpdate()
    {
        float dt = Raylib.GetFrameTime();
        bool free = _panel == Panel.None && _afterFade == null && _place is Place.Yard or Place.Tavern or Place.Range && _panel == Panel.None;
        _s.Input.SetMouseCaptured(free && Raylib.IsWindowFocused());
        var look = free ? _s.Input.Look() : Vector2.Zero;
        var (at, facing) = Drawn();
        WorldView.Weather.Follow(0.85f, 0.10f, dt);

        _elf.At = at;
        _elf.Yaw = facing;
        bool walking = _legs.Walking && _panel == Panel.None && _place is Place.Yard or Place.Tavern;
        _elf.Pose = new ElfPose(walking, _place == Place.Range ? ElfActivity.Throwing : ElfActivity.None, _throws, Pushing: _snow.Rolling && _place == Place.Yard,
            Cheering: _stunned > 0, Drinking: _drinking > 0);
        _elf.Effect = _effect;
        _elf.EffectStrength = EffectStrength;
        _elf.Steam = _cocoaLeft > 0;
        _elf.Mug = _drinking > 0 || (_cocoaLeft > 11 && !_snow.Rolling && _place == Place.Yard);
        _elf.Line = _line;
        _elf.LineScale = _line == null ? 0 : (float)Math.Min(1, Math.Min((_time - _lineStart) * 6, (_lineEnd - _time) * 5));

        var pixels = _s.Content.Tuning.MetresToPixels(at.X, at.Z);
        switch (_place)
        {
            case Place.Sled: _sledView.UpdateCamera(_sled!, dt); break;
            case Place.Range:
                float s = _s.Render.ChaseCamera.MouseSensitivity * MathF.PI / 180 * (_aiming ? 0.6f : 1);
                _aimYaw = Math.Clamp(_aimYaw + look.X * s, -0.75f, 0.75f);
                _aimPitch = Math.Clamp(_aimPitch - look.Y * s, -0.12f, 0.75f);
                AimCamera();
                break;
            case Place.Tavern:
                _tavernCamera.Follow = _s.Settings.CameraFollow;
                _tavernCamera.Update(look, pixels, null, dt, facing);
                Sway();
                break;
            default:
                _yardCamera.Follow = _s.Settings.CameraFollow;
                _yardCamera.Update(look, pixels, null, dt, facing);
                Sway();
                break;
        }
    }

    /// <summary>After an eggnog the picture leans gently from side to side (never under Reduced Motion).</summary>
    private void Sway()
    {
        if (_effect != DrinkEffect.Wobble || _s.Settings.ReducedMotion) return;
        var c = _s.World.Camera;
        float roll = 0.07f * EffectStrength * MathF.Sin((float)_time * 1.5f);
        var forward = Vector3.Normalize(c.Target - c.Position);
        c.Up = Vector3.Transform(Vector3.UnitY, Quaternion.CreateFromAxisAngle(forward, roll));
        _s.World.Camera = c;
    }

    private void AimCamera()
    {
        var eyeAt = _yard.FromRange(0.62, 1.62, -1.75);
        var target = _yard.FromRange(0.62 + Math.Sin(_aimYaw) * 8, 1.62 + Math.Tan(_aimPitch - 0.1) * 8, Math.Cos(_aimYaw) * 8);
        _s.World.Camera = new Camera3D { Position = eyeAt, Target = target, Up = Vector3.UnitY, FovY = _aiming ? 48 : 55, Projection = CameraProjection.Perspective };
        _elf.Yaw = (float)_winter.Range.Yaw - _aimYaw * 180 / MathF.PI;
    }

    public void DrawWorld()
    {
        double time = Raylib.GetTime();
        switch (_place)
        {
            case Place.Tavern: _tavern.Draw(_elf, _chat, time); break;
            case Place.Sled: _sledView.Draw(_sled!, _elf, _s.SledColour, time); break;
            default:
                _yard.Draw(_elf, Progress, new YardView.SnowWork(_snow, _snowBase, BallSpot), _place == Place.Range ? _range : null, _aimYaw, _aimPitch, _aiming, time);
                break;
        }
    }

    public void DrawUi(UiCanvas ui)
    {
        double time = Raylib.GetTime();
        var elf = _elf.At;
        switch (_place)
        {
            case Place.Sled: DrawSledUi(ui); break;
            case Place.Range: DrawRangeUi(ui); break;
            case Place.SledDone or Place.RangeDone:
                if (_result != null) _panels.DrawResult(ui, _result, _selected, _d.Message("sled_again"), _d.Message("sled_back"));
                break;
            case Place.Yard:
                _yard.DrawAdventNumbers(ui, Progress, elf);
                _yard.DrawLabels(ui, _winter.Yard.Spots, _near, elf);
                DrawVillageTalk(ui, time);
                DrawWalkUi(ui);
                break;
            case Place.Tavern:
                _yard.DrawLabels(ui, _winter.Tavern.Spots, _near, elf);
                _tavern.DrawTalk(ui, _chat, elf);
                DrawWalkUi(ui);
                break;
        }

        switch (_panel)
        {
            case Panel.Advent: _panels.DrawAdvent(ui, Progress, _selected, _closeHot, time); break;
            case Panel.Shop: _panels.DrawShop(ui, Progress, _selected, _closeHot); break;
            case Panel.Drinks: _panels.DrawDrinks(ui, _selected, !FreePlay, _run?.Tipsy ?? false, _closeHot); break;
            case Panel.Paper: _panels.DrawPaper(ui, _paperTitle, _pages[Math.Clamp(_selected, 0, _pages.Length - 1)], _selected, _pages.Length, _closeHot); break;
            case Panel.Pause: _panels.DrawPause(ui, PauseItems, _selected); break;
        }
        if (_tokenPop > 0)
        {
            string text = _tokenPopAmount == 1 ? _d.Message("yard_earned_one") : _d.Message("yard_earned", _tokenPopAmount);
            float up = (1.2f - Math.Min(1.2f, _tokenPop)) * 30;
            ui.Text(text, 481, 131 - up, 24, Palette.Ink, Align.Center);
            ui.Text(text, 480, 130 - up, 24, Palette.Gold, Align.Center);
        }
        if (_settings.IsOpen) _settings.Draw(ui);
        if (_fade > 0) ui.Fill(-200, -200, UiCanvas.Width + 400, UiCanvas.Height + 400, Palette.WithAlpha(Color.Black, (byte)(255 * _fade)));
    }

    private void DrawWalkUi(UiCanvas ui)
    {
        // The elf's own words
        if (_elf.Line is { } line)
        {
            var head = _elf.At + new Vector3(0, 1.45f, 0);
            if (_s.World.InFront(head)) { var p = _s.World.ToUi(head); SpeechBubble.Draw(ui, line, p.X, p.Y, _elf.LineScale, 15); }
        }
        ui.FillRounded(10, 10, FreePlay ? 150 : 214, 34, Palette.WithAlpha(Palette.Ink, 205), 0.4f);
        ui.Text(FreePlay ? "FREE PLAY" : $"BREAK  -  next: round {_run!.Round}", 24, 18, 16, Palette.Ice);
        ui.FillRounded(860, 10, 90, 34, Palette.WithAlpha(Palette.Ink, 205), 0.4f);
        BreakPanels.Tokens(ui, 938, 27, Progress.Tokens);
        int ready = _winter.Advent.Count(Progress.AdventReady);
        if (ready > 0)
        {
            string text = $"{ready} advent door{(ready == 1 ? "" : "s")} ready";
            float w = ui.MeasureText(text, 14) + 20;
            ui.FillRounded(950 - w, 50, w, 24, Palette.Gold, 0.5f);
            ui.Text(text, 940, 54, 14, Palette.Ink, Align.Right);
        }
        if (_run is { Tipsy: true } or { HasMittens: true })
            ui.Text((_run!.HasMittens ? "Warm Mittens   " : "") + (_run.Tipsy ? "Tipsy Shift +15%" : ""), 24, 50, 14, Palette.Gold);

        if (_feedback.SantaText is { } intro && _panel == Panel.None)
        {
            float w = ui.MeasureText(intro, 18) + 36;
            ui.FillRounded(480 - w / 2, 84, w, 32, Palette.WithAlpha(Palette.Ink, 215), 0.5f);
            ui.Text(intro, 480, 91, 18, Palette.Gold, Align.Center);
        }
        string? prompt = _panel == Panel.None && _afterFade == null ? Prompt() : null;
        ui.Fill(0, 486, UiCanvas.Width, 54, Palette.WithAlpha(Palette.Ink, prompt != null || _feedback.Toast != null ? (byte)170 : (byte)0));
        _prompt.Draw(ui, prompt?.Replace("[use]", _s.Input.Label(InputAction.Interact)), _feedback, UiCanvas.Width / 2, 497);
        if (_snow.Rolling && _place == Place.Yard)
        {
            ui.FillRounded(400, 466, 160, 10, Palette.WithAlpha(Palette.Ink, 205), 0.6f);
            ui.FillRounded(401, 467, 158 * (float)_snow.Progress, 8, _snow.BigEnough ? Palette.Gold : Palette.Snow, 0.6f);
        }
    }

    private string? Prompt()
    {
        if (_place == Place.Yard && _snow.Rolling) return _d.Message(_snow.BigEnough ? "snow_stack" : "snow_roll");
        if (_near is { Id: "bell" }) return FreePlay ? _d.Message("yard_ring_free") : _d.Message("yard_ring", _run!.Round);
        if (_near != null) return _near.Prompt;
        return _place == Place.Yard && OnSnowPatch ? _d.Message("snow_start") : null;
    }

    // Villagers mutter as the player passes: one bubble at a time, a while apart.
    private (int Who, string Text, double Start)? _mutter;
    private double _nextMutter = 3;

    private void DrawVillageTalk(UiCanvas ui, double time)
    {
        var talkers = _yard.Talkers(time).ToList();
        if (_mutter == null && _time > _nextMutter)
        {
            int who = -1;
            float nearest = 9;
            for (int i = 0; i < talkers.Count; i++)
                if (Vector3.Distance(talkers[i].Head, _elf.At) is var d && d < nearest) (who, nearest) = (i, d);
            _nextMutter = _time + (who < 0 ? 1 : 6 + _random.NextDouble() * 6);
            if (who >= 0 && _winter.Tavern.Chat.GetValueOrDefault(talkers[who].Topic) is { Length: > 0 } lines) _mutter = (who, lines[_random.Next(lines.Length)], _time);
        }
        if (_mutter is not { } m) return;
        double age = _time - m.Start;
        if (age > 4.6 || m.Who >= talkers.Count) { _mutter = null; return; }
        var head = talkers[m.Who].Head;
        if (!_s.World.InFront(head)) return;
        var p = _s.World.ToUi(head);
        SpeechBubble.Draw(ui, m.Text, p.X, p.Y, (float)TavernChat.Scale(new TavernChat.Bubble(0, "", 0, 4.6), age), 13);
    }

    private void DrawSledUi(UiCanvas ui)
    {
        var i = _s.Input;
        string left = i.UsingGamepad ? "Stick" : i.LabelFor(ControlBindings.MoveLeft), right = i.UsingGamepad ? "stick" : i.LabelFor(ControlBindings.MoveRight);
        string hint = _d.Message("sled_hint", left, right, i.UsingGamepad ? "up" : i.LabelFor(ControlBindings.MoveUp), i.LabelFor(ControlBindings.Drift), i.LabelFor(ControlBindings.Interact));
        _sledView.DrawHud(ui, _sled!, hint, Progress.BestSledTime, Math.Clamp(_sledHint, 0, 1));
        if (_line != null) SpeechBubble.Draw(ui, _line, 480, 270, _elf.LineScale, 16);
    }

    private void DrawRangeUi(UiCanvas ui)
    {
        var range = _range!;
        ui.FillRounded(10, 10, 130, 58, Palette.WithAlpha(Palette.Ink, 205), 0.25f);
        ui.Text("TIME", 22, 16, 13, Palette.Ice);
        ui.Text($"{Math.Ceiling(range.SecondsLeft):0}", 22, 30, 32, range.SecondsLeft < 10 ? Palette.Berry : Palette.Snow);
        ui.FillRounded(800, 10, 150, 58, Palette.WithAlpha(Palette.Ink, 205), 0.25f);
        ui.Text("SCORE", 938, 16, 13, Palette.Ice, Align.Right);
        ui.Text(range.Score.ToString(), 938, 30, 32, Palette.Gold, Align.Right);
        ui.Circle(480, 270, 3.2f, Palette.WithAlpha(Palette.Ink, 180));
        ui.Circle(480, 270, 2, range.Reload > 0 ? Palette.Shade(Palette.Snow, 0.6f) : Palette.Snow);
        string hint = _d.Message("range_hint", _s.Input.LabelFor(ControlBindings.Throw), _s.Input.Label(InputAction.Back));
        ui.Fill(0, 500, UiCanvas.Width, 40, Palette.WithAlpha(Palette.Ink, 150));
        ui.Text(hint, 480, 511, 15, Palette.Snow, Align.Center);
        if (_feedback.Toast is { } toast) ui.Text(toast, 480, 210, 28, Palette.Gold, Align.Center);
    }

    // ================================================================ debug

    private static string? _debugPlace;

    /// <summary>Debug builds only (--outside place): a break after round 3, somewhere in particular.</summary>
    public static YardController Debug(GameServices s, string place)
    {
        _debugPlace = place;
        var run = WorkshopController.NewRunProgress(s, GameMode.Relaxed);
        if (run.Round == 1)
        {
            run.CompleteRound(new RunState { Delivered = 12, Round = 1, Botched = 1 }, 9);
            run.StartNextRound();
        }
        return new YardController(s, run);
    }

    private void DebugStart()
    {
        string[] parts = _debugPlace!.Split(':');
        _debugPlace = null;
        _fade = 0;
        if (parts.Length > 1 && parts[1].Split(',') is [var x, var z, .. var rest])
        {
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            _at = _last = (double.Parse(x, inv), double.Parse(z, inv));
            if (rest.Length > 0) { float yaw = float.Parse(rest[0], inv); _legs.FaceInstantly(yaw); _lastFacing = yaw; _yardCamera.LookAlong(yaw); _tavernCamera.LookAlong(yaw); }
        }
        switch (parts[0])
        {
            case "tavern": _place = Place.Tavern; if (parts.Length == 1) { _at = _last = (0, 1.6); _legs.FaceInstantly(180); _lastFacing = 180; _tavernCamera.LookAlong(180); } _chat.Ring(); break;
            case "drinks": _place = Place.Tavern; _at = _last = (1.2, -1.2); _legs.FaceInstantly(180); _lastFacing = 180; _tavernCamera.LookAlong(180); Open(Panel.Drinks); break;
            case "sled":
                StartSled();
                double s = parts.Length > 2 ? double.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture) : 0;
                for (int i = 0; i < 60 * 60 && _sled!.S < s; i++) { _sled.Update(new SledCommand(Math.Clamp(-_sled.X * 0.8 - _sled.SideSpeed * 0.3, -1, 1), 1)); _sledView.AfterStep(_sled); }
                _sled!.Drain();
                break;
            case "range": StartRange(); _aimPitch = 0.12f; break;
            case "advent": Open(Panel.Advent); break;
            case "shop": Open(Panel.Shop); break;
            case "foam": _effect = DrinkEffect.Foam; _effectLeft = 99; Say("Ho-Ho-Whoa!", 60); break;
            case "warm": _effect = DrinkEffect.Warm; _effectLeft = 99; break;
            case "sparkle": _effect = DrinkEffect.Sparkle; _effectLeft = 99; break;
            case "letter": Use(_winter.Yard.Spot("post")!); break;
            case "result": _sled = new SledRun(_yard.Outdoors.Course); FinishSled(); break;
        }
    }

}
