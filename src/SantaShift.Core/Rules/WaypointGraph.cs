using SantaShift.Core.Content;
using SantaShift.Core.Models;

namespace SantaShift.Core.Rules;

/// <summary>
/// The helpers' map: a fixed graph of floor spots along the workshop's aisles (waypoints.json). Every shortest route is
/// worked out once when it is built, so finding one during a shift is a handful of table lookups: no grid searches.
/// </summary>
public sealed class WaypointGraph
{
    private readonly GameContent _content;
    private readonly Point2[] _nodes;
    private readonly int[,] _next; // the first hop from i towards j, or -1
    private readonly double[,] _cost;

    public IReadOnlyList<Point2> Nodes => _nodes;

    /// <summary>The links as pairs of node indexes (for checks).</summary>
    public IReadOnlyList<(int A, int B)> Links { get; }

    public WaypointGraph(GameContent content)
    {
        _content = content;
        var points = content.Waypoints;
        int n = points.Count;
        _nodes = points.Select(w => content.Tuning.MetresToPixels(w.X, w.Z)).ToArray();
        _next = new int[n, n];
        _cost = new double[n, n];
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
                (_next[i, j], _cost[i, j]) = i == j ? (i, 0) : (-1, double.PositiveInfinity);

        var index = points.Select((w, i) => (w.Id, i)).ToDictionary(p => p.Id, p => p.i);
        var links = new List<(int, int)>();
        for (int i = 0; i < n; i++)
            foreach (var id in points[i].Links)
            {
                if (!index.TryGetValue(id, out int j) || i == j) continue;
                double d = _nodes[i].DistanceTo(_nodes[j]);
                (_cost[i, j], _cost[j, i]) = (d, d); // links work both ways, whichever end names the other
                (_next[i, j], _next[j, i]) = (j, i);
                if (!links.Contains((j, i)) && !links.Contains((i, j))) links.Add((i, j));
            }
        Links = links;

        for (int k = 0; k < n; k++) // Floyd-Warshall
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                    if (_cost[i, k] + _cost[k, j] < _cost[i, j] - 1e-9)
                    {
                        _cost[i, j] = _cost[i, k] + _cost[k, j];
                        _next[i, j] = _next[i, k];
                    }
    }

    /// <summary>
    /// The way from one point to another: straight there when nothing is in the way, otherwise along the graph. The start
    /// is left out; the destination is always the last point.
    /// </summary>
    public List<Point2> Route(Point2 from, Point2 to)
    {
        if (_nodes.Length == 0 || Clear(from, to)) return [to];
        // The cheapest way on and off the graph, preferring spots that can be walked to in a straight line.
        int start = -1, end = -1;
        double best = double.PositiveInfinity;
        for (int i = 0; i < _nodes.Length; i++)
        {
            double on = from.DistanceTo(_nodes[i]) + (Clear(from, _nodes[i]) ? 0 : BlockedPenalty);
            for (int j = 0; j < _nodes.Length; j++)
            {
                double total = on + _cost[i, j] + _nodes[j].DistanceTo(to) + (Clear(_nodes[j], to) ? 0 : BlockedPenalty);
                if (total < best) (best, start, end) = (total, i, j);
            }
        }
        if (start < 0) return [to];
        var route = new List<Point2> { _nodes[start] };
        for (int at = start; at != end;)
        {
            at = _next[at, end];
            if (at < 0) return [to];
            route.Add(_nodes[at]);
        }
        route.Add(to);
        return route;
    }

    private const double BlockedPenalty = 5000;

    /// <summary>Half a helper's width: narrower than the player, so crews slip past each other in the aisles.</summary>
    public const double HelperHalfWidth = 9;

    /// <summary>True if a helper can walk the straight line between two points.</summary>
    public bool Clear(Point2 a, Point2 b)
    {
        int steps = Math.Max(1, (int)(a.DistanceTo(b) / 6));
        for (int k = 0; k <= steps; k++)
        {
            double t = (double)k / steps;
            if (Blocked(new Point2(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t))) return false;
        }
        return true;
    }

    /// <summary>True where a helper would stand inside furniture or a wall.</summary>
    public bool Blocked(Point2 p)
    {
        var box = new Box2(p.X, p.Y, HelperHalfWidth * 2, HelperHalfWidth * 2);
        var f = _content.Floor;
        if (box.Left < f.Left || box.Right > f.Right || box.Top < f.Top || box.Bottom > f.Bottom) return true;
        foreach (var c in _content.Colliders) if (box.Overlaps(c)) return true;
        foreach (var s in _content.Stations) if (box.Overlaps(s.Body)) return true;
        return false;
    }
}
