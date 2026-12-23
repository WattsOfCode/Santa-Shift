using SantaShift.Core.Models;

namespace SantaShift.Core.Rules;

/// <summary>Where somebody on their rounds has got to, for the view to draw.</summary>
public sealed class Walker
{
    public required NpcSpec Spec { get; init; }
    public double X, Y, Z;

    /// <summary>Degrees, 0 = facing south (+z), like everything in the yard and the rooms.</summary>
    public double Yaw;
    public bool Walking;

    /// <summary>What they are busy with, once settled: a stop's <see cref="NpcStop.Do"/>. Empty on the way there.</summary>
    public string Doing = "";

    /// <summary>Seconds since they settled down to it.</summary>
    public double Busy;

    /// <summary>Carrying something: picked up at a "fetch" stop, put down at the next one.</summary>
    public bool Loaded;

    /// <summary>What they are on their way to do (or doing), and what they did before that.</summary>
    public string Bound => Stop?.Do ?? "";
    public string Last { get; internal set; } = "";

    /// <summary>The stop they are at or on their way to.</summary>
    public string StopId => Stop?.Id ?? "";

    /// <summary>Stepping up to a stop, or down from one.</summary>
    public bool Settling => Now == Step.Settling || (Now == Step.Going && Settled > 0);

    /// <summary>Gone indoors for a while.</summary>
    public bool Hidden => Doing == "inside";

    internal NpcStop? Stop;
    internal readonly Queue<(double X, double Z)> Way = new();
    internal double Left, Settled, Waited, Impatient;
    internal double FromX, FromZ, FromYaw;
    internal enum Step { Settling, Staying, Going }
    internal Step Now;
}

/// <summary>
/// People with somewhere to be. Each picks a free stop, walks to it round the furniture, settles down, does something for a while,
/// gets up and goes on. Nobody shares a stop, and nobody walks through the player: they wait a moment, then go by. It is only for
/// show; nothing here touches the shift.
/// </summary>
public sealed class NpcRounds
{
    private const double SettleSeconds = 0.55, TurnPerSecond = 420, Room = 0.75;

    private readonly IReadOnlyList<NpcStop> _stops;
    private readonly YardWalk _walk;
    private readonly MetreRect _bounds;
    private readonly Random _random;
    private readonly double _cell;
    private readonly int _cols, _rows;
    private readonly bool[] _free;
    private readonly double[] _deep; // the snow at each cell
    private readonly double[] _cost;
    private readonly int[] _back;
    private readonly PriorityQueue<int, double> _open = new();

    public IReadOnlyList<Walker> All { get; }

    /// <summary>The walkable cells and the depth of snow for each place, by its bounds (the object from the content files).</summary>
    private static readonly Dictionary<MetreRect, (bool[] Free, double[] Deep)> Maps = new(ReferenceEqualityComparer.Instance);

    /// <param name="height">How high the snow lies: they go round the deeper mounds. Leave out indoors.</param>
    public NpcRounds(IReadOnlyList<NpcStop> stops, IReadOnlyList<NpcSpec> specs, MetreRect bounds, YardWalk walk, int seed, Func<double, double, double>? height = null)
    {
        (_stops, _walk, _bounds, _random) = (stops, walk, bounds, new Random(seed));
        _cell = (bounds.MaxX - bounds.MinX) * (bounds.MaxZ - bounds.MinZ) > 500 ? 0.4 : 0.2;
        _cols = (int)((bounds.MaxX - bounds.MinX) / _cell) + 1;
        _rows = (int)((bounds.MaxZ - bounds.MinZ) / _cell) + 1;
        (_cost, _back) = (new double[_cols * _rows], new int[_cols * _rows]);
        // Where one can walk never changes, and working it out for the whole village takes long enough to see: once for each place is enough.
        if (!Maps.TryGetValue(bounds, out var map))
        {
            map = (new bool[_cols * _rows], new double[_cols * _rows]);
            for (int i = 0; i < map.Free.Length; i++)
            {
                var (x, z) = Centre(i);
                map.Free[i] = !walk.Blocked(x, z);
                map.Deep[i] = map.Free[i] ? height?.Invoke(x, z) ?? 0 : 0;
            }
            Maps[bounds] = map;
        }
        (_free, _deep) = map;

        var all = new List<Walker>();
        All = all;
        foreach (var spec in specs) // everybody is already busy somewhere when the player walks in
        {
            var npc = new Walker { Spec = spec };
            all.Add(npc);
            if ((Home(spec) ?? Pick(npc)) is not { } stop) continue;
            npc.Stop = stop;
            (npc.FromX, npc.FromZ) = Beside(stop) ?? (stop.X, stop.Z);
            (npc.X, npc.Y, npc.Z, npc.Yaw, npc.FromYaw) = (stop.X, stop.Y, stop.Z, stop.Yaw, stop.Yaw);
            (npc.Now, npc.Doing, npc.Settled) = (Walker.Step.Staying, stop.Do, 1);
            npc.Left = Stay(stop) * _random.NextDouble();
            npc.Busy = _random.NextDouble() * 5;
        }
    }

    private double Stay(NpcStop s) => s.Seconds[0] + _random.NextDouble() * (s.Seconds[^1] - s.Seconds[0]);

    private NpcStop? Home(NpcSpec spec) => spec.Home == null ? null : _stops.FirstOrDefault(s => s.Id == spec.Home);

    private bool Suits(NpcSpec spec, NpcStop s) => s.For == null ? !spec.Own : s.For == spec.Id;

    /// <summary>Somewhere else to go: a stop nobody has. Whoever has a home goes back to it between outings; near ones are likelier.</summary>
    private NpcStop? Pick(Walker npc)
    {
        if (Home(npc.Spec) is { } home && npc.Stop != null && npc.Stop != home) return home;
        var open = _stops.Where(s => s != npc.Stop && Suits(npc.Spec, s) && All.All(o => o.Stop != s) && All.All(o => o.Spec.Home == null || o.Spec.Home != s.Id)).ToList();
        if (open.Count == 0) return null;
        if (npc.Stop == null) return open[_random.Next(open.Count)];
        double Weight(NpcStop s) => 1 / (6 + Math.Sqrt((s.X - npc.X) * (s.X - npc.X) + (s.Z - npc.Z) * (s.Z - npc.Z)));
        double roll = _random.NextDouble() * open.Sum(Weight);
        foreach (var s in open) if ((roll -= Weight(s)) <= 0) return s;
        return open[^1];
    }

    /// <summary>Puts somebody at a stop at once (Mrs Claus, when the baking starts).</summary>
    /// <param name="stopId">The stop's id, or for one without, what is done there.</param>
    public void Send(Walker npc, string stopId)
    {
        if (_stops.FirstOrDefault(s => s.Id == stopId || (s.Do == stopId && s.Id == "" && Suits(npc.Spec, s))) is not { } stop) return;
        npc.Way.Clear();
        (npc.Stop, npc.X, npc.Y, npc.Z, npc.Yaw, npc.FromYaw) = (stop, stop.X, stop.Y, stop.Z, stop.Yaw, stop.Yaw);
        (npc.FromX, npc.FromZ) = Beside(stop) ?? (stop.X, stop.Z);
        (npc.Now, npc.Doing, npc.Walking, npc.Settled, npc.Busy, npc.Left) = (Walker.Step.Staying, stop.Do, false, 1, 0, Stay(stop));
    }

    /// <param name="player">Where the player is, if about.</param>
    /// <param name="busy">Somebody the player is talking to: they stand still and turn to face them.</param>
    public void Update(double dt, (double X, double Z)? player = null, Walker? busy = null)
    {
        for (int i = 0; i < All.Count; i++)
        {
            var npc = All[i];
            if (npc.Stop == null) continue;
            if (npc == busy && player is { } p)
            {
                npc.Walking = false;
                Turn(npc, Heading(p.X - npc.X, p.Z - npc.Z), dt);
                continue;
            }
            switch (npc.Now)
            {
                case Walker.Step.Staying:
                    npc.Busy += dt;
                    if (npc.Stop.Y == 0) Turn(npc, npc.Stop.Yaw, dt * 0.6);
                    if ((npc.Left -= dt) <= 0) SetOff(npc);
                    break;
                case Walker.Step.Going: Walk(npc, i, dt, player); break;
                case Walker.Step.Settling:
                    npc.Settled += dt / SettleSeconds;
                    Between(npc);
                    if (npc.Settled < 1) break;
                    (npc.Now, npc.Doing, npc.Busy, npc.Left) = (Walker.Step.Staying, npc.Stop.Do, 0, Stay(npc.Stop));
                    npc.Loaded = npc.Stop.Do == "fetch";
                    break;
            }
        }
    }

    /// <summary>Stepping from the floor beside a stop onto it: turning, and up onto a seat.</summary>
    private void Between(Walker npc)
    {
        double t = Math.Clamp(npc.Settled, 0, 1);
        t = t * t * (3 - 2 * t);
        var s = npc.Stop!;
        npc.X = npc.FromX + (s.X - npc.FromX) * t;
        npc.Z = npc.FromZ + (s.Z - npc.FromZ) * t;
        npc.Y = s.Y * t;
        npc.Yaw = npc.FromYaw + Difference(npc.FromYaw, s.Yaw) * t;
        npc.Walking = npc.Now == Walker.Step.Settling && s.Y == 0 && Math.Abs(s.X - npc.FromX) + Math.Abs(s.Z - npc.FromZ) > 0.15;
    }

    private void SetOff(Walker npc)
    {
        var from = npc.Stop!;
        if (Pick(npc) is not { } next || Beside(next) is not { } to || Route((npc.FromX, npc.FromZ), to) is not { } way) { npc.Left = 2 + _random.NextDouble() * 4; return; }
        npc.Way.Clear();
        foreach (var p in way) npc.Way.Enqueue(p);
        // Up from the old stop first; the new one is taken from now on.
        double yaw = way.Count > 1 ? Heading(way[1].X - npc.FromX, way[1].Z - npc.FromZ) : npc.Yaw;
        (npc.Doing, npc.Walking, npc.Waited, npc.Impatient) = ("", false, 0, 0);
        _rising[npc] = from;
        npc.FromYaw = yaw;
        npc.Stop = next;
        npc.Last = from.Do;
        npc.Now = Walker.Step.Going;
        if (from.Y > 0 || Math.Abs(from.X - npc.FromX) + Math.Abs(from.Z - npc.FromZ) > 0.05) npc.Settled = 1;
        else _rising.Remove(npc);
    }

    /// <summary>Who is still getting up, and from what.</summary>
    private readonly Dictionary<Walker, NpcStop> _rising = new();

    private void Walk(Walker npc, int index, double dt, (double X, double Z)? player)
    {
        if (_rising.TryGetValue(npc, out var from))
        {
            npc.Settled -= dt / SettleSeconds;
            double t = Math.Clamp(npc.Settled, 0, 1);
            t = t * t * (3 - 2 * t);
            var (fx, fz) = npc.Way.Count > 0 ? npc.Way.Peek() : (from.X, from.Z);
            (npc.X, npc.Y, npc.Z) = (fx + (from.X - fx) * t, from.Y * t, fz + (from.Z - fz) * t);
            npc.Yaw = npc.FromYaw + Difference(npc.FromYaw, from.Yaw) * t;
            if (npc.Settled > 0) return;
            _rising.Remove(npc);
            npc.Y = 0;
        }
        while (npc.Way.Count > 0 && Far(npc, npc.Way.Peek()) < 0.06) npc.Way.Dequeue();
        if (npc.Way.Count == 0)
        {
            (npc.FromX, npc.FromZ, npc.FromYaw) = (npc.X, npc.Z, npc.Yaw);
            (npc.Settled, npc.Now) = (0, Walker.Step.Settling);
            return;
        }
        var to = npc.Way.Peek();
        double dx = to.X - npc.X, dz = to.Z - npc.Z, far = Math.Sqrt(dx * dx + dz * dz), heading = Heading(dx, dz);
        Turn(npc, heading, dt);
        npc.Impatient = Math.Max(0, npc.Impatient - dt);
        bool blocked = npc.Impatient <= 0 && ((player is { } p && InTheWay(npc, p.X, p.Z, dx / far, dz / far))
            || All.Take(index).Any(o => o.Walking && !o.Hidden && InTheWay(npc, o.X, o.Z, dx / far, dz / far)));
        if (blocked)
        {
            npc.Walking = false;
            if ((npc.Waited += dt) > 1.8) (npc.Waited, npc.Impatient) = (0, 2.5); // round the side, then
            return;
        }
        npc.Waited = 0;
        npc.Walking = true;
        double off = Math.Abs(Difference(npc.Yaw, heading)), pace = npc.Spec.Speed * (off > 80 ? 0.1 : off > 35 ? 0.55 : 1);
        double step = Math.Min(far, pace * dt);
        npc.X += dx / far * step;
        npc.Z += dz / far * step;
    }

    private static bool InTheWay(Walker npc, double x, double z, double dx, double dz)
    {
        double ax = x - npc.X, az = z - npc.Z, d = Math.Sqrt(ax * ax + az * az);
        return d < Room && (d < 0.01 || (ax * dx + az * dz) / d > 0.35);
    }

    private static double Far(Walker n, (double X, double Z) p) => Math.Sqrt((p.X - n.X) * (p.X - n.X) + (p.Z - n.Z) * (p.Z - n.Z));

    private static double Heading(double dx, double dz) => Math.Atan2(dx, dz) * 180 / Math.PI;

    private static double Difference(double from, double to)
    {
        double d = (to - from) % 360;
        return d > 180 ? d - 360 : d < -180 ? d + 360 : d;
    }

    private static void Turn(Walker npc, double to, double dt)
    {
        double d = Difference(npc.Yaw, to), most = TurnPerSecond * dt;
        npc.Yaw += Math.Clamp(d * Math.Min(1, dt * 9), -most, most);
    }

    // ================================================================ finding the way

    private (double X, double Z) Centre(int i) => (_bounds.MinX + (i % _cols + 0.5) * _cell, _bounds.MinZ + (i / _cols + 0.5) * _cell);

    private int CellAt(double x, double z) =>
        Math.Clamp((int)((z - _bounds.MinZ) / _cell), 0, _rows - 1) * _cols + Math.Clamp((int)((x - _bounds.MinX) / _cell), 0, _cols - 1);

    /// <summary>The floor beside a stop: the stop itself if one can stand there, or the nearest place that can be walked to (in front of a seat first).</summary>
    public (double X, double Z)? Beside(NpcStop s)
    {
        if (s.Y == 0 && !_walk.Blocked(s.X, s.Z)) return (s.X, s.Z);
        double a = s.Yaw * Math.PI / 180;
        double ahead = 0.5, best = double.MaxValue;
        (double X, double Z)? at = null;
        double x = s.X + Math.Sin(a) * ahead, z = s.Z + Math.Cos(a) * ahead;
        for (int i = 0; i < _free.Length; i++)
        {
            if (!_free[i]) continue;
            var c = Centre(i);
            double d = (c.X - x) * (c.X - x) + (c.Z - z) * (c.Z - z);
            if (d < best && d < 2.6) (best, at) = (d, c);
        }
        return at;
    }

    /// <summary>A way from one place to another round everything solid, or null. The first point is where it starts.</summary>
    public List<(double X, double Z)>? Route((double X, double Z) from, (double X, double Z) to)
    {
        int start = CellAt(from.X, from.Z), goal = Nearest(to);
        if (goal < 0) return null;
        if (!_free[start]) start = Nearest(from);
        if (start < 0) return null;
        Array.Fill(_cost, double.MaxValue);
        _cost[start] = 0;
        _open.Clear();
        _open.Enqueue(start, 0);
        var target = Centre(goal);
        while (_open.TryDequeue(out int at, out _))
        {
            if (at == goal) break;
            int cx = at % _cols, cz = at / _cols;
            for (int k = 0; k < 9; k++)
            {
                int nx = cx + k % 3 - 1, nz = cz + k / 3 - 1, next = nz * _cols + nx;
                if (k == 4 || nx < 0 || nz < 0 || nx >= _cols || nz >= _rows || !_free[next]) continue;
                bool corner = nx != cx && nz != cz;
                if (corner && (!_free[cz * _cols + nx] || !_free[nz * _cols + cx])) continue;
                var c = Centre(next);
                double total = _cost[at] + _cell * (corner ? 1.4142 : 1) * (1 + _deep[next] * 6);
                if (total >= _cost[next]) continue;
                (_cost[next], _back[next]) = (total, at);
                _open.Enqueue(next, total + Math.Sqrt((target.X - c.X) * (target.X - c.X) + (target.Z - c.Z) * (target.Z - c.Z)));
            }
        }
        if (_cost[goal] == double.MaxValue) return null;
        var cells = new List<(double X, double Z)> { to };
        for (int at = goal; at != start; at = _back[at]) cells.Add(Centre(at));
        cells.Add(from);
        cells.Reverse();
        // Pulled tight: straight on for as far as nothing is in the way.
        var way = new List<(double X, double Z)> { cells[0] };
        for (int i = 0; i < cells.Count - 1;)
        {
            int j = Math.Min(cells.Count - 1, i + 24);
            while (j > i + 1 && !Clear(cells[i], cells[j])) j--;
            way.Add(cells[j]);
            i = j;
        }
        return way;
    }

    private bool Clear((double X, double Z) a, (double X, double Z) b)
    {
        double d = Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Z - a.Z) * (b.Z - a.Z));
        int n = Math.Max(1, (int)(d / 0.05));
        for (int k = 1; k < n; k++)
        {
            double x = a.X + (b.X - a.X) * k / n, z = a.Z + (b.Z - a.Z) * k / n;
            if (_walk.Blocked(x, z) || _deep[CellAt(x, z)] > 0.15) return false;
        }
        return true;
    }

    private int Nearest((double X, double Z) p)
    {
        int at = CellAt(p.X, p.Z);
        if (_free[at]) return at;
        int cx = at % _cols, cz = at / _cols, best = -1;
        double nearest = double.MaxValue;
        for (int dz = -3; dz <= 3; dz++)
            for (int dx = -3; dx <= 3; dx++)
            {
                int nx = cx + dx, nz = cz + dz;
                if (nx < 0 || nz < 0 || nx >= _cols || nz >= _rows || !_free[nz * _cols + nx]) continue;
                var c = Centre(nz * _cols + nx);
                double d = (c.X - p.X) * (c.X - p.X) + (c.Z - p.Z) * (c.Z - p.Z);
                if (d < nearest) (nearest, best) = (d, nz * _cols + nx);
            }
        return best;
    }
}
