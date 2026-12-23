using SantaShift.Core.Models;

namespace SantaShift.Core.Rules;

/// <summary>A trodden trail as a smooth line of spots, each with its own half width, so nothing is dead straight or square.</summary>
public readonly record struct TrailSpot(double X, double Z, double Half);

/// <summary>
/// The lie of the snow in the yard: winding trails between the houses (yard.json > trails), and low mounds everywhere nobody
/// walks. Mounds are placed by themselves, the same every time, clear of trails, doorsteps, buildings and places to play; the
/// ground's height comes from here so elves walk over them.
/// </summary>
public sealed class YardPaths
{
    public sealed record Mound(double X, double Z, double Radius, double Height);

    public IReadOnlyList<IReadOnlyList<TrailSpot>> Trails { get; }
    public IReadOnlyList<Mound> Mounds { get; }

    private readonly YardLayout _yard;

    public YardPaths(YardLayout yard)
    {
        _yard = yard;
        Trails = yard.Trails.Select((t, i) => Smooth(t, i)).ToList();
        Mounds = Heap(yard);
    }

    private static List<TrailSpot> Smooth(YardTrail trail, int index)
    {
        var p = trail.Points;
        var spots = new List<TrailSpot>();
        double along = 0;
        for (int i = 0; i < p.Count - 1; i++)
        {
            var (a, b, c, d) = (p[Math.Max(0, i - 1)], p[i], p[i + 1], p[Math.Min(p.Count - 1, i + 2)]);
            double length = Math.Sqrt(Math.Pow(c[0] - b[0], 2) + Math.Pow(c[1] - b[1], 2));
            int steps = Math.Max(2, (int)(length / 0.6));
            for (int k = 0; k < steps; k++)
            {
                double t = (double)k / steps;
                along += length / steps;
                // Feet wander: the edges swell and pinch along the way.
                double half = trail.Half * (1 + 0.16 * Math.Sin(along * 0.83 + index * 2.1) + 0.10 * Math.Sin(along * 2.1 + index));
                spots.Add(new TrailSpot(Curve(a[0], b[0], c[0], d[0], t), Curve(a[1], b[1], c[1], d[1], t), half));
            }
        }
        if (p.Count > 0) spots.Add(new TrailSpot(p[^1][0], p[^1][1], trail.Half));
        // Feet cut corners: ease every bend, keeping the two ends where they are.
        for (int pass = 0; pass < 6; pass++)
            for (int i = 1; i < spots.Count - 1; i++)
                spots[i] = spots[i] with { X = (spots[i - 1].X + 2 * spots[i].X + spots[i + 1].X) / 4, Z = (spots[i - 1].Z + 2 * spots[i].Z + spots[i + 1].Z) / 4 };
        return spots;
    }

    private static double Curve(double a, double b, double c, double d, double t) =>
        0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);

    /// <summary>How far a spot is from the edge of the nearest trail (negative: on it).</summary>
    public double FromTrail(double x, double z)
    {
        double best = double.MaxValue;
        foreach (var trail in Trails)
            foreach (var s in trail)
                best = Math.Min(best, Math.Sqrt((s.X - x) * (s.X - x) + (s.Z - z) * (s.Z - z)) - s.Half);
        return best;
    }

    private List<Mound> Heap(YardLayout yard)
    {
        var mounds = new List<Mound>();
        if (yard.Mounds <= 0) return mounds;
        var random = new Random(2512);
        var b = yard.Bounds;
        for (int tries = 0; tries < 6000 && mounds.Count < yard.Mounds; tries++)
        {
            double x = b.MinX - 1 + (b.MaxX - b.MinX + 2) * random.NextDouble(), z = b.MinZ - 3 + (b.MaxZ - b.MinZ + 6) * random.NextDouble();
            double r = 0.7 + 1.9 * random.NextDouble() * random.NextDouble();
            bool beyond = z < b.MinZ || z > b.MaxZ; // past where anyone can go, they can be proper drifts
            double h = beyond ? r * (0.35 + 0.25 * random.NextDouble()) : 0.07 + 0.09 * r * (0.6 + 0.7 * random.NextDouble());
            if (Clear(x, z, r) && mounds.All(m => Math.Sqrt((m.X - x) * (m.X - x) + (m.Z - z) * (m.Z - z)) > (m.Radius + r) * 0.62)) mounds.Add(new Mound(x, z, r, h));
        }
        return mounds;
    }

    private bool Clear(double x, double z, double r)
    {
        if (FromTrail(x, z) < r * 0.55) return false;
        foreach (var s in _yard.Spots) if (Math.Sqrt((s.X - x) * (s.X - x) + (s.Z - z) * (s.Z - z)) < 1.3 + r) return false;
        foreach (var c in _yard.Colliders)
            if (c.W > 1.2 && Math.Abs(x - c.X) < c.W / 2 + r * 0.35 && Math.Abs(z - c.Z) < c.D / 2 + r * 0.35) return false;
        foreach (var k in _yard.KeepFlat.Append(_yard.SnowPatch))
            if (x > k.MinX - r && x < k.MaxX + r && z > k.MinZ - r && z < k.MaxZ + r) return false;
        return true;
    }

    /// <summary>How high the snow lies above the flat here.</summary>
    public double Height(double x, double z)
    {
        double top = 0;
        foreach (var m in Mounds)
        {
            double dx = m.X - x, dz = m.Z - z, q = (dx * dx + dz * dz) / (m.Radius * m.Radius);
            if (q < 1) top = Math.Max(top, m.Height * (1 - q) * (1 - q));
        }
        return top;
    }
}
