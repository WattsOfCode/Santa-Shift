using SantaShift.Core.Models;

namespace SantaShift.Core.Rules;

/// <summary>
/// The shape of the ground outside: flat round the workshop and the village, snowy hills beyond, and the sled run dug into
/// them. The terrain mesh and everything standing on the snow use the same heights.
/// </summary>
/// <param name="nooks">More flat ground, among the hills.</param>
public sealed class YardTerrain(SledCourse course, MetreRect flat, IReadOnlyList<MetreRect>? nooks = null)
{
    /// <summary>The flat ground also covers the workshop itself (x -16 to 16, z -9 to 8).</summary>
    private double FlatDistance(double x, double z)
    {
        static double Box(double x, double z, double x0, double z0, double x1, double z1)
        {
            double dx = Math.Max(0, Math.Max(x0 - x, x - x1)), dz = Math.Max(0, Math.Max(z0 - z, z - z1));
            return Math.Sqrt(dx * dx + dz * dz);
        }
        double d = Math.Min(Box(x, z, flat.MinX, flat.MinZ, flat.MaxX, flat.MaxZ), Box(x, z, -16, -9, 16, 8));
        foreach (var n in nooks ?? []) d = Math.Min(d, Box(x, z, n.MinX - 1, n.MinZ - 3, n.MaxX + 1, n.MaxZ));
        return d;
    }

    public double Height(double x, double z)
    {
        double d = FlatDistance(x, z);
        if (d <= 0) return 0;
        return Slope(x, z, d) * Math.Min(1, d / 2.5); // meets the flat ground without a step
    }

    private double Slope(double x, double z, double d)
    {
        double hill = 0;
        if (d > 0)
        {
            double ease = Math.Min(1, d / 14);
            ease *= ease * (3 - 2 * ease);
            // The hills climb to the north, where the run comes down, and roll gently elsewhere.
            double north = Math.Max(0, -z - 14) * 0.21;
            double roll = 1.1 * Math.Sin(x * 0.075 + 1.3) * Math.Cos(z * 0.06) + 0.6 * Math.Sin(x * 0.19 + z * 0.13);
            hill = ease * (Math.Min(d, 60) * 0.045 + north + roll + 0.7);
        }
        if (course.Length <= 0) return hill;
        var (away, s) = course.Nearest(x, z);
        if (away > 26) return hill;
        double run = course.At(s).Y;
        if (away <= course.HalfWidth) return run + course.Bank(away) - 0.05;
        // From the lip of the run, blend back into the hillside.
        double t = Math.Min(1, (away - course.HalfWidth) / (26 - course.HalfWidth));
        t *= t * (3 - 2 * t);
        double lip = run + course.Bank(course.HalfWidth) + Math.Min(0.5, (away - course.HalfWidth) * 0.3);
        return lip + (hill - lip) * t;
    }
}

/// <summary>Walking about outside or in the tavern: slides along walls, like the workshop's floor (metres).</summary>
/// <param name="nooks">Extra places to walk that overlap the main bounds.</param>
public sealed class YardWalk(MetreRect bounds, IReadOnlyList<MetreBox> solid, double speed, IReadOnlyList<MetreRect>? nooks = null)
{
    private const double Radius = 0.28;

    public (double X, double Z) Move((double X, double Z) at, double dx, double dz, double seconds)
    {
        double n = Math.Sqrt(dx * dx + dz * dz);
        if (n > 1) (dx, dz) = (dx / n, dz / n);
        double x = at.X + dx * speed * seconds;
        if (!Blocked(x, at.Z)) at.X = x;
        double z = at.Z + dz * speed * seconds;
        if (!Blocked(at.X, z)) at.Z = z;
        return at;
    }

    public bool Blocked(double x, double z)
    {
        static bool Within(MetreRect r, double x, double z) => x >= r.MinX + Radius && x <= r.MaxX - Radius && z >= r.MinZ + Radius && z <= r.MaxZ - Radius;
        if (!Within(bounds, x, z) && !(nooks?.Any(n => Within(n, x, z)) ?? false)) return true;
        foreach (var b in solid)
            if (Math.Abs(x - b.X) < b.W / 2 + Radius && Math.Abs(z - b.Z) < b.D / 2 + Radius) return true;
        return false;
    }

    /// <summary>The nearest spot in reach, or null.</summary>
    public static YardSpot? Nearest(IEnumerable<YardSpot> spots, double x, double z)
    {
        YardSpot? best = null;
        double nearest = double.MaxValue;
        foreach (var s in spots)
        {
            double d = Math.Sqrt((s.X - x) * (s.X - x) + (s.Z - z) * (s.Z - z));
            if (d <= s.Reach && d < nearest) (best, nearest) = (s, d);
        }
        return best;
    }
}

public enum SnowballEventType { Thrown, Hit, Missed, TimeUp }

public readonly record struct SnowballEvent(SnowballEventType Type, int Target = -1, int Points = 0, double X = 0, double Y = 0, double Z = 0);

/// <summary>
/// The snowball range: throw at sliding wooden elves and clockwork reindeer until time is up. Positions are metres from the
/// thrower: X to the right, Z downrange, Y up. A hit target drops, then pops back up a moment later.
/// </summary>
public sealed class SnowballRange(RangeData data)
{
    public const double Step = 1.0 / 60, Gravity = 9.8, HandHeight = 1.05, BallRadius = 0.12;
    private const double DownSeconds = 1.6;

    public RangeData Data => data;
    public double Seconds { get; private set; }
    public double SecondsLeft => Math.Max(0, data.Seconds - Seconds);
    public int Score { get; private set; }
    public int Hits { get; private set; }
    public int Thrown { get; private set; }
    public int Streak { get; private set; }
    public bool Finished { get; private set; }
    public double Reload { get; private set; }

    public sealed class Ball
    {
        public double X, Y, Z, VX, VY, VZ;
    }

    public List<Ball> Balls { get; } = [];
    private readonly double[] _down = new double[data.Targets.Count];
    private readonly List<SnowballEvent> _events = [];

    /// <summary>Tokens for a session: one for every 60 points, and at least one for a hit.</summary>
    public int Tokens => Hits == 0 ? 0 : Math.Max(1, Score / 60);

    public IReadOnlyList<SnowballEvent> Drain()
    {
        var copy = _events.ToArray();
        _events.Clear();
        return copy;
    }

    /// <summary>Where a target is now (its middle, on the ground) and how far it has dropped (0 up, 1 flat).</summary>
    public (double X, double Z, double Down) TargetAt(int i)
    {
        var t = data.Targets[i];
        double x = t.Side + t.Swing * Math.Sin((Seconds / Math.Max(0.5, t.Period) + t.Phase) * 2 * Math.PI);
        double down = _down[i] <= 0 ? 0 : Math.Min(1, Math.Min((DownSeconds - _down[i]) * 6, _down[i] * 4));
        return (x, t.Out, down);
    }

    /// <summary>The speed a ball leaves at for an aim: yaw to the right and pitch up, in radians.</summary>
    public (double X, double Y, double Z) Launch(double yaw, double pitch) =>
        (Math.Sin(yaw) * Math.Cos(pitch) * data.ThrowSpeed, Math.Sin(pitch) * data.ThrowSpeed, Math.Cos(yaw) * Math.Cos(pitch) * data.ThrowSpeed);

    /// <summary>Points along the arc a throw would take, for the aiming line.</summary>
    public IEnumerable<(double X, double Y, double Z)> Arc(double yaw, double pitch)
    {
        var (vx, vy, vz) = Launch(yaw, pitch);
        for (double t = 0.06; t < 2.5; t += 0.07)
        {
            double y = HandHeight + vy * t - Gravity * t * t / 2;
            if (y < 0) yield break;
            yield return (vx * t, y, vz * t);
        }
    }

    public bool Throw(double yaw, double pitch)
    {
        if (Finished || Reload > 0) return false;
        var (vx, vy, vz) = Launch(yaw, pitch);
        Balls.Add(new Ball { Y = HandHeight, VX = vx, VY = vy, VZ = vz });
        Thrown++;
        Reload = data.ReloadSeconds;
        _events.Add(new SnowballEvent(SnowballEventType.Thrown));
        return true;
    }

    public void Update()
    {
        if (Finished) return;
        Seconds += Step;
        Reload = Math.Max(0, Reload - Step);
        for (int i = 0; i < _down.Length; i++) _down[i] = Math.Max(0, _down[i] - Step);

        for (int b = Balls.Count - 1; b >= 0; b--)
        {
            var ball = Balls[b];
            ball.VY -= Gravity * Step;
            double z0 = ball.Z;
            ball.X += ball.VX * Step;
            ball.Y += ball.VY * Step;
            ball.Z += ball.VZ * Step;
            int hit = HitTarget(ball, z0);
            if (hit >= 0)
            {
                _down[hit] = DownSeconds;
                Hits++;
                Streak++;
                int points = data.Targets[hit].Points + Math.Min(Streak - 1, 5) * 2;
                Score += points;
                _events.Add(new SnowballEvent(SnowballEventType.Hit, hit, points, ball.X, ball.Y, ball.Z));
                Balls.RemoveAt(b);
            }
            else if (ball.Y <= 0 || ball.Z > 40)
            {
                Streak = 0;
                _events.Add(new SnowballEvent(SnowballEventType.Missed, X: ball.X, Y: Math.Max(0, ball.Y), Z: ball.Z));
                Balls.RemoveAt(b);
            }
        }
        if (Seconds < data.Seconds) return;
        Finished = true;
        _events.Add(new SnowballEvent(SnowballEventType.TimeUp));
    }

    /// <summary>The target a ball went through this step (it is checked where it crosses each one's line), or -1.</summary>
    private int HitTarget(Ball ball, double z0)
    {
        for (int i = 0; i < data.Targets.Count; i++)
        {
            var t = data.Targets[i];
            if (_down[i] > 0 || z0 > t.Out || ball.Z < t.Out - BallRadius) continue;
            var (x, _, _) = TargetAt(i);
            double half = t.Kind == "deer" ? 0.6 : 0.34, top = t.Kind == "deer" ? 1.4 : 1.55;
            if (Math.Abs(ball.X - x) < half + BallRadius && ball.Y < top + BallRadius && ball.Y > 0.1) return i;
        }
        return -1;
    }
}

/// <summary>
/// Building a snowman: roll a ball by walking with it until it is big enough, set it down, and again for the next, smaller,
/// tier. Three make a snowman.
/// </summary>
public sealed class SnowmanBuilder
{
    /// <summary>Radius of each tier when it is done (metres), and of a ball just started.</summary>
    public static readonly double[] TierRadius = [0.5, 0.36, 0.24];
    public const double StartRadius = 0.1;

    /// <summary>Metres to roll for each tier.</summary>
    public static readonly double[] RollMetres = [9, 6, 4];

    /// <summary>Tiers already stacked.</summary>
    public int Tiers { get; private set; }
    public bool Rolling { get; private set; }
    public double Rolled { get; private set; }

    public double Radius => Rolling ? StartRadius + (TierRadius[Tiers] - StartRadius) * Progress : 0;
    public double Progress => Rolling ? Math.Min(1, Rolled / RollMetres[Tiers]) : 0;
    public bool BigEnough => Rolling && Progress >= 1;

    public void StartBall()
    {
        if (Rolling || Tiers >= TierRadius.Length) return;
        Rolling = true;
        Rolled = 0;
    }

    public void Roll(double metres)
    {
        if (Rolling) Rolled += Math.Max(0, metres);
    }

    /// <summary>Lifts the finished ball into place. True when that completes the snowman (the builder is then ready for another).</summary>
    public bool Stack()
    {
        if (!BigEnough) return false;
        Rolling = false;
        Tiers++;
        if (Tiers < TierRadius.Length) return false;
        Tiers = 0;
        return true;
    }

    /// <summary>Adds a finished snowman to the yard: the next free spot, or the oldest one's once they are all taken.</summary>
    public static Snowman Add(List<Snowman> built, int spots, int seed, string[] scarves, string[] names)
    {
        var random = new Random(seed);
        var taken = built.Select(b => b.Spot).ToHashSet();
        int spot = Enumerable.Range(0, Math.Max(1, spots)).Where(i => !taken.Contains(i)).DefaultIfEmpty(-1).First();
        if (spot < 0) { spot = built[0].Spot; built.RemoveAt(0); }
        var man = new Snowman
        {
            Spot = spot, Hat = random.Next(3), Scarf = scarves.Length > 0 ? scarves[random.Next(scarves.Length)] : "",
            Name = names.Length > 0 ? names[random.Next(names.Length)] : "",
        };
        built.Add(man);
        return man;
    }
}

/// <summary>
/// Who says what in the tavern, and when: every 6 to 12 seconds somebody has something to say, sooner after the counter bell
/// or a new face at the door. Lines come from the patron's own trade, or from what happened on the last shift; none repeats
/// until the rest of its list has been heard.
/// </summary>
public sealed class TavernChat(TavernBook book, ShiftMemory memory, int seed)
{
    public sealed record Bubble(int Seat, string Text, double Start, double End);

    private readonly Random _random = new(seed);
    private readonly Dictionary<string, Queue<string>> _decks = new();
    private double _next = 0.8;
    private int _busyLeft = 4; // walking in after a shift: a few quick remarks
    private int _sinceGossip;

    public double Seconds { get; private set; }
    public List<Bubble> Bubbles { get; } = [];

    /// <summary>Someone rang the bell: the whole room answers at once, then keeps chattering for a while.</summary>
    public void Ring()
    {
        Bubbles.Clear();
        var seats = Enumerable.Range(0, book.Seats.Count).OrderBy(_ => _random.Next()).Take(4).ToList();
        for (int i = 0; i < seats.Count; i++)
            if (Draw("bell", book.BellLines) is { } line)
                Bubbles.Add(new Bubble(seats[i], line, Seconds + 0.25 * i, Seconds + 0.25 * i + book.BubbleSeconds * 0.8));
        _busyLeft = 5;
        _next = Seconds + 2.2;
    }

    public void Update(double dt)
    {
        Seconds += dt;
        Bubbles.RemoveAll(b => b.End <= Seconds);
        if (Seconds < _next || book.Seats.Count == 0) return;
        var span = _busyLeft > 0 ? book.BusyChatSeconds : book.ChatSeconds;
        if (_busyLeft > 0) _busyLeft--;
        _next = Seconds + span[0] + _random.NextDouble() * (span[1] - span[0]);

        var free = Enumerable.Range(0, book.Seats.Count).Where(i => Bubbles.All(b => b.Seat != i)).ToList();
        if (free.Count == 0) return;
        int seat = free[_random.Next(free.Count)];
        // Every other remark is about the shift just worked, while there is something to say about it.
        string? line = null;
        if (_sinceGossip++ % 2 == 0) line = Draw("gossip", book.Gossip.Where(g => g.Needs != "" && memory.Matches(g.Needs)).Select(g => g.Line).ToArray());
        string topic = book.Seats[seat].Topic;
        line ??= Draw(topic, book.Chat.GetValueOrDefault(topic) ?? []) ?? Draw("banter", book.Chat.GetValueOrDefault("banter") ?? []);
        if (line != null) Bubbles.Add(new Bubble(seat, line, Seconds, Seconds + book.BubbleSeconds));
    }

    /// <summary>The next line from a shuffled deck, reshuffled when it runs out.</summary>
    private string? Draw(string deck, string[] lines)
    {
        if (lines.Length == 0) return null;
        if (!_decks.TryGetValue(deck, out var queue) || queue.Count == 0)
            _decks[deck] = queue = new Queue<string>(lines.OrderBy(_ => _random.Next()));
        return queue.Dequeue();
    }

    /// <summary>A bubble's size now: pops in past full size, settles, and shrinks away at the end (0..1.1).</summary>
    public static double Scale(Bubble b, double now)
    {
        double age = now - b.Start, left = b.End - now;
        if (age < 0 || left <= 0) return 0;
        if (age < 0.18) return age / 0.18 * 1.1;
        if (age < 0.28) return 1.1 - (age - 0.18);
        return left < 0.25 ? left / 0.25 : 1;
    }
}
