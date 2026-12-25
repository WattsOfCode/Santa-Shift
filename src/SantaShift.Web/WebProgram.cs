using System.Globalization;
using System.IO.Compression;
using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using System.Text.Json;
using SantaShift.Core.Content;
using SantaShift.Core.Persistence;
using SantaShift.Game;
using SantaShift.Game.App;

[assembly: SupportedOSPlatform("browser")]

namespace SantaShift.Web;

/// <summary>
/// The browser's way in: main.js downloads the game's files, calls <see cref="Load"/> once, <see cref="LoadMore"/> until it is done, and then
/// <see cref="Frame"/> for every picture.
/// </summary>
public static partial class WebProgram
{
    private static GameApp? _app;

    public static void Main() { } // main.js does the rest

    private static IEnumerator<double>? _loading;

    /// <summary>Gets ready to load the game from its content, a zip of the Content folder.</summary>
    /// <param name="phone">The page is on a phone or tablet: played with fingers, on a small screen, with less to spare.</param>
    [JSExport]
    internal static void Load(byte[] content, string[] args, bool phone, bool canFill)
    {
        (BrowserPage.Phone, BrowserPage.CanFillScreen) = (phone, canFill);
        (BrowserPage.WantMouse, BrowserPage.Fullscreen) = (WantMouse, Fullscreen);
        BrowserPage.MouseMoved = () => new((float)MovedX(), (float)MovedY());
        _loading = Loading(content, args).GetEnumerator();
    }

    /// <summary>
    /// The next step of loading: it takes a phone ten seconds or more, so the page shows how far it has got in between. Returns how much is done
    /// ("0.4"), "done", or what went wrong.
    /// </summary>
    [JSExport]
    internal static string LoadMore()
    {
        try
        {
            if (_loading!.MoveNext()) return _loading.Current.ToString(CultureInfo.InvariantCulture);
            _loading = null;
            return "done";
        }
        catch (Exception e) { return e.ToString(); }
    }

    private static IEnumerable<double> Loading(byte[] content, string[] args)
    {
        string root = Path.Combine(AppContext.BaseDirectory, "Content");
        using (var zip = new ZipArchive(new MemoryStream(content), ZipArchiveMode.Read))
            for (int i = 0; i < zip.Entries.Count; i++) // by hand: ExtractToDirectory also sets file dates, which the browser's file system can't
            {
                Unpack(zip.Entries[i], root);
                if (i % 60 == 59) yield return 0.15 * i / zip.Entries.Count;
            }
        yield return 0.15;
        var data = ContentLoader.LoadFromDirectory(Path.Combine(root, "data"));
        yield return 0.35;
        _app = new GameApp(data, Program.ParseOptions(args));
        foreach (double part in _app.Starting(new BrowserStore())) yield return 0.35 + part * 0.65;
        // The models are in the game's own memory (and the graphics card's) by now: their files would only take up as much again, and an iPhone
        // gives a page little. The sounds stay, since the music is read as it plays.
        Directory.Delete(Path.Combine(root, "models"), recursive: true);
    }

    private static void Unpack(ZipArchiveEntry entry, string root)
    {
        string path = Path.Combine(root, entry.FullName);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var from = entry.Open();
        using var to = File.Create(path);
        from.CopyTo(to);
    }

    [JSImport("wantMouse", "page")] private static partial void WantMouse(bool wanted);
    [JSImport("movedX", "page")] private static partial double MovedX();
    [JSImport("movedY", "page")] private static partial double MovedY();
    [JSImport("fullscreen", "page")] private static partial void Fullscreen(bool wanted);
    [JSExport] internal static void MouseTaken() => BrowserPage.MouseTaken = true;
    [JSExport] internal static void SaveNow() => _app?.SaveNow();
    [JSExport] internal static void FullscreenIs(bool on) => BrowserPage.FullscreenNow = on;
    [JSExport] internal static void WentAway() => BrowserPage.WentAway = true;

    /// <summary>The canvas's size, how many of its pixels one point is, and how much of each edge a notch or a rounded corner takes up.</summary>
    [JSExport]
    internal static void Fit(int width, int height, double point, double left, double top, double right, double bottom) =>
        BrowserPage.Screen = new(width, height, (float)point, (float)left, (float)top, (float)right, (float)bottom);

    /// <summary>A finger came down (0), moved (1) or left (2), at a place in the canvas's own pixels.</summary>
    [JSExport]
    internal static void Finger(int move, double id, double x, double y) =>
        BrowserPage.Fingers.Enqueue(new((BrowserPage.FingerMove)move, (long)id, new((float)x, (float)y)));

    /// <summary>One turn of the game. Returns "" while all is well.</summary>
    [JSExport]
    internal static string Frame()
    {
        try { return _app!.Frame() ? "" : "done"; }
        catch (Exception e) { return e.ToString(); }
    }
}

/// <summary>Keeps saves in the browser (localStorage). When the browser won't allow it, they last until the page is closed.</summary>
public sealed partial class BrowserStore : ISaveStore
{
    private readonly MemoryStore _memory = new();

    public T? Load<T>(string name) where T : class
    {
        try
        {
            if (Read(name) is { Length: > 0 } text) return JsonSerializer.Deserialize<T>(text, JsonDefaults.Options);
            // A first visit starts on Medium graphics: a browser has less to spare than the download, and a phone less still.
            return _memory.Load<T>(name) ?? (typeof(T) != typeof(Core.Models.Settings) ? null
                : (BrowserPage.Phone ? Core.Models.Settings.ForPhone() : new Core.Models.Settings { Graphics = Core.Models.GraphicsQuality.Medium }) as T);
        }
        catch (Exception e) when (e is JsonException or NotSupportedException) { return null; }
    }

    public bool Save<T>(string name, T value) where T : class =>
        Write(name, JsonSerializer.Serialize(value, JsonDefaults.Options)) || _memory.Save(name, value);

    [JSImport("load", "store")] private static partial string? Read(string name);
    [JSImport("save", "store")] private static partial bool Write(string name, string text);
}
