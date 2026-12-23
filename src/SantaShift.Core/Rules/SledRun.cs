using SantaShift.Core.Models;

namespace SantaShift.Core.Rules;

public enum SledEventType { Launched, Landed, Trick, Token, Ring, GatePassed, GateMissed, Bump, Boost, Finished }

public readonly record struct SledEvent(SledEventType Type, int Value = 0);

/// <summary>The rider's input for one step: steer -1 (left) to 1, tuck 0 to 1, drift held, trick pressed.</summary>
public readonly record struct SledCommand(double Steer, double Tuck = 0, bool Drift = false, bool Trick = false);

public enum SledMedal { None, Bronze, Silver, Gold }

/// <summary>
/// One run down the hill: light arcade physics, measured along the course (S) and across it (X). Gravity pulls you down the
/// slope, bends throw you outwards, tucking trades steering for speed, and a held drift turns hard and pays you back with a
/// shove when you let go. You can't fall off or fail; the deep snow at the edges only slows you down.
/// </summary>
public sealed class SledRun
{
    public const double Step = 1.0 / 60;
    private const double Gravity = 9.8, MinSpeed = 4.5, TopSpeed = 26;

    public SledCourse Course { get; }

    public double S { get; private set; }
    public double X { get; private set; }
    public double Speed { get; private set; } = 6;

    /// <summary>Sideways speed, right positive.</summary>
    public double SideSpeed { get; private set; }

    /// <summary>Height above the snow, and the upward speed while in the air.</summary>
    public double Air { get; private set; }
    public double UpSpeed { get; private set; }
    public bool InAir => Air > 0 || UpSpeed > 0;

    /// <summary>How far the sled is turned from straight down the run, for the view: radians, right positive.</summary>
    public double Lean { get; private set; }
    public bool Drifting { get; private set; }
    public double DriftSeconds { get; private set; }

    /// <summary>Seconds of a spin trick still to play out; landing during it is a clumsy landing.</summary>
    public double TrickLeft { get; private set; }
    public int Tricks { get; private set; }

    /// <summary>Snow in the face: no steering to speak of until it is wiped off.</summary>
    public double DazedLeft { get; private set; }

    /// <summary>Wobbly from the tavern: the sled wanders by itself a little.</summary>
    public double Wobble { get; }

    public double Seconds { get; private set; }
    public int Tokens { get; private set; }
    public int GatesPassed { get; private set; }
    public int GateStreak { get; private set; }
    public int BestAirTenths { get; private set; }
    public bool Finished { get; private set; }

    /// <summary>Which pickups are gone, by index into the course data.</summary>
    public IReadOnlySet<int> TokensTaken => _tokens;
    public IReadOnlySet<int> RingsTaken => _rings;
    public IReadOnlyDictionary<int, bool> Gates => _gates;

    private readonly HashSet<int> _tokens = [], _rings = [], _hit = [], _launched = [];
    private readonly Dictionary<int, bool> _gates = new();
    private readonly List<SledEvent> _events = [];
    private double _airTime;

    public SledRun(SledCourse course, double wobble = 0)
    {
        Course = course;
        Wobble = wobble;
    }

    public IReadOnlyList<SledEvent> Drain()
    {
        var copy = _events.ToArray();
        _events.Clear();
        return copy;
    }

    public void Update(SledCommand cmd)
    {
        if (Finished) return;
        Seconds += Step;
        var here = Course.At(S);
        double steer = Math.Clamp(cmd.Steer, -1, 1), tuck = Math.Clamp(cmd.Tuck, 0, 1);
        if (Wobble > 0) steer = Math.Clamp(steer + Wobble * 0.55 * Math.Sin(Seconds * 2.3) * Math.Sin(Seconds * 0.9 + 1), -1, 1);
        if (DazedLeft > 0) { DazedLeft -= Step; steer *= 0.25; tuck = 0; }

        if (InAir) Fly(steer, cmd.Trick);
        else Slide(here, steer, tuck, cmd.Drift);

        double before = S;
        S += Speed * Step;
        X += SideSpeed * Step;
        double wall = Course.HalfWidth + 0.6;
        if (Math.Abs(X) > wall) (X, SideSpeed) = (Math.Sign(X) * wall, -SideSpeed * 0.3);

        Collect(before);
        double lean = Math.Atan2(SideSpeed, Math.Max(6, Speed)) * (Drifting ? 2.1 : 1.2) + (Drifting ? steer * 0.35 : 0);
        Lean += (lean - Lean) * 0.18;

        if (S < Course.Length - 2) return;
        Finished = true;
        _events.Add(new SledEvent(SledEventType.Finished));
    }

    private void Slide(CoursePoint here, double steer, double tuck, bool drift)
    {
        // Along the run: downhill pull against drag; the drag of a tucked rider is a little over half.
        double drag = 0.0062 * (1 - 0.42 * tuck) + (Drifting ? 0.006 : 0);
        double pull = Gravity * here.Slope / Math.Sqrt(1 + here.Slope * here.Slope);
        double friction = 0.55;
        double edge = Math.Abs(X) / Course.HalfWidth;
        if (edge > 0.86) friction += 9 * (edge - 0.86) / 0.14 * Speed / 14; // deep snow
        Speed += (pull - friction - drag * Speed * Speed) * Step;
        Speed = Math.Clamp(Speed, MinSpeed, TopSpeed);

        // Drifting: held with some steering, it bites harder; letting go after a good long one gives a shove.
        if (drift && Math.Abs(steer) > 0.2)
        {
            Drifting = true;
            DriftSeconds += Step;
        }
        else
        {
            if (Drifting && DriftSeconds >= 0.6)
            {
                Speed = Math.Min(TopSpeed, Speed + Math.Min(3.2, 1.6 + DriftSeconds));
                _events.Add(new SledEvent(SledEventType.Boost, (int)(DriftSeconds * 10)));
            }
            if (drift) Speed = Math.Max(MinSpeed, Speed - 7 * Step); // no steering: just the brakes
            Drifting = false;
            DriftSeconds = 0;
        }

        // Across it: steering against the grip of the runners, with bends throwing the sled outwards.
        double turn = (Drifting ? 27 : 17) * (1 - 0.45 * tuck);
        double grip = Drifting ? 2.1 : 3.4;
        SideSpeed += (steer * turn - Speed * Speed * here.Bend * 0.85 - SideSpeed * grip) * Step;
        if (edge > 0.8) SideSpeed -= Math.Sign(X) * (edge - 0.8) * 26 * Step; // the bank leans you back in
    }

    private void Fly(double steer, bool trick)
    {
        UpSpeed -= Gravity * Step;
        Air += UpSpeed * Step;
        _airTime += Step;
        SideSpeed += steer * 5 * Step;
        if (trick && TrickLeft <= 0 && Air > 0.35)
        {
            TrickLeft = 0.55;
            _events.Add(new SledEvent(SledEventType.Trick));
        }
        if (TrickLeft > 0)
        {
            TrickLeft -= Step;
            if (TrickLeft <= 0) { Tricks++; Tokens++; _events.Add(new SledEvent(SledEventType.Token, 1)); } // a clean spin earns a token
        }
        if (Air > 0) return;
        Air = 0;
        UpSpeed = 0;
        BestAirTenths = Math.Max(BestAirTenths, (int)(_airTime * 10));
        if (TrickLeft > 0) { TrickLeft = 0; Tumble(); }
        else _events.Add(new SledEvent(SledEventType.Landed, (int)(_airTime * 10)));
        _airTime = 0;
    }

    private void Tumble()
    {
        Speed = Math.Max(MinSpeed, Speed * 0.5);
        SideSpeed *= 0.3;
        DazedLeft = 0.9;
        GateStreak = 0;
        _events.Add(new SledEvent(SledEventType.Bump));
    }

    private void Collect(double before)
    {
        var d = Course.Data;
        bool Crossed(double s) => before < s && S >= s;

        for (int i = 0; i < d.Ramps.Count; i++)
            if (!InAir && Crossed(d.Ramps[i].S) && Math.Abs(X - d.Ramps[i].X) < 1.35 && _launched.Add(i))
            {
                UpSpeed = 2.6 + Speed * 0.2;
                Air = 0.75; // the lip of the ramp
                _events.Add(new SledEvent(SledEventType.Launched));
            }
        for (int i = 0; i < d.Tokens.Count; i++)
            if (!_tokens.Contains(i) && Math.Abs(S - d.Tokens[i].S) < 1.2 && Math.Abs(X - d.Tokens[i].X) < 0.95 && Math.Abs(Air - d.Tokens[i].H) < 1.1)
            {
                _tokens.Add(i);
                Tokens++;
                _events.Add(new SledEvent(SledEventType.Token, 1));
            }
        for (int i = 0; i < d.Rings.Count; i++)
            if (!_rings.Contains(i) && Crossed(d.Rings[i].S) && Math.Abs(X - d.Rings[i].X) < 1.0 && Math.Abs(Air - d.Rings[i].H) < 1.2)
            {
                _rings.Add(i);
                Tokens += 2;
                Speed = Math.Min(TopSpeed, Speed + 2.5);
                _events.Add(new SledEvent(SledEventType.Ring, 2));
            }
        for (int i = 0; i < d.Gates.Count; i++)
        {
            if (_gates.ContainsKey(i) || !Crossed(d.Gates[i].S)) continue;
            bool through = Math.Abs(X - d.Gates[i].X) < d.Gates[i].W;
            _gates[i] = through;
            GateStreak = through ? GateStreak + 1 : 0;
            if (through)
            {
                GatesPassed++;
                Speed = Math.Min(TopSpeed, Speed + 0.7);
                if (GateStreak % 4 == 0) { Tokens++; _events.Add(new SledEvent(SledEventType.Token, 1)); }
            }
            _events.Add(new SledEvent(through ? SledEventType.GatePassed : SledEventType.GateMissed, GateStreak));
        }
        for (int i = 0; i < d.Drifts.Count; i++)
            if (Air < 0.5 && !_hit.Contains(i) && Math.Abs(S - d.Drifts[i].S) < 0.9 && Math.Abs(X - d.Drifts[i].X) < 1.0)
            {
                _hit.Add(i);
                Tumble();
            }
    }

    public bool AllGates => Course.Data.Gates.Count > 0 && GatesPassed == Course.Data.Gates.Count;

    public SledMedal Medal
    {
        get
        {
            if (!Finished) return SledMedal.None;
            var m = Course.Data.MedalSeconds;
            return m.Length > 0 && Seconds <= m[0] ? SledMedal.Gold : m.Length > 1 && Seconds <= m[1] ? SledMedal.Silver
                : m.Length > 2 && Seconds <= m[2] ? SledMedal.Bronze : SledMedal.None;
        }
    }
}
