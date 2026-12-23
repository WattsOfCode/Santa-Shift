using SantaShift.Core.Models;

namespace SantaShift.Core.Rules;

/// <summary>
/// The flight with the team: the sleigh follows a line through the sky by itself, and the player leans it left, right, up and
/// down to gather the stars hung along the way. Nothing can go wrong up here.
/// </summary>
public sealed class SleighFlight
{
    public const double Step = 1.0 / 60, SideRoom = 7, UpRoom = 4.5, Reach = 2.4;

    /// <summary>The line, measured by distance over the ground (the sled run's maths, with no banks).</summary>
    public SledCourse Path { get; }
    public double S { get; private set; }
    public double X { get; private set; }
    public double H { get; private set; }
    public double SideSpeed { get; private set; }
    public double UpSpeed { get; private set; }
    public double Speed { get; private set; } = 3;
    public double Seconds { get; private set; }
    public bool Finished { get; private set; }

    /// <summary>The stars: metres along, to the right and above the line.</summary>
    public IReadOnlyList<(double S, double X, double H)> Stars { get; }
    public IReadOnlySet<int> Taken => _taken;
    private readonly HashSet<int> _taken = [];
    private readonly double _cruise;

    public SleighFlight(FlightData data)
    {
        Path = new SledCourse(new SledData { Points = data.Points, HalfWidth = 1000 });
        _cruise = data.Speed;
        double from = 75, to = Math.Max(from, Path.Length - 95);
        Stars = Enumerable.Range(0, data.Stars).Select(i =>
        {
            double t = data.Stars < 2 ? 0 : (double)i / (data.Stars - 1);
            // Weaving from side to side, now high, now low.
            return (from + (to - from) * t, 5.2 * Math.Sin(i * 0.72), 2.9 * Math.Sin(i * 0.47 + 0.6));
        }).ToList();
    }

    /// <summary>One star in three is a token, and catching nearly all of them is worth three more.</summary>
    public int Tokens => _taken.Count / 3 + (_taken.Count >= Stars.Count * 0.9 ? 3 : 0);

    /// <param name="side">-1 left to 1 right.</param>
    /// <param name="up">-1 down to 1 up.</param>
    /// <returns>True if a star was caught on this step.</returns>
    public bool Update(double side, double up)
    {
        if (Finished) return false;
        Seconds += Step;
        // Gathering speed down the lane, easing off for the landing.
        double wanted = S > Path.Length - 70 ? 7 : _cruise;
        Speed += Math.Clamp(wanted - Speed, -9 * Step, 6 * Step);
        S += Speed * Step;

        // On the ground there is nowhere to lean to.
        double height = Path.At(S).Y, free = Math.Clamp((height - 5) / 8, 0, 1);
        SideSpeed += (Math.Clamp(side, -1, 1) * 11 - SideSpeed) * 3.2 * Step;
        UpSpeed += (Math.Clamp(up, -1, 1) * 7.5 - UpSpeed) * 3.2 * Step;
        X = Math.Clamp(X + SideSpeed * Step, -SideRoom, SideRoom) * (free < 1 ? 1 - (1 - free) * 0.05 : 1);
        H = Math.Clamp(H + UpSpeed * Step, -UpRoom, UpRoom) * (free < 1 ? 1 - (1 - free) * 0.08 : 1);
        H = Math.Max(H, Math.Min(0, 0.9 - height)); // never lower than the runners on the snow

        bool caught = false;
        for (int i = 0; i < Stars.Count; i++)
        {
            var (s, x, h) = Stars[i];
            if (!_taken.Contains(i) && Math.Abs(s - S) < 1.5 && Math.Abs(x - X) < Reach && Math.Abs(h - H) < Reach) caught |= _taken.Add(i);
        }
        Finished = S >= Path.Length - 1.5;
        return caught;
    }
}
