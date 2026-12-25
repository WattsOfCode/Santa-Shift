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
    private enum Place { Yard, Sled, SledDone, Range, RangeDone, Tavern, Santa, Quarters, Flight, FlightDone, Baking, BakingDone }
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
    private readonly RoomView _rooms;
    private readonly FlightView _flightView;
    private readonly BreakPanels _panels;
    private readonly PromptView _prompt = new();
    private readonly SantaPanelView _santa = new();
    private readonly TavernChat _chat;
    private readonly Random _random = new();

    private readonly CameraController _yardCamera, _tavernCamera, _hallCamera, _barnCamera;
    private YardWalk _yardWalk;
    private readonly YardWalk _tavernWalk, _hallWalk, _barnWalk;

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
        _workshop.Outdoors.Has = id => id == "met:yeti" ? MetYeti : services.Progress.Owns(id);
        _yard = new YardView(services.Content, services.Assets, services.World, _workshop);
        _sledView = new SledView(services.Assets, services.World, _yard);
        var crew = run?.Crew(services.Content) ?? new RunProgress(GameMode.Relaxed)
            { PermanentHelpers = services.Progress.PermanentHelpers(services.Content.Unlocks).ToList() }.Crew(services.Content, 2);
        _tavern = new TavernView(services.Content, services.Assets, services.World, _yard, crew);
        _rooms = new RoomView(services.Content, services.Assets, services.World, _yard);
        _flightView = new FlightView(services.Content, services.Assets, services.World, _yard);
        _panels = new BreakPanels(services.Content, services.Input);
        _chat = new TavernChat(_winter.Tavern, run?.LastShift ?? ShiftMemory.None, _random.Next());
        _yardWalk = WalkTheYard();
        _tavernWalk = new YardWalk(_winter.Tavern.Bounds, _winter.Tavern.Colliders, _winter.Yard.WalkSpeed * 0.7);
        var (hall, barn) = (_winter.North.Santa, _winter.North.Quarters);
        _hallWalk = new YardWalk(hall.Bounds, hall.Colliders, _winter.Yard.WalkSpeed * 0.8);
        _barnWalk = new YardWalk(barn.Bounds, barn.Colliders, _winter.Yard.WalkSpeed * 0.8);
        var all = _winter.Yard.Nooks.Append(_winter.Yard.Bounds).ToList(); // the camera follows into the hollow too
        _yardCamera = Camera(new MetreRect { MinX = all.Min(r => r.MinX), MinZ = all.Min(r => r.MinZ), MaxX = all.Max(r => r.MaxX), MaxZ = all.Max(r => r.MaxZ) }, 6, 9f,
            _winter.Yard.Colliders, ground: (x, z) => (float)_yard.Outdoors.Ground.Height(x, z));
        _tavernCamera = Camera(_winter.Tavern.Bounds, -0.1, 2.75f, []);
        _hallCamera = Camera(hall.Bounds, -0.1, (float)hall.Ceiling, hall.Colliders.Where(c => c.Name is "tree" or "hearth"));
        _barnCamera = Camera(barn.Bounds, -0.1, (float)barn.Ceiling, barn.Colliders); // never in among the reindeer
        _presentWaiting = run is { LastShift.Round: > 0 };
        Dress();
        _at = _last = (_winter.Yard.Start.X, _winter.Yard.Start.Z);
        _legs.FaceInstantly(90); // out of the doors, towards the village
        _yardCamera.LookAlong(90);
    }

    private CameraController Camera(MetreRect r, double room, float maxHeight, IEnumerable<MetreBox> solid, Func<float, float, float>? ground = null)
    {
        var t = _s.Content.Tuning;
        var a = t.MetresToPixels(r.MinX - room, r.MinZ - room);
        var b = t.MetresToPixels(r.MaxX + room, r.MaxZ + room);
        return new CameraController(_s.Render.ChaseCamera, _s.Render.ShoulderCamera, _s.World,
            new FloorBounds { Left = a.X, Top = a.Y, Right = b.X, Bottom = b.Y }, maxHeight)
        { Solid = solid.Where(c => c.W > 1.6 && c.D > 1.6).Select(c => (c, 4.4)).ToList(), Ground = ground };
    }

    /// <summary>What the elf wears, and (in the shop) what it is trying on.</summary>
    private void Dress(ShopItem? trying = null)
    {
        Wardrobe.Dress(_yard.PlayerFigure, _s.Content, Progress, trying);
        if (trying == null) Wardrobe.Dress(_workshop.PlayerFigure, _s.Content, Progress);
    }

    /// <summary>The yard with everything solid in it: posts of village lights only once they are up.</summary>
    private YardWalk WalkTheYard() => new(_winter.Yard.Bounds, _winter.Yard.Colliders.Where(c => c.Needs == null || Progress.Owns(c.Needs)).ToList(), _winter.Yard.WalkSpeed, _winter.Yard.Nooks);

    private PlayerProgress Progress => _s.Progress;
    private bool FreePlay => _run == null;

    /// <summary>What a thumb can do now, for a phone's screen.</summary>
    public TouchPlan Touch => _panel != Panel.None ? new(TouchScene.Tap) : _place switch
    {
        Place.Yard or Place.Tavern or Place.Santa or Place.Quarters => new(TouchScene.Walk, Lit: Prompt()?.Contains("[use]") == true, Runs: true),
        Place.Sled => new(TouchScene.Sled, Lit: _sled is { InAir: true }, Word: "SPIN"),
        Place.Range => new(TouchScene.Range, Lit: _range is { Reload: <= 0 }, Word: "THROW"),
        Place.Flight => new(TouchScene.Fly),
        Place.Baking when _baking is { Phase: CookiePhase.Ice } => new(TouchScene.Ice, Parts: IcingNames),
        Place.Baking => new(TouchScene.Bake, Lit: true, Word: _baking is { Phase: CookiePhase.Bake } ? "TAKE OUT" : "CUT"),
        _ => new(TouchScene.Tap),
    };

    private static readonly string[] IcingNames = CookieView.Icing.Select(i => i.Name).ToArray();

    // ================================================================ sound and light

    public string? Music => _place switch
    {
        Place.Tavern => MusicIds.Tavern,
        Place.Santa or Place.Baking or Place.BakingDone => MusicIds.Menu,
        _ => MusicIds.Yard,
    };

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
            if (_place is Place.Santa or Place.Baking or Place.BakingDone) return new Ambience(Wind: 0.05f, Fire: Math.Max(0.3f, Near(0, -4.6, 9)));
            if (_place is Place.Quarters or Place.FlightDone) return new Ambience(Wind: 0.14f);
            if (_place == Place.Flight) return new Ambience(Wind: 0.65f);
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
        UpdateCrew();

        if (_panel != Panel.None) { UpdatePanel(); return; }
        if (_s.LostFocus) { OpenPause(); return; }

        switch (_place)
        {
            case Place.Yard: UpdateWalking(_yardWalk, _yardCamera, _winter.Yard.Spots); break;
            case Place.Tavern: UpdateWalking(_tavernWalk, _tavernCamera, _winter.Tavern.Spots); break;
            case Place.Santa: UpdateWalking(_hallWalk, _hallCamera, _hallSpots); break;
            case Place.Quarters: UpdateWalking(_barnWalk, _barnCamera, _winter.North.Quarters.Spots); break;
            case Place.Sled: UpdateSled(); break;
            case Place.Range: UpdateRange(); break;
            case Place.Flight: UpdateFlight(); break;
            case Place.Baking: UpdateBaking(); break;
            default: UpdateResult(); break;
        }
    }

    /// <summary>Debug builds (--busy tock:play,mrs:stir): puts people at a stop to look at.</summary>
    public static string[] DebugBusy = [];

    /// <summary>Everybody else about the place gets on with their rounds, whatever panel is open.</summary>
    private void UpdateCrew()
    {
        var crew = _place switch
        {
            Place.Yard or Place.Range or Place.RangeDone => _yard.Crew,
            Place.Tavern => _tavern.Crew,
            Place.Santa => _rooms.HallCrew,
            Place.Quarters => _rooms.BarnCrew,
            _ => null,
        };
        crew?.Rounds.Update(Dt, Afoot ? _at : null, _place == Place.Santa && _voice is { Who: "mrs" } ? _rooms.Mrs : null);
        if (crew != null && DebugBusy.Length > 0)
        {
            foreach (var order in DebugBusy)
                if (order.Split(':') is [var who, var what] && crew.Rounds.All.FirstOrDefault(n => n.Spec.Id == who) is { } n) crew.Rounds.Send(n, what);
            DebugBusy = [];
        }
        if (_place != Place.Santa) return;
        // Her plate goes where she goes; and nobody walks through Mrs Claus.
        var mrs = _rooms.Mrs;
        if (_hallSpots.Count == 0) _hallSpots.AddRange(_winter.North.Santa.Spots);
        int i = _hallSpots.FindIndex(s => s.Id == "cookies");
        if (Math.Abs(_hallSpots[i].X - mrs.X) + Math.Abs(_hallSpots[i].Z - mrs.Z) > 0.02) _hallSpots[i] = _hallSpots[i].MovedTo(mrs.X, mrs.Z);
        double dx = _at.X - mrs.X, dz = _at.Z - mrs.Z, d = Math.Sqrt(dx * dx + dz * dz);
        if (d is >= 0.72 or < 0.001) return;
        var aside = (mrs.X + dx / d * 0.72, mrs.Z + dz / d * 0.72);
        if (!_hallWalk.Blocked(aside.Item1, aside.Item2)) _at = aside;
    }

    /// <summary>The spots in Santa's house, with Mrs Claus's wherever she is.</summary>
    private readonly List<YardSpot> _hallSpots = [];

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
        Run(move != Vector2.Zero && !rolling);
        double pace = (rolling ? 0.62 : _effect == DrinkEffect.Sparkle ? 1.3 : 1) * (1 + (_place == Place.Yard ? OutdoorRun : IndoorRun) * _running);
        var before = _at;
        _at = walk.Move(_at, dx, dz, Dt * pace); // by the time, not the direction: that is held to a walk's length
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

    /// <summary>How much faster than a walk: flat out over the snow, more of a trot among the furniture.</summary>
    private const float OutdoorRun = 0.65f, IndoorRun = 0.35f;

    /// <summary>0 = walking, 1 = running; it eases between them.</summary>
    private float _running;
    private bool _runPressed, _padRuns;
    private double _hasRun;

    /// <summary>Running is for as long as the key is held; on a controller, where holding a stick in is awkward, from a press until the elf stops.</summary>
    private void Run(bool moving)
    {
        bool held = _s.Input.IsHeld(ControlBindings.Run);
        if (_s.Input.UsingGamepad && held && !_runPressed) _padRuns = !_padRuns;
        if (!moving || !_s.Input.UsingGamepad) _padRuns = false;
        _runPressed = held;
        bool run = moving && (_s.Input.UsingGamepad ? _padRuns : held);
        _running = Math.Clamp(_running + (run ? Dt : -Dt) / 0.18f, 0, 1);
        if (run) _hasRun += Dt;
    }

    private double _strideLeft = 0.4;
    private int _lastStep;

    private void Footsteps(double metres)
    {
        if (metres <= 0.0001) { _strideLeft = 0.25; return; }
        _strideLeft -= metres;
        if (_strideLeft > 0) return;
        _strideLeft = 1.5;
        var set = _place == Place.Yard ? SoundIds.SnowSteps : SoundIds.Footsteps;
        if (_running > 0.6f && _place == Place.Yard) _yard.Puff(Drawn().At + new Vector3(0, (float)_yard.Outdoors.Paths.Height(_at.X, _at.Z) + 0.05f, 0), 4, 0.4f); // kicking up the snow
        _lastStep = (_lastStep + 1 + _random.Next(set.Length - 1)) % set.Length;
        // Left and right feet sound from slightly either side.
        _s.Audio.Play(set[_lastStep], 0.93f + 0.14f * (float)_random.NextDouble(), pan: _lastStep % 2 == 0 ? 0.42f : 0.58f);
    }

    private void Use(YardSpot spot)
    {
        var winter = _winter.Tavern;
        if (UseNorth(spot)) return;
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
                _cocoaLeft = CocoaSeconds;
                _sip = _random.Next(3) switch { 0 => ElfGesture.Gulp, 1 => ElfGesture.Toast, _ => ElfGesture.Drink };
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

    private Queue<int>? _letters, _santaLines, _cookieLines, _globeLines, _yetiLines;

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
    private const float CocoaSeconds = 14;
    private float _knocking, _cocoaLeft, _stunned, _faceplantIn = -1, _drinking;
    private string? _line;
    private double _lineStart, _lineEnd;

    private float EffectStrength => _effect == null ? 0 : (float)Math.Clamp(_effectLeft / 2.5, 0, 1);

    private void Say(string line, double seconds = 3.2) => (_line, _lineStart, _lineEnd) = (line, _time, _time + seconds);

    private void Order(Drink drink)
    {
        (_effect, _effectLeft, _effectLength) = (drink.Effect, drink.Seconds, drink.Seconds);
        (_sip, _drinking) = _random.Next(5) switch { 0 => (ElfGesture.Gulp, 2.6f), 1 => (ElfGesture.Toast, 2.4f), 2 => (ElfGesture.Blow, 3.1f), 3 => (ElfGesture.Slurp, 2.7f), _ => (ElfGesture.Drink, 1.4f) };
        _s.Audio.Play(SoundIds.Sip);
        _pendingLine = (drink.Lines[_random.Next(drink.Lines.Length)], drink.Effect, _time + 1.5);
        Watch(() => { Progress.Tally("drinks"); Progress.TallyOnce("drink:" + drink.Id, "drinks_tried"); });
        ClosePanel();
    }

    private (string Line, DrinkEffect Effect, double At)? _pendingLine;

    /// <summary>How this drink goes down.</summary>
    private ElfGesture _sip = ElfGesture.Drink;

    private void UpdateEffect()
    {
        if (_doorChime > 0 && (_doorChime -= Dt) <= 0)
        {
            _s.Audio.Play(SoundIds.Unlock);
            _feedback.ShowToast("An advent calendar door is ready to open!", ToastKind.Success, 200);
        }
        _tokenPop = Math.Max(0, _tokenPop - Dt);
        _drinking = Math.Max(0, _drinking - Dt);
        _knocking = _legs.Walking ? 0 : Math.Max(0, _knocking - Dt);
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
        if (_place == Place.FlightDone) { if (again) GoTo(StartFlight); else _place = Place.Quarters; return; }
        if (_place == Place.BakingDone) { if (again) StartBaking(); else { _baking = null; _place = Place.Santa; } return; }
        if (again && sled) GoTo(StartSled);
        else if (again) StartRange();
        else if (sled) _place = Place.Yard;
        else LeaveRange();
    }

    // ================================================================ Santa's house, the Reindeer Quarters, Elf Row

    private bool Afoot => _place is Place.Yard or Place.Tavern or Place.Santa or Place.Quarters;
    private bool MetYeti => Progress.Count("yeti") > 0;
    private int TeamSize => _winter.North.Quarters.Team.Count;
    private int TeamMet => Progress.Count("team_met");

    /// <summary>A present waits under the tree after each shift.</summary>
    private bool _presentWaiting;

    /// <summary>Who has been visited on this break: a heart each, once.</summary>
    private readonly HashSet<string> _visited = [];
    private readonly Dictionary<string, int> _knocks = new();
    private int _yetiFirst;
    private bool _askedAboutShift;

    /// <summary>Somebody else's words: who, where their head is, and when.</summary>
    private (string Who, string Text, Vector3 Head, double Start, double Seconds)? _voice;

    private string? Speaking => _voice is { } v && _time >= v.Start && _time < v.Start + Math.Min(v.Seconds, 1 + v.Text.Length * 0.045) ? v.Who : null;

    private void Speak(string who, string text, Vector3 head, double delay = 0) => _voice = (who, text, head, _time + delay, 2.6 + text.Length * 0.05);

    private void DrawVoice(UiCanvas ui)
    {
        if (_voice is not { } v || _time < v.Start) return;
        double age = _time - v.Start;
        if (age > v.Seconds) { _voice = null; return; }
        var p = _s.World.InFront(v.Head) ? _s.World.ToUi(v.Head) : new Vector2(480, 200); // looking the other way: still heard
        // Kept on the screen and clear of the prompt, however near the speaker stands.
        SpeechBubble.Draw(ui, v.Text, Math.Clamp(p.X, 150, 810), Math.Clamp(p.Y, 150, 440), (float)TavernChat.Scale(new TavernChat.Bubble(0, "", 0, v.Seconds), age), 16);
    }

    private void EnterRoom(Place place, InteriorLayout room)
    {
        _place = place;
        _voice = null;
        _at = (room.Start.X, room.Start.Z);
        _legs.FaceInstantly(180);
        (place == Place.Santa ? _hallCamera : _barnCamera).LookAlong(180);
    }

    /// <summary>Back out of a door in the yard, facing away from it.</summary>
    private void StepOut(string spot, float yaw)
    {
        _place = Place.Yard;
        _voice = null;
        var at = _winter.Yard.Spot(spot)!;
        _at = (at.X, at.Z);
        _legs.FaceInstantly(yaw);
        _yardCamera.LookAlong(yaw);
        if (_effect == DrinkEffect.Wobble) _faceplantIn = 2.2f;
    }

    /// <summary>Uses a spot in the northern half of the village or in its two rooms. False if it is somewhere else's.</summary>
    private bool UseNorth(YardSpot spot)
    {
        var (home, barn) = (_winter.North.Santa, _winter.North.Quarters);
        Vector3 Over(MetrePoint p, float height) => new((float)p.X, height, (float)p.Z);
        if (spot.Id.StartsWith("knock_")) { Knock(spot); return true; }
        if (spot.Id.StartsWith("deer:")) { Visit(barn.Team.Find(d => d.Name == spot.Id[5..])!); return true; }
        switch (spot.Id)
        {
            case "santa":
                _s.Audio.Play(SoundIds.DoorCreak);
                GoTo(() => { EnterRoom(Place.Santa, home); Tally("santa_visits"); });
                return true;
            case "quarters":
                _s.Audio.Play(SoundIds.DoorCreak);
                GoTo(() => EnterRoom(Place.Quarters, barn));
                return true;
            case "out":
                _s.Audio.Play(SoundIds.DoorCreak);
                bool hall = _place == Place.Santa;
                GoTo(() => StepOut(hall ? "santa" : "quarters", hall ? -90 : 180));
                return true;
            case "yeti": MeetYeti(); return true;

            case "santa_talk":
                // First what he made of the last shift, then whatever is on his mind.
                var about = _askedAboutShift || _run == null ? [] : home.About.Where(l => _run.LastShift.Matches(l.Needs)).ToList();
                _askedAboutShift = true;
                Speak("santa", about.Count > 0 ? about[_random.Next(about.Count)].Line : home.Lines[Deal(ref _santaLines, home.Lines.Length)], Over(home.SantaAt, 2.0f) + new Vector3(1.75f, 0, 0));
                _s.Audio.Play(SoundIds.HoHo, 0.96f + 0.08f * (float)_random.NextDouble());
                return true;
            case "cookies":
                Speak("mrs", home.CookieLines[Deal(ref _cookieLines, home.CookieLines.Length)], new Vector3((float)_rooms.Mrs.X, 1.95f, (float)_rooms.Mrs.Z));
                Tally("cookies_eaten");
                _s.Audio.Play(SoundIds.Sip, 1.2f);
                _drinking = 0;
                return true;
            case "bake": StartBaking(); return true;
            case "list":
                Tally("list_read");
                string naughty = _run is { List.NaughtyChildren.Count: > 0 } ? string.Join(", ", _run.List.NaughtyChildren.Order()) : "nobody at all, so far";
                _s.Audio.Play(SoundIds.Paper);
                Read("THE LIST", home.ListNotes.Select(n => n.Replace("{0}", naughty)).ToArray());
                return true;
            case "globe":
                _s.Audio.Play(SoundIds.SnowRoll, 1.5f);
                _feedback.ShowToast(home.GlobeLines[Deal(ref _globeLines, home.GlobeLines.Length)], ToastKind.Info, 230);
                return true;
            case "present":
                if (!_presentWaiting) { _s.Audio.Play(SoundIds.ActionRejected); return true; }
                _presentWaiting = false;
                _s.Audio.Play(SoundIds.PerkPick);
                Tally("presents");
                Earn(home.PresentTokens);
                _feedback.ShowToast(_d.Message("present_opened"), ToastKind.Success, 260);
                _s.SaveProgress();
                return true;

            case "map":
                _s.Audio.Play(SoundIds.Paper);
                Read("THE ROUTE", barn.MapNotes);
                return true;
            case "ride":
                if (TeamMet < TeamSize) _s.Audio.Play(SoundIds.ActionRejected);
                else { _s.Audio.Play(SoundIds.SleighBells); GoTo(StartFlight); }
                return true;
        }
        return false;
    }

    /// <summary>A knock, a moment's shuffling, and an answer through the door.</summary>
    private void Knock(YardSpot spot)
    {
        var door = _winter.North.Homes.Find(h => h.Spot == spot.Id);
        if (door is not { Lines.Length: > 0 }) return;
        int n = _knocks.GetValueOrDefault(spot.Id, _random.Next(door.Lines.Length));
        _knocks[spot.Id] = n + 1;
        _s.Audio.Play(SoundIds.Knock);
        _knocking = 1.6f;
        _legs.FaceInstantly(spot.Z > 0 ? 0 : 180);
        Watch(() => Progress.TallyOnce("knock:" + spot.Id, "knocks_different"));
        Speak(spot.Id, door.Lines[n % door.Lines.Length], new Vector3((float)spot.X, 2.0f, (float)spot.Z + (spot.Z > 0 ? 1 : -1)), 0.75);
    }

    private void Visit(TeamDeer deer)
    {
        Tally("deer_fed");
        _s.Audio.Play(SoundIds.Deer, (float)(1.15 - (deer.Size - 0.9) * 0.9));
        _rooms.Hop(deer.Name);
        Speak(deer.Name, deer.Lines[_random.Next(deer.Lines.Length)], new Vector3((float)deer.X, 1.95f, (float)deer.Z * 0.75f));
        if (!_visited.Add(deer.Name)) return;
        int before = Progress.Hearts(deer.Name), hearts = before;
        Watch(() => hearts = Progress.Befriend(deer.Name));
        if (hearts == before) return;
        _s.Audio.Play(SoundIds.Sparkle);
        bool best = hearts == DeerQuarters.MaxHearts;
        _feedback.ShowToast(hearts == 1 ? $"{deer.Name}. {deer.About}" : best ? _d.Message("deer_best", deer.Name) : _d.Message("deer_heart", deer.Name, hearts, DeerQuarters.MaxHearts), ToastKind.Success, 240);
        Earn(best ? 5 : hearts == 3 ? 2 : 0);
        _s.SaveProgress();
    }

    /// <summary>He is shy the first time and takes a while to get to the point; after that he has plenty to say.</summary>
    private void MeetYeti()
    {
        var den = _winter.North.Yeti;
        var head = new Vector3((float)den.At.X + 1.75f, 2.0f, (float)den.At.Z); // beside his face, not over it
        _s.Audio.Play(SoundIds.Yeti, 0.94f + 0.12f * (float)_random.NextDouble());
        if (MetYeti)
        {
            Speak("yeti", den.Lines[Deal(ref _yetiLines, den.Lines.Length)].Replace("{0}", (den.ToysAtFirst + Progress.Count("botched")).ToString()), head);
            return;
        }
        Speak("yeti", den.First[Math.Min(_yetiFirst, den.First.Length - 1)], head);
        if (++_yetiFirst < den.First.Length) return;
        Tally("yeti");
        Earn(den.FirstTokens);
        _feedback.ShowToast(_d.Message("yeti_found"), ToastKind.Success, 300);
        _s.SaveProgress();
    }

    // ================================================================ flying with the team

    private SleighFlight? _flight;
    private float _flightHint;
    private double _bellsIn;

    private void StartFlight()
    {
        _flight = new SleighFlight(_winter.North.Flight);
        _place = Place.Flight;
        _voice = null;
        _flightHint = 8;
        _bellsIn = 0;
        _flightView.AfterStep(_flight);
        _flightView.Cheer(3);
        _s.Audio.Play(SoundIds.HoHo);
    }

    private void UpdateFlight()
    {
        var flight = _flight!;
        if (PausePressed()) { OpenPause(); return; }
        _flightHint = Math.Max(0, _flightHint - Dt);
        if ((_bellsIn -= Dt) <= 0) { _bellsIn = 1.9; _s.Audio.Play(SoundIds.SleighBells, 0.97f + 0.06f * (float)_random.NextDouble()); }
        var move = _s.Input.Move();
        if (flight.Update(move.X, -move.Y))
        {
            _s.Audio.Play(SoundIds.Token, 1 + 0.02f * flight.Taken.Count);
            _flightView.Cheer(0.7);
        }
        _flightView.AfterStep(flight);
        if (flight.Finished) GoTo(FinishFlight);
    }

    private static void SteerToStar(SleighFlight f)
    {
        var next = f.Stars.FirstOrDefault(s => s.S > f.S, f.Stars[^1]);
        f.Update(Math.Clamp(next.X - f.X, -1, 1), Math.Clamp(next.H - f.H, -1, 1));
    }

    private void FinishFlight()
    {
        var flight = _flight!;
        bool best = false;
        Watch(() =>
        {
            Progress.Tally("flights");
            best = Progress.Record("flight_stars", flight.Taken.Count);
        });
        Earn(flight.Tokens);
        _s.SaveProgress();
        _s.Audio.Play(SoundIds.RoundClear);
        _result = new BreakPanels.GameResult(_d.Message("ride_done_title"), $"{flight.Taken.Count} / {flight.Stars.Count}", "", Palette.Gold,
            [("Stars caught", flight.Taken.Count.ToString()), ("Most stars", Progress.Count("flight_stars").ToString())], flight.Tokens,
            flight.Taken.Count == flight.Stars.Count ? "Every star in the sky!" : best ? "Your best flight yet!" : "");
        _selected = 0;
        _at = _last = (6.4, 0);
        _legs.FaceInstantly(-90);
        _barnCamera.LookAlong(-90);
        _place = Place.FlightDone;
    }

    // ================================================================ baking

    private CookieGame? _baking;
    private double _bakingSince, _praiseUntil;
    private string? _praise;

    private void StartBaking()
    {
        _baking = new CookieGame(_random.Next(), Math.Min(5, Progress.Count("cookies_perfect")));
        _bakingSince = _time;
        _praise = null;
        _voice = null;
        _place = Place.Baking;
        _rooms.HallCrew.Rounds.Send(_rooms.Mrs, "table"); // she comes over to watch
        _s.Input.Clear();
        _s.Audio.Play(SoundIds.UiConfirm);
    }

    private void Praise(string text) => (_praise, _praiseUntil) = (text, _time + 0.9);

    private void UpdateBaking()
    {
        var game = _baking!;
        if (PausePressed()) { _baking = null; _place = Place.Santa; return; }
        if (_praise != null && _time > _praiseUntil) _praise = null;
        int colour = _s.Input.ConsumePartKey();
        switch (game.Update(_s.Input.ConsumePressed(InputAction.Interact), colour))
        {
            case CookieEvent.Cut: _s.Audio.Play(SoundIds.SnowThud, 1.5f); break;
            case CookieEvent.CleanCut: _s.Audio.Play(SoundIds.SnowHit, 1.3f); Praise("Clean cut!"); break;
            case CookieEvent.IntoOven: _s.Audio.Play(SoundIds.SnowThud, 1.2f); Praise("Into the oven!"); break;
            case CookieEvent.Baked: _s.Audio.Play(SoundIds.OvenBell); Praise(game.BakeScore >= 1 ? "Perfectly golden!" : game.Heat < CookieGame.GoldenFrom ? "A little pale" : "Nicely... toasted"); break;
            case CookieEvent.Burnt: _s.Audio.Play(SoundIds.OvenBell, 0.7f); Praise("Oh, crumbs!"); break;
            case CookieEvent.Iced: _s.Audio.Play(SoundIds.Pipe, 1 + 0.08f * game.Piped); break;
            case CookieEvent.WrongColour: _s.Audio.Play(SoundIds.Pipe, 0.65f); break;
            case CookieEvent.CookieDone: _s.Audio.Play(SoundIds.Sparkle); break;
            case CookieEvent.Finished: FinishBaking(); break;
        }
    }

    private void FinishBaking()
    {
        var game = _baking!;
        bool best = false;
        Watch(() =>
        {
            Progress.Tally("cookies_baked");
            if (game.Stars == 3) Progress.Tally("cookies_perfect");
            best = Progress.Record("cookies_best", game.Score);
        });
        Earn(game.Tokens);
        _s.SaveProgress();
        _s.Audio.Play(game.Stars == 3 ? SoundIds.RoundClear : SoundIds.PerkPick);
        static string Mark(double score) => $"{score * 100:0}%";
        _result = new BreakPanels.GameResult(_d.Message("cookie_done_title"), game.Stars == 1 ? "1 star" : $"{game.Stars} stars", "", Palette.Gold,
            [("Cutting", Mark(game.CutScore.Average())), ("Baking", Mark(game.BakeScore)), ("Icing", Mark(game.IceScore.Average())), ("Best batch", $"{Progress.Count("cookies_best")}%")],
            game.Tokens, _winter.North.Santa.BakingLines.ElementAtOrDefault(game.Stars - 1) ?? (best ? "Your best batch yet!" : ""));
        _selected = 0;
        _place = Place.BakingDone;
    }

    private void BakingCamera()
    {
        var (eye, look) = CookieView.CameraSpot;
        _s.World.Camera = new Camera3D { Position = eye, Target = look, Up = Vector3.UnitY, FovY = 58, Projection = CameraProjection.Perspective };
    }

    private void DrawBakingUi(UiCanvas ui)
    {
        var game = _baking!;
        string use = _s.Input.Label(InputAction.Interact);
        string Key(int i) => _s.Input.Label(InputAction.Part1 + i);
        var (title, hint) = game.Phase switch
        {
            CookiePhase.Cut => ("cookie_cut", _d.Message("cookie_cut_hint", use)),
            CookiePhase.Bake => ("cookie_bake", _d.Message("cookie_bake_hint", use)),
            _ => ("cookie_ice", _d.Message("cookie_ice_hint", Key(0), Key(1), Key(2), Key(3))),
        };
        _panels.DrawBaking(ui, game, _d.Message(title), hint, _praise, Key);
        if (_s.Input.UsingTouch) TouchView.Corner(ui, leaves: true);
    }

    // ================================================================ panels

    private string _paperTitle = "";
    private string[] _pages = [];

    private void Open(Panel panel, int selected = 0)
    {
        (_panel, _selected, _closeHot) = (panel, selected, false);
        _panels.Hits.Clear();
        if (panel == Panel.Shop) _mirrorYaw = -14;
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
        if (_panel == Panel.Shop) Dress(); // hangs back what was only tried on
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

        if (_panel == Panel.Shop)
        {
            int turn = (input.ConsumePressed(InputAction.TabNext) ? 1 : 0) - (input.ConsumePressed(InputAction.TabPrev) ? 1 : 0), tabs = BreakPanels.ShopTabs.Length;
            int to = _mouse.Clicked && hit >= BreakPanels.TabHit && hit < BreakPanels.TabHit + tabs ? hit - BreakPanels.TabHit : (_panels.ShopTab + turn + tabs) % tabs;
            if (to != _panels.ShopTab) { (_panels.ShopTab, _selected) = (to, 0); _s.Audio.Play(SoundIds.Paper); return; }
        }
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
        bool firstTap = input.UsingTouch && onItem && hit != _selected; // a finger can't hover, so its first tap only shows a thing
        if (_mouse.Moved && onItem && hit != _selected) { _selected = hit; _s.Audio.Play(SoundIds.UiMove); }
        bool clicked = _mouse.Clicked && (onItem || hit == BreakPanels.ActionHit);
        if (clicked && onItem) _selected = hit;
        if (!clicked && !input.ConsumePressed(InputAction.Confirm)) return;
        if (firstTap && _panel is Panel.Shop or Panel.Drinks or Panel.Advent) return; // the button, or a second tap, takes it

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
        if (item.Slot == ShopSlot.Village) _yardWalk = WalkTheYard();
        if (Progress.Wearing(item) && Progress.Outfit.GetValueOrDefault("Coat") == "coat_santa" && Progress.Outfit.GetValueOrDefault("Face") == "beard_santa")
            _feedback.ShowToast(_d.Message("shop_santa"), ToastKind.Success, 300);
        Dress();
        _s.SaveProgress();
    }

    /// <summary>
    /// Browsing the shop: the elf turns to the camera beside the panel, as in a mirror, wearing whatever is picked out. Its back turns for
    /// things worn there.
    /// </summary>
    private void Mirror(float dt)
    {
        var pick = _panels.Shelves[Math.Clamp(_selected, 0, _panels.Shelves.Count - 1)];
        Dress(pick.Slot is ShopSlot.Village or ShopSlot.Sled || (Progress.Owns(pick.Id) && !Progress.Wearing(pick)) ? null : pick);
        float goal = pick.Slot == ShopSlot.Back ? 148 : -14;
        _mirrorYaw = _s.Settings.ReducedMotion ? goal : _mirrorYaw + (goal - _mirrorYaw) * Math.Min(1, dt * 7);
        _elf.Yaw = _mirrorYaw;
        var eye = _elf.At + new Vector3(-0.92f, 0.86f, 2.75f);
        _s.World.Camera = new Camera3D { Position = eye, Target = eye + new Vector3(0, -0.09f, -2.75f), Up = Vector3.UnitY, FovY = 34, Projection = CameraProjection.Perspective };
    }

    private float _mirrorYaw;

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
        bool free = _panel == Panel.None && _afterFade == null && (Afoot || _place == Place.Range);
        _s.Input.SetMouseCaptured(free && Raylib.IsWindowFocused());
        var look = free ? _s.Input.Look() : Vector2.Zero;
        var (at, facing) = Drawn();
        WorldView.Weather.Follow(0.85f, 0.10f, dt);

        if (_place == Place.Yard) at.Y = (float)_yard.Outdoors.Paths.Height(at.X, at.Z); // over the mounds, not through them
        _elf.At = at;
        _elf.Yaw = facing;
        bool walking = _legs.Walking && _panel == Panel.None && Afoot;
        // A hot cocoa: blow on it, a long slurp with both hands, then the rest in whatever way today's elf fancies.
        bool cocoa = _cocoaLeft > CocoaSeconds - 11.2f && !_snow.Rolling && Afoot && _stunned <= 0;
        var sip = _knocking > 0 ? ElfGesture.Knock : _drinking > 0 ? _sip : !cocoa ? ElfGesture.None : (CocoaSeconds - _cocoaLeft) switch
        {
            < 3.2f => ElfGesture.Blow,
            > 4.2f and < 7.0f => ElfGesture.Slurp,
            > 8.0f and < 10.7f => _sip is ElfGesture.Blow or ElfGesture.Slurp ? ElfGesture.Gulp : _sip,
            _ => ElfGesture.None,
        };
        _elf.Pose = new ElfPose(walking, _place == Place.Range ? ElfActivity.Throwing : ElfActivity.None, _throws, Pushing: _snow.Rolling && _place == Place.Yard,
            Cheering: _stunned > 0, Gesture: sip, Pace: 1 + 0.45f * _running);
        _elf.Effect = _effect;
        _elf.EffectStrength = EffectStrength;
        _elf.Steam = _cocoaLeft > 0;
        _elf.Mug = _knocking <= 0 && (_drinking > 0 || cocoa);
        _elf.Line = _line;
        _elf.LineScale = _line == null ? 0 : (float)Math.Min(1, Math.Min((_time - _lineStart) * 6, (_lineEnd - _time) * 5));

        float widen = _s.Settings.ReducedMotion || !walking ? 0 : 7 * _running;
        foreach (var c in new[] { _yardCamera, _hallCamera, _barnCamera, _tavernCamera }) c.Widen += (widen - c.Widen) * Math.Min(1, dt * 6);
        var pixels = _s.Content.Tuning.MetresToPixels(at.X, at.Z);
        switch (_place)
        {
            case Place.Sled: _sledView.UpdateCamera(_sled!, dt); break;
            case Place.Flight: _flightView.UpdateCamera(_flight!, dt); break;
            case Place.Baking or Place.BakingDone: BakingCamera(); break;
            case Place.Range:
                float s = _s.Render.ChaseCamera.MouseSensitivity * MathF.PI / 180 * (_aiming ? 0.6f : 1);
                if (_s.Input.UsingTouch) s *= 0.55f; // a drag on glass is coarser than a mouse
                _aimYaw = Math.Clamp(_aimYaw + look.X * s, -0.75f, 0.75f);
                _aimPitch = Math.Clamp(_aimPitch - look.Y * s, -0.12f, 0.75f);
                AimCamera();
                break;
            default:
                var camera = _place switch { Place.Tavern => _tavernCamera, Place.Santa => _hallCamera, Place.Quarters or Place.FlightDone => _barnCamera, _ => _yardCamera };
                camera.Follow = _s.Settings.CameraFollow;
                camera.Update(look, pixels, null, dt, _s.Input.UsingTouch ? null : facing);
                if (_panel == Panel.Shop) Mirror(dt);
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
            case Place.Santa or Place.Baking or Place.BakingDone:
                _rooms.DrawHall(_elf, time, Speaking, _presentWaiting, _baking, (float)(_time - _bakingSince));
                break;
            case Place.Quarters or Place.FlightDone: _rooms.DrawQuarters(_elf, time); break;
            case Place.Flight: _flightView.Draw(_flight!, _elf, time); break;
            default:
                _yard.YetiTalking = Speaking == "yeti";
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
            case Place.SledDone or Place.RangeDone or Place.FlightDone or Place.BakingDone:
                var (again, back) = _place switch { Place.FlightDone => ("ride_again", "cookie_back"), Place.BakingDone => ("cookie_again", "cookie_back"), _ => ("sled_again", "sled_back") };
                if (_result != null) _panels.DrawResult(ui, _result, _selected, _d.Message(again), _d.Message(back));
                break;
            case Place.Flight:
                var i = _s.Input;
                string lean = i.UsingGamepad ? "Stick:" : string.Join(" ", new[] { ControlBindings.MoveUp, ControlBindings.MoveLeft, ControlBindings.MoveDown, ControlBindings.MoveRight }.Select(i.LabelFor));
                FlightView.DrawHud(ui, _flight!, _d.Message("ride_hint", lean), Math.Clamp(_flightHint, 0, 1));
                if (i.UsingTouch) TouchView.Corner(ui, leaves: false);
                break;
            case Place.Baking: DrawBakingUi(ui); break;
            case Place.Santa:
                _yard.DrawLabels(ui, _hallSpots, _near, elf);
                DrawVoice(ui);
                DrawWalkUi(ui);
                break;
            case Place.Quarters:
                _yard.DrawLabels(ui, _winter.North.Quarters.Spots.Where(s => s == _near || Math.Abs(s.X - elf.X) < 5), _near, elf);
                _rooms.DrawHearts(ui, Progress, elf);
                DrawVoice(ui);
                DrawWalkUi(ui);
                break;
            case Place.Yard when _panel == Panel.Shop: break; // only the elf and the shelves
            case Place.Yard:
                _yard.DrawAdventNumbers(ui, Progress, elf);
                _yard.DrawLabels(ui, MetYeti ? _winter.Yard.Spots : _winter.Yard.Spots.Where(s => s.Id != "yeti"), _near, elf); // no sign gives him away
                DrawVillageTalk(ui, time);
                DrawVoice(ui);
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
        if (_tokenPop > 0 && _result == null) // the result card has its own count
        {
            string text = _tokenPopAmount == 1 ? _d.Message("yard_earned_one") : _d.Message("yard_earned", _tokenPopAmount);
            float up = (1.2f - Math.Min(1.2f, _tokenPop)) * 30;
            ui.Text(text, 481, 131 - up, 24, Palette.Ink, Align.Center);
            ui.Text(text, 480, 130 - up, 24, Palette.Gold, Align.Center);
        }
        if (_settings.IsOpen) _settings.Draw(ui);
        if (_fade > 0) ui.Fill(ui.Left - 200, -200, ui.Right - ui.Left + 400, UiCanvas.Height + 400, Palette.WithAlpha(Color.Black, (byte)(255 * _fade)));
    }

    private void DrawWalkUi(UiCanvas ui)
    {
        // The elf's own words
        if (_elf.Line is { } line)
        {
            var head = _elf.At + new Vector3(0, 1.45f, 0);
            if (_s.World.InFront(head)) { var p = _s.World.ToUi(head); SpeechBubble.Draw(ui, line, p.X, p.Y, _elf.LineScale, 15); }
        }
        bool touch = _s.Input.UsingTouch;
        float sign = touch ? 24 : 0; // a tap on this corner pauses
        ui.FillRounded(10, 10, (FreePlay ? 150 : 214) + sign, 34, Palette.WithAlpha(Palette.Ink, 205), 0.4f);
        if (touch) TouchView.PauseSign(ui, 23, 19, 16);
        ui.Text(FreePlay ? "FREE PLAY" : $"BREAK  -  next: round {_run!.Round}", 24 + sign, 18, 16, Palette.Ice);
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

        // Until the player has tried it.
        if (_hasRun < 1.5 && _panel == Panel.None && (touch ? "stick" : _s.Input.LabelFor(ControlBindings.Run)) is var key and not ("" or "-"))
        {
            string text = touch ? "Push the stick past its ring to run" : _s.Input.UsingGamepad ? $"{key}  Run" : $"Hold {key} to run";
            float w = ui.MeasureText(text, 14) + 22, y = _run is { Tipsy: true } or { HasMittens: true } ? 72 : 50;
            ui.FillRounded(10, y, w, 24, Palette.WithAlpha(Palette.Ink, 190), 0.5f);
            ui.Text(text, 21, y + 4, 14, Palette.Snow);
        }

        if (_feedback.SantaText is { } intro && _panel == Panel.None)
        {
            float w = ui.MeasureText(intro, 18) + 36;
            ui.FillRounded(480 - w / 2, 84, w, 32, Palette.WithAlpha(Palette.Ink, 215), 0.5f);
            ui.Text(intro, 480, 91, 18, Palette.Gold, Align.Center);
        }
        string? prompt = _panel == Panel.None && _afterFade == null ? Prompt() : null;
        ui.Band(486, 54, Palette.WithAlpha(Palette.Ink, prompt != null || _feedback.Toast != null ? (byte)170 : (byte)0));
        _prompt.Draw(ui, _s.Input.Prompt(prompt), _feedback, UiCanvas.Width / 2, 497);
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
        if (_near is { Id: "present" }) return _d.Message(_presentWaiting ? "present_ready" : "present_none");
        if (_near is { Id: "ride" }) return TeamMet < TeamSize ? _d.Message("ride_locked", TeamMet) : _d.Message("ride_ready");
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
        if (i.UsingTouch) TouchView.PauseSign(ui, 134, 41, 18);
        if (_line != null) SpeechBubble.Draw(ui, _line, 480, 270, _elf.LineScale, 16);
    }

    private void DrawRangeUi(UiCanvas ui)
    {
        var range = _range!;
        ui.FillRounded(10, 10, 130, 58, Palette.WithAlpha(Palette.Ink, 205), 0.25f);
        ui.Text("TIME", 22, 16, 13, Palette.Ice);
        ui.Text($"{Math.Ceiling(range.SecondsLeft):0}", 22, 30, 32, range.SecondsLeft < 10 ? Palette.Berry : Palette.Snow);
        if (_s.Input.UsingTouch) TouchView.LeaveSign(ui, 112, 31, 16);
        ui.FillRounded(800, 10, 150, 58, Palette.WithAlpha(Palette.Ink, 205), 0.25f);
        ui.Text("SCORE", 938, 16, 13, Palette.Ice, Align.Right);
        ui.Text(range.Score.ToString(), 938, 30, 32, Palette.Gold, Align.Right);
        float dot = _s.Input.UsingTouch ? 1.7f : 1; // a phone's screen is small
        ui.Circle(480, 270, 3.2f * dot, Palette.WithAlpha(Palette.Ink, 180));
        ui.Circle(480, 270, 2 * dot, range.Reload > 0 ? Palette.Shade(Palette.Snow, 0.6f) : Palette.Snow);
        string hint = _d.Message("range_hint", _s.Input.LabelFor(ControlBindings.Throw), _s.Input.Label(InputAction.Back));
        ui.Band(500, 40, Palette.WithAlpha(Palette.Ink, 150));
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
            if (rest.Length > 0) { float yaw = float.Parse(rest[0], inv); _legs.FaceInstantly(yaw); _lastFacing = yaw; foreach (var c in new[] { _yardCamera, _tavernCamera, _hallCamera, _barnCamera }) c.LookAlong(yaw); }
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
            case "santa" or "quarters":
                var spotAt = _at;
                var room = parts[0] == "santa" ? (InteriorLayout)_winter.North.Santa : _winter.North.Quarters;
                if (parts.Length == 1) EnterRoom(parts[0] == "santa" ? Place.Santa : Place.Quarters, room);
                else (_place, _at) = (parts[0] == "santa" ? Place.Santa : Place.Quarters, spotAt);
                _last = _at;
                if (parts.Length == 1) _lastFacing = 180;
                if (parts.Length > 2 && room.Spots.Find(s => s.Id == string.Join(":", parts[2..])) is { } use) Use(use);
                break;
            case "flight":
                StartFlight();
                double along = parts.Length > 2 ? double.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture) : 0;
                for (int k = 0; k < 60 * 120 && _flight!.S < along; k++) { SteerToStar(_flight); _flightView.AfterStep(_flight); }
                break;
            case "bake":
                StartBaking();
                for (int k = 0; k < 60 * 120 && parts.Length > 2 && !_baking!.Phase.ToString().Equals(parts[2], StringComparison.OrdinalIgnoreCase); k++)
                    _baking.Update(_baking.Phase == CookiePhase.Cut ? Math.Abs(_baking.Cutter) < 0.2 : _baking.Heat > 0.8, _baking.Phase == CookiePhase.Ice && k % 8 == 0 ? _baking.Icing[_baking.Current][_baking.Piped] + 1 : 0);
                if (_baking!.Phase == CookiePhase.Done) FinishBaking();
                break;
            case "yeti": if (parts.Length == 1) { _at = _last = (99.6, -17.2); _legs.FaceInstantly(180); _lastFacing = 180; _yardCamera.LookAlong(180); } Use(_winter.Yard.Spot("yeti")!); break;
            case "range": StartRange(); _aimPitch = 0.12f; break;
            case "advent": Open(Panel.Advent); break;
            case "shop": // --outside shop:x,z:tab,item
                if (parts.Length == 1) _at = _last = (54.85, -6.6);
                Open(Panel.Shop);
                if (parts.Length > 2 && parts[2].Split(',') is [var tab, var item]) (_panels.ShopTab, _selected) = (int.Parse(tab), int.Parse(item));
                break;
            case "foam": _effect = DrinkEffect.Foam; _effectLeft = 99; Say("Ho-Ho-Whoa!", 60); break;
            case "warm": _effect = DrinkEffect.Warm; _effectLeft = 99; break;
            case "sparkle": _effect = DrinkEffect.Sparkle; _effectLeft = 99; break;
            case "cocoa": Use(_winter.Yard.Spot("cocoa")!); break;
            case "letter": Use(_winter.Yard.Spot("post")!); break;
            case "result": _sled = new SledRun(_yard.Outdoors.Course); FinishSled(); break;
        }
    }

}
