namespace SantaShift.Core.Rules;

public enum CookiePhase { Cut, Bake, Ice, Done }

public enum CookieEvent { Cut, CleanCut, IntoOven, Baked, Burnt, Iced, WrongColour, CookieDone, Finished }

/// <summary>
/// Baking with Mrs Claus: a tray of five cookies in three short jobs. Cut: a cutter slides over the dough, press as it passes
/// each mark. Bake: watch the tray turn golden and take it out in time. Ice: each cookie's card shows a run of colours to pipe
/// on, on the part keys. Every cookie comes out edible; the better the work, the more stars.
/// </summary>
public sealed class CookieGame
{
    public const double Step = 1.0 / 60;
    public const int Cookies = 5, Colours = 4;

    /// <summary>The cutters, one for each cookie: star, tree, heart, bell, gingerbread elf.</summary>
    public static readonly string[] Shapes = ["star", "tree", "heart", "bell", "elf"];

    /// <summary>The golden part of the oven's dial.</summary>
    public const double GoldenFrom = 0.72, GoldenTo = 0.9;

    public CookiePhase Phase { get; private set; } = CookiePhase.Cut;
    public double Seconds { get; private set; }

    /// <summary>Which cookie is being cut or iced.</summary>
    public int Current { get; private set; }

    /// <summary>The order the cutters come in for this tray (indexes into <see cref="Shapes"/>).</summary>
    public IReadOnlyList<int> Order { get; }

    /// <summary>How well each cookie was cut and iced, 0 to 1.</summary>
    public double[] CutScore { get; } = new double[Cookies];
    public double[] IceScore { get; } = new double[Cookies];

    /// <summary>How far off each cookie was cut, -1 to 1 (it shows).</summary>
    public double[] CutOffset { get; } = new double[Cookies];

    /// <summary>The cutter's place along the dough, -1 to 1; the mark is in the middle.</summary>
    public double Cutter => Math.Sin(_sweep);

    /// <summary>How done the tray is: 0 raw, 1 burnt.</summary>
    public double Heat { get; private set; }
    public double BakeScore { get; private set; }

    /// <summary>The colours to pipe on each cookie (0 to 3), and how many are on the current one.</summary>
    public IReadOnlyList<IReadOnlyList<int>> Icing { get; }
    public int Piped { get; private set; }

    /// <summary>What has been piped on each cookie, right or wrong.</summary>
    public List<int>[] OnCookie { get; } = Enumerable.Range(0, Cookies).Select(_ => new List<int>()).ToArray();

    /// <summary>Time left to ice the current cookie, 1 to 0.</summary>
    public double IceTime => Phase == CookiePhase.Ice ? Math.Clamp(1 - _iceClock / _iceLimit, 0, 1) : 1;

    private readonly double _speed, _ovenSpeed, _iceLimit;
    private double _sweep, _iceClock, _pause;
    private int _wrong;

    /// <param name="level">0 for a first batch; each good one before makes the next a little livelier, up to 5.</param>
    public CookieGame(int seed, int level = 0)
    {
        level = Math.Clamp(level, 0, 5);
        var random = new Random(seed);
        Order = Enumerable.Range(0, Cookies).OrderBy(_ => random.Next()).ToList();
        _speed = 2.3 + 0.28 * level;
        _ovenSpeed = 0.15 + 0.022 * level;
        _iceLimit = 6.5 - 0.45 * level;
        _sweep = random.NextDouble() * 6;
        Icing = Enumerable.Range(0, Cookies).Select(i =>
        {
            var run = new List<int>();
            int n = 3 + (i + 1) / 2 + (level >= 3 ? 1 : 0);
            while (run.Count < n)
            {
                int next = random.Next(Colours);
                if (run.Count == 0 || next != run[^1]) run.Add(next); // never the same twice running: easier to read
            }
            return (IReadOnlyList<int>)run;
        }).ToList();
    }

    /// <param name="press">The use key.</param>
    /// <param name="colour">A part key (1 to 4) while icing, or 0.</param>
    public CookieEvent? Update(bool press, int colour)
    {
        if (Phase == CookiePhase.Done) return null;
        Seconds += Step;
        if (_pause > 0) { _pause -= Step; return null; }
        switch (Phase)
        {
            case CookiePhase.Cut:
                _sweep += _speed * Step;
                if (!press) return null;
                double off = Cutter;
                CutOffset[Current] = off;
                CutScore[Current] = Math.Clamp(1.12 - Math.Abs(off) * 1.25, 0.1, 1);
                bool clean = Math.Abs(off) < 0.16;
                _pause = 0.35;
                if (++Current < Cookies) return clean ? CookieEvent.CleanCut : CookieEvent.Cut;
                Current = 0;
                Phase = CookiePhase.Bake;
                _pause = 0.8;
                return CookieEvent.IntoOven;

            case CookiePhase.Bake:
                Heat += _ovenSpeed * (0.75 + 0.8 * Heat) * Step; // slowly at first, then all at once
                bool burnt = Heat >= 1;
                if (!press && !burnt) return null;
                if (press && !burnt && Heat < 0.3) return null; // still raw: the door stays shut
                Heat = Math.Min(Heat, 1);
                BakeScore = burnt ? 0.15 : Heat is >= GoldenFrom and <= GoldenTo ? 1
                    : Heat < GoldenFrom ? Math.Clamp(1 - (GoldenFrom - Heat) * 2, 0.2, 1) : Math.Clamp(1 - (Heat - GoldenTo) * 6, 0.25, 1);
                Phase = CookiePhase.Ice;
                _pause = 0.9;
                return burnt ? CookieEvent.Burnt : CookieEvent.Baked;

            case CookiePhase.Ice:
                _iceClock += Step;
                bool late = _iceClock >= _iceLimit;
                if (colour is >= 1 and <= Colours)
                {
                    bool right = Icing[Current][Piped] == colour - 1;
                    OnCookie[Current].Add(colour - 1);
                    Piped++;
                    if (!right) _wrong++;
                    if (Piped < Icing[Current].Count) return right ? CookieEvent.Iced : CookieEvent.WrongColour;
                }
                else if (!late) return null;
                int wanted = Icing[Current].Count;
                IceScore[Current] = Math.Clamp((double)(Piped - _wrong) / wanted, 0, 1);
                (Piped, _wrong, _iceClock, _pause) = (0, 0, 0, 0.45);
                if (++Current < Cookies) return CookieEvent.CookieDone;
                Current = Cookies - 1;
                Phase = CookiePhase.Done;
                return CookieEvent.Finished;
        }
        return null;
    }

    /// <summary>0 to 100: a third for cutting, a third for baking, a third for icing.</summary>
    public int Score => (int)Math.Round(100 * (CutScore.Average() + BakeScore + IceScore.Average()) / 3);
    public int Stars => Score >= 88 ? 3 : Score >= 65 ? 2 : 1;
    public int Tokens => Stars switch { 3 => 6, 2 => 3, _ => 1 };
}
