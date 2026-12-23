using SantaShift.Core.Models;

namespace SantaShift.Core.Rules;

/// <summary>A place on the sled run: its middle, the way it heads (flat, unit length), its slope and how sharply it bends.</summary>
/// <param name="Bend">Curvature in 1/metres: positive bends to the right.</param>
public readonly record struct CoursePoint(double X, double Y, double Z, double DirX, double DirZ, double Slope, double Bend);

/// <summary>
/// The sled run as a smooth line down the hill, measured by distance. The rules steer along it, the terrain is dug out to fit
/// it and the view draws from it, so what you see is always what you ride.
/// </summary>
public sealed class SledCourse
{
    private const double Spacing = 1.0; // metres between samples
    private readonly List<CoursePoint> _samples = [];

    public SledData Data { get; }
    public double Length { get; }
    public double HalfWidth => Data.HalfWidth;

    public SledCourse(SledData data)
    {
        Data = data;
        if (data.Points.Count < 2) { _samples.Add(new CoursePoint(0, 0, 0, 0, 1, 0, 0)); return; }

        // A Catmull-Rom curve through the points, walked in tiny steps and resampled evenly by distance.
        var fine = new List<(double X, double Y, double Z)>();
        var p = data.Points.Select(a => (X: a[0], Y: a[1], Z: a[2])).ToList();
        for (int i = 0; i < p.Count - 1; i++)
        {
            var (a, b, c, d) = (p[Math.Max(0, i - 1)], p[i], p[i + 1], p[Math.Min(p.Count - 1, i + 2)]);
            for (int k = 0; k < 60; k++)
            {
                double t = k / 60.0;
                fine.Add((Curve(a.X, b.X, c.X, d.X, t), Curve(a.Y, b.Y, c.Y, d.Y, t), Curve(a.Z, b.Z, c.Z, d.Z, t)));
            }
        }
        fine.Add(p[^1]);

        var even = new List<(double X, double Y, double Z)> { fine[0] };
        double carry = 0;
        for (int i = 1; i < fine.Count; i++)
        {
            double dx = fine[i].X - fine[i - 1].X, dz = fine[i].Z - fine[i - 1].Z, step = Math.Sqrt(dx * dx + dz * dz);
            double at = Spacing - carry;
            while (at <= step)
            {
                double t = at / step;
                even.Add((fine[i - 1].X + dx * t, fine[i - 1].Y + (fine[i].Y - fine[i - 1].Y) * t, fine[i - 1].Z + dz * t));
                at += Spacing;
            }
            carry = (carry + step) % Spacing;
        }

        int n = even.Count;
        var dirs = new (double X, double Z)[n];
        for (int i = 0; i < n; i++)
        {
            var (a, b) = (even[Math.Max(0, i - 2)], even[Math.Min(n - 1, i + 2)]);
            double dx = b.X - a.X, dz = b.Z - a.Z, len = Math.Max(1e-9, Math.Sqrt(dx * dx + dz * dz));
            dirs[i] = (dx / len, dz / len);
        }
        for (int i = 0; i < n; i++)
        {
            int lo = Math.Max(0, i - 3), hi = Math.Min(n - 1, i + 3);
            double run = Math.Max(Spacing, (hi - lo) * Spacing);
            double slope = (even[lo].Y - even[hi].Y) / run; // positive = downhill
            // Heading as an angle; turning right (seen from above, z towards the viewer) makes the cross product positive.
            double cross = dirs[lo].X * dirs[hi].Z - dirs[lo].Z * dirs[hi].X;
            _samples.Add(new CoursePoint(even[i].X, even[i].Y, even[i].Z, dirs[i].X, dirs[i].Z, slope, Math.Asin(Math.Clamp(cross, -1, 1)) / run));
        }
        Length = (n - 1) * Spacing;
    }

    private static double Curve(double a, double b, double c, double d, double t) =>
        0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);

    public IReadOnlyList<CoursePoint> Samples => _samples;

    public CoursePoint At(double s)
    {
        double f = Math.Clamp(s / Spacing, 0, _samples.Count - 1);
        int i = Math.Min((int)f, Math.Max(0, _samples.Count - 2));
        if (_samples.Count < 2) return _samples[0];
        double t = f - i;
        var (a, b) = (_samples[i], _samples[i + 1]);
        return new CoursePoint(L(a.X, b.X), L(a.Y, b.Y), L(a.Z, b.Z), L(a.DirX, b.DirX), L(a.DirZ, b.DirZ), L(a.Slope, b.Slope), L(a.Bend, b.Bend));
        double L(double u, double v) => u + (v - u) * t;
    }

    /// <summary>The world position <paramref name="s"/> metres down and <paramref name="x"/> to the right of the middle, on the snow.</summary>
    public (double X, double Y, double Z) Place(double s, double x, double height = 0)
    {
        var c = At(s);
        return (c.X - c.DirZ * x, c.Y + Bank(x) + height, c.Z + c.DirX * x);
    }

    /// <summary>The run is a shallow trough: its sides rise towards the drifts along the edge.</summary>
    public double Bank(double x)
    {
        double t = Math.Abs(x) / HalfWidth;
        return t <= 0.55 ? 0 : 0.9 * (t - 0.55) * (t - 0.55) / (0.45 * 0.45) * Math.Min(1.4, t);
    }

    /// <summary>The nearest point of the run to a spot on the map: how far away it is and how far down the run.</summary>
    public (double Distance, double S) Nearest(double x, double z)
    {
        double best = double.MaxValue;
        int at = 0;
        for (int i = 0; i < _samples.Count; i += 3)
        {
            double dx = _samples[i].X - x, dz = _samples[i].Z - z, d = dx * dx + dz * dz;
            if (d < best) (best, at) = (d, i);
        }
        for (int i = Math.Max(0, at - 2); i <= Math.Min(_samples.Count - 1, at + 2); i++)
        {
            double dx = _samples[i].X - x, dz = _samples[i].Z - z, d = dx * dx + dz * dz;
            if (d < best) (best, at) = (d, i);
        }
        return (Math.Sqrt(best), at * Spacing);
    }
}
