using System.Diagnostics;

namespace SantaShift.Game.App;

/// <summary>
/// Debug builds only (--profile): times named sections of each frame on the CPU and prints the averages every
/// two seconds. Costs nothing when off.
/// </summary>
public static class FrameProfiler
{
    public static bool Enabled;

    /// <summary>--profile-capped: keep the player's frame rate setting, to check the frame pacing it gives.</summary>
    public static bool KeepFrameRate;

    /// <summary>True when the frame rate cap should be lifted (plain --profile shows the real cost of a frame).</summary>
    public static bool Uncapped => Enabled && !KeepFrameRate;

    private static double _worstFrame, _lastFrameStamp;
    private static string _where = "";
    private static TimeSpan _paused, _compiled;
    private static readonly Dictionary<string, double> ThisFrame = new();

    private static readonly Dictionary<string, (double Total, int Count)> Sections = new();
    private static readonly Stopwatch Clock = Stopwatch.StartNew();
    private static double _lastReport;
    private static int _frames;
    private static long _allocatedAtReport = GC.GetAllocatedBytesForCurrentThread();
    private static int _gen0AtReport = GC.CollectionCount(0);

    public readonly struct Scope(string name, long start) : IDisposable
    {
        public void Dispose()
        {
            if (name == null) return;
            double ms = (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
            ThisFrame[name] = ThisFrame.GetValueOrDefault(name) + ms;
            Sections[name] = Sections.TryGetValue(name, out var s) ? (s.Total + ms, s.Count + 1) : (ms, 1);
        }
    }

    public static Scope Time(string name) => Enabled ? new Scope(name, Stopwatch.GetTimestamp()) : default;

    /// <param name="where">The screen it was drawn for, to name in the report of a slow frame.</param>
    public static void EndFrame(string where)
    {
        if (!Enabled) return;
        _frames++;
        double now = Clock.Elapsed.TotalSeconds;
        if (_lastFrameStamp > 0 && now - _lastFrameStamp > 0.012)
            Console.WriteLine($"[slow] {(now - _lastFrameStamp) * 1000:F0} ms on {where}{(where != _where ? $", just come from {_where}" : "")}: "
                + $"GC {(GC.GetTotalPauseDuration() - _paused).TotalMilliseconds:F0}, compiling {(System.Runtime.JitInfo.GetCompilationTime() - _compiled).TotalMilliseconds:F0}, "
                + string.Join(", ", ThisFrame.Where(s => s.Value > 3).OrderByDescending(s => s.Value).Take(4).Select(s => $"{s.Key} {s.Value:F0}")));
        ThisFrame.Clear();
        (_where, _paused, _compiled) = (where, GC.GetTotalPauseDuration(), System.Runtime.JitInfo.GetCompilationTime());
        if (_lastFrameStamp > 0) _worstFrame = Math.Max(_worstFrame, now - _lastFrameStamp);
        _lastFrameStamp = now;
        if (now - _lastReport < 2) return;
        double span = now - _lastReport;
        long allocated = GC.GetAllocatedBytesForCurrentThread();
        int gen0 = GC.CollectionCount(0);
        Console.WriteLine($"[profile] {_frames / span:F0} fps, {span * 1000 / _frames:F2} ms/frame (worst {_worstFrame * 1000:F1} ms), " +
            $"{(allocated - _allocatedAtReport) / 1024.0 / _frames:F1} KB allocated/frame, {gen0 - _gen0AtReport} gen0 GCs");
        _worstFrame = 0;
        (_allocatedAtReport, _gen0AtReport) = (allocated, gen0);
        foreach (var (name, (total, _)) in Sections.OrderByDescending(s => s.Value.Total))
            Console.WriteLine($"[profile]   {name,-18} {total / _frames:F3} ms");
        Sections.Clear();
        _frames = 0;
        _lastReport = now;
    }
}
