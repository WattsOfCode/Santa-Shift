using System.Numerics;

namespace SantaShift.Core.Rules;

/// <summary>What fingers do on a screen of the game, on a phone or tablet.</summary>
public enum TouchScene
{
    /// <summary>A tap is a click: menus, panels, and questions with buttons.</summary>
    Tap,

    /// <summary>Walking about: a thumb stick on one side, a drag anywhere else turns the view, and a use button.</summary>
    Walk,

    /// <summary>At a station: a button for each part, or a tap on the work itself, and a button to stop.</summary>
    Work,

    /// <summary>On the sled: the stick steers, tucks and brakes; one button drifts, one spins.</summary>
    Sled,

    /// <summary>The snowball range: a drag aims, and the snowball flies when the throw button is let go.</summary>
    Range,

    /// <summary>In the sleigh: just the stick.</summary>
    Fly,

    /// <summary>Cookies, cutting and baking: a tap anywhere counts, since it is all in the timing.</summary>
    Bake,

    /// <summary>Cookies, icing: a button for each colour.</summary>
    Ice,
}

/// <summary>The buttons on the glass. Part1 + (n - 1) is part n, as with the keys.</summary>
public enum TouchButton { Use, Drift, Throw, Stop, Pause, Part1, Part2, Part3, Part4 }

/// <summary>What a screen wants on the glass now.</summary>
/// <param name="Lit">The main button would do something now, so it lights up.</param>
/// <param name="Word">What the main button says ("USE").</param>
/// <param name="Parts">What the part buttons say, part 1 first; an empty name has no button.</param>
/// <param name="Runs">Pushing the stick past its ring runs here, so the ring shows it.</param>
public readonly record struct TouchPlan(TouchScene Scene, bool Lit = false, string Word = "USE", IReadOnlyList<string>? Parts = null, bool Runs = false);

/// <summary>
/// The glass in the interface's own coordinates (the picture is 960 x 540; a phone's screen is usually wider): its edges inside any notch
/// and rounded corners, and how many of those coordinates one point is. A point is the same size on every phone, about a sixth of a
/// millimetre, so buttons made of points suit a thumb on any of them.
/// </summary>
public readonly record struct TouchGlass(float Left, float Top, float Right, float Bottom, float Point, bool LeftHanded = false);

/// <summary>A button's place: a circle, or a pill when <paramref name="Wide"/> stretches it that far to both sides.</summary>
/// <param name="Shown">False for a place that is something else on screen (the clock pauses, the prompt does what it says).</param>
public readonly record struct TouchSpot(TouchButton Button, float X, float Y, float R, float Wide = 0, bool Shown = true)
{
    /// <summary>How far outside the button a point is (below 0: inside).</summary>
    public float Outside(Vector2 p)
    {
        float dx = Math.Max(0, Math.Abs(p.X - X) - Wide), dy = p.Y - Y;
        return MathF.Sqrt(dx * dx + dy * dy) - R;
    }
}

/// <summary>Where the stick and the buttons go, for any size of phone or tablet.</summary>
public static class TouchLayout
{
    // Sizes in points.
    private const float Edge = 16, StickSize = 52, MainSize = 40, SecondSize = 34, PartSize = 36, StopSize = 27, Gap = 11;

    /// <summary>Everything stays above the band along the bottom of the picture, and the stop button below the strip along the top.</summary>
    public const float Floor = 478, Ceiling = 120;

    /// <summary>The top left corner of the picture pauses: each screen draws its clock (or a pause sign) there.</summary>
    public static readonly TouchSpot Corner = new(TouchButton.Pause, 84, 40, 46, 44, Shown: false);

    /// <summary>The prompt at the bottom can be tapped too: it says what the use button does.</summary>
    private static readonly TouchSpot PromptBar = new(TouchButton.Use, 480, 513, 26, 170, Shown: false);

    public static float StickRadius(TouchGlass g) => Math.Min(StickSize * g.Point, 96);

    /// <summary>Where the stick rests until a thumb lands (it then moves under the thumb).</summary>
    public static Vector2 StickHome(TouchGlass g)
    {
        float r = StickRadius(g);
        return Place(g, g.Left + Edge * g.Point + r, Floor - r);
    }

    /// <summary>Whether a finger landing here takes the stick: the near side of the screen, below the strip along the top.</summary>
    public static bool OnStickSide(TouchGlass g, Vector2 p)
    {
        float along = (p.X - g.Left) / Math.Max(1, g.Right - g.Left);
        return (g.LeftHanded ? 1 - along : along) < 0.42f && p.Y > Ceiling - 20;
    }

    public static bool HasStick(TouchScene scene) => scene is TouchScene.Walk or TouchScene.Sled or TouchScene.Fly;

    public static List<TouchSpot> Buttons(TouchPlan plan, TouchGlass g)
    {
        var spots = new List<TouchSpot>();
        if (plan.Scene != TouchScene.Tap) spots.Add(Corner);
        float edge = Edge * g.Point, main = Math.Min(MainSize * g.Point, 74), second = Math.Min(SecondSize * g.Point, 62);
        void Add(TouchButton button, float x, float y, float r) { var at = Place(g, x, y); spots.Add(new TouchSpot(button, at.X, at.Y, r)); }
        void Main(TouchButton button) => Add(button, g.Right - edge - main, Floor - main, main);

        switch (plan.Scene)
        {
            case TouchScene.Walk:
                spots.Add(PromptBar);
                Main(TouchButton.Use);
                break;
            case TouchScene.Bake:
                Main(TouchButton.Use);
                break;
            case TouchScene.Sled:
                Main(TouchButton.Use);
                Add(TouchButton.Drift, g.Right - edge - main * 2 - Gap * g.Point - second, Floor - second, second);
                break;
            case TouchScene.Range:
                Main(TouchButton.Throw);
                break;
            case TouchScene.Work or TouchScene.Ice:
                // Two for each thumb: 1 and 2 on the left, 3 and 4 on the right. The lower place comes first when a side has only one.
                float r = Math.Min(PartSize * g.Point, 56), stop = Math.Min(StopSize * g.Point, 40);
                for (int side = 0; side < 2; side++)
                {
                    var mine = Enumerable.Range(side * 2, 2).Where(i => i < (plan.Parts?.Count ?? 0) && plan.Parts![i].Length > 0).ToList();
                    for (int k = 0; k < mine.Count; k++)
                        spots.Add(new TouchSpot(TouchButton.Part1 + mine[k], side == 0 ? g.Left + edge + r : g.Right - edge - r,
                            Floor - r - (mine.Count - 1 - k) * (2 * r + Gap * g.Point), r));
                }
                if (plan.Scene == TouchScene.Work) spots.Add(new TouchSpot(TouchButton.Stop, g.Left + edge + stop, Ceiling + stop, stop));
                break;
        }
        return spots;
    }

    /// <summary>For the left-handed the stick and the buttons change sides.</summary>
    private static Vector2 Place(TouchGlass g, float x, float y) => new(g.LeftHanded ? g.Left + g.Right - x : x, y);
}

/// <summary>
/// Makes sense of the fingers on a phone's screen: which one holds the stick, which one turns the view, which are on buttons. A finger keeps
/// the job it landed on until it is lifted, so thumbs never get in each other's way.
/// </summary>
public sealed class TouchPad
{
    private enum Job { None, Stick, Look, Button, Pointer }

    private sealed class Finger
    {
        public Job Job;
        public TouchButton Button;
        public Vector2 At;
    }

    // The stick: how far (in its own radius) before it does anything, where it is all the way over, and where it starts and stops running.
    private const float DeadZone = 0.14f, FullAt = 0.66f, RunFrom = 1.12f, RunUntil = 0.9f, LongestReach = 1.5f;

    /// <summary>A thumb is never quite still: smaller changes than this leave the stick where it was, so the elf walks straight.</summary>
    private const float Steady = 0.05f;

    /// <summary>A tap this close to a button, in points, still counts.</summary>
    private const float Forgiveness = 9;

    /// <summary>
    /// The parts come up where the use button was, so for this many seconds they take no taps: a second tap on "use" would hammer on whatever is
    /// under it.
    /// </summary>
    private const float PartsWait = 0.3f;
    private float _sceneAge = PartsWait;

    private readonly Dictionary<long, Finger> _fingers = new();
    private readonly Queue<TouchButton> _presses = new();
    private List<TouchSpot> _spots = [];
    private Vector2 _base, _pull;
    private bool _tapped;

    public TouchPlan Plan { get; private set; }
    public TouchGlass Glass { get; private set; } = new(0, 0, 960, 540, 1);
    public IReadOnlyList<TouchSpot> Spots => _spots;

    /// <summary>What the screen wants on the glass this frame.</summary>
    public void Show(TouchPlan plan, TouchGlass glass)
    {
        if (plan.Scene != Plan.Scene)
        {
            _presses.Clear();
            _sceneAge = 0;
        }
        if (plan.Scene != Plan.Scene || glass != Glass || !Same(plan.Parts, Plan.Parts)) _spots = TouchLayout.Buttons(plan, glass);
        (Plan, Glass) = (plan, glass);
        if (!TouchLayout.HasStick(plan.Scene)) _pull = Vector2.Zero;
    }

    private static bool Same(IReadOnlyList<string>? a, IReadOnlyList<string>? b) => ReferenceEquals(a, b) || (a != null && b != null && a.SequenceEqual(b));

    /// <summary>Call before passing on a frame's fingers.</summary>
    /// <param name="seconds">How long the last frame lasted.</param>
    public void BeginFrame(float seconds = 1 / 60f)
    {
        (Look, _tapped) = (Vector2.Zero, false);
        _sceneAge += seconds;
    }

    public void Down(long id, Vector2 at)
    {
        var finger = new Finger { At = at };
        _fingers[id] = finger;
        if (Plan.Scene == TouchScene.Tap) { Point(finger); return; }
        if (SpotAt(at) is { } spot)
        {
            if (spot.Button < TouchButton.Part1 || _sceneAge >= PartsWait) Press(finger, spot.Button);
            return;
        }
        if (TouchLayout.HasStick(Plan.Scene) && !_fingers.Values.Any(f => f.Job == Job.Stick) && (Plan.Scene == TouchScene.Fly || TouchLayout.OnStickSide(Glass, at)))
        {
            (finger.Job, _base, _pull) = (Job.Stick, at, Vector2.Zero); // wherever the thumb lands is the middle
        }
        else if (Plan.Scene is TouchScene.Walk or TouchScene.Range) finger.Job = Job.Look;
        else if (Plan.Scene == TouchScene.Bake) Press(finger, TouchButton.Use);
        else if (Plan.Scene is TouchScene.Work) Point(finger);
    }

    public void Move(long id, Vector2 at)
    {
        if (!_fingers.TryGetValue(id, out var finger)) return;
        var step = at - finger.At;
        finger.At = at;
        switch (finger.Job)
        {
            case Job.Stick: Pull(at); break;
            case Job.Look: Look += step / Glass.Point; break;
            case Job.Button when finger.Button == TouchButton.Throw: Look += step / Glass.Point; break; // the same thumb can aim and throw
            case Job.Pointer: Pointer = at; break;
        }
    }

    public void Up(long id)
    {
        if (!_fingers.Remove(id, out var finger)) return;
        if (finger.Job == Job.Stick) _pull = Vector2.Zero;
    }

    /// <summary>Every finger is gone (the player went to another app).</summary>
    public void LiftAll()
    {
        _fingers.Clear();
        _presses.Clear();
        _pull = Look = Vector2.Zero;
        _tapped = false;
    }

    private void Point(Finger finger) => (finger.Job, Pointer, _tapped) = (Job.Pointer, finger.At, true);

    private void Press(Finger finger, TouchButton button)
    {
        (finger.Job, finger.Button) = (Job.Button, button);
        _presses.Enqueue(button);
    }

    private TouchSpot? SpotAt(Vector2 at)
    {
        TouchSpot? best = null;
        float nearest = Forgiveness * Glass.Point;
        foreach (var spot in _spots)
            if (spot.Outside(at) is var d && d < nearest) (best, nearest) = (spot, d);
        return best;
    }

    private void Pull(Vector2 at)
    {
        // Pulled a long way past its edge the stick comes along, so turning round is always a short move.
        float reach = TouchLayout.StickRadius(Glass) * LongestReach;
        var pull = at - _base;
        if (pull.Length() > reach)
        {
            _base = at - Vector2.Normalize(pull) * reach;
            pull = at - _base;
        }
        pull /= TouchLayout.StickRadius(Glass);
        if (Vector2.Distance(pull, _pull) >= Steady || pull.Length() < DeadZone) _pull = pull;
        float far = _pull.Length();
        Running = far > RunFrom || (Running && far > RunUntil);
    }

    // ================================================================ what the fingers say

    /// <summary>The stick, length 0 to 1: right is +X, towards the player +Y.</summary>
    public Vector2 Stick
    {
        get
        {
            float far = _pull.Length();
            return far < DeadZone ? Vector2.Zero : _pull / far * Math.Min(1, (far - DeadZone) / (FullAt - DeadZone));
        }
    }

    private bool _running;

    /// <summary>The stick is pushed out past its ring.</summary>
    public bool Running { get => _running && Stick != Vector2.Zero; private set => _running = value; }

    /// <summary>Where to draw the stick: its ring and its knob.</summary>
    public (Vector2 Ring, Vector2 Knob, bool Held) StickAt
    {
        get
        {
            bool held = _fingers.Values.Any(f => f.Job == Job.Stick);
            var ring = held ? _base : TouchLayout.StickHome(Glass);
            var knob = _pull.Length() > 1 ? Vector2.Normalize(_pull) : _pull;
            return (ring, ring + knob * TouchLayout.StickRadius(Glass), held);
        }
    }

    /// <summary>How far the view was dragged this frame, in points.</summary>
    public Vector2 Look { get; private set; }

    public bool IsDown(TouchButton button) => _fingers.Values.Any(f => f.Job == Job.Button && f.Button == button);

    /// <summary>The buttons pressed since the last call, in order.</summary>
    public bool TakePress(out TouchButton button) => _presses.TryDequeue(out button);

    /// <summary>Where the last tap was, for menus and for work that is tapped itself.</summary>
    public Vector2 Pointer { get; private set; }

    /// <summary>A finger came down on something to be clicked this frame.</summary>
    public bool Tapped => _tapped;

    /// <summary>That finger is still down (dragging a slider).</summary>
    public bool Pointing => _fingers.Values.Any(f => f.Job == Job.Pointer);
}
