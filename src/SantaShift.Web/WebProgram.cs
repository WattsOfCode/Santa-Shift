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

/// <summary>The browser's way in: main.js downloads the game's files, calls <see cref="Load"/> once and then <see cref="Frame"/> for every picture.</summary>
public static partial class WebProgram
{
    private static GameApp? _app;

    public static void Main() { } // main.js does the rest

    /// <summary>Unpacks the content (a zip of the Content folder) into the browser's memory and starts the game. Returns "" or what went wrong.</summary>
    [JSExport]
    internal static string Load(byte[] content, string[] args)
    {
        try
        {
            string root = Path.Combine(AppContext.BaseDirectory, "Content");
            using (var zip = new ZipArchive(new MemoryStream(content), ZipArchiveMode.Read))
                foreach (var entry in zip.Entries) // by hand: ExtractToDirectory also sets file dates, which the browser's file system can't
                {
                    string path = Path.Combine(root, entry.FullName);
                    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                    using var from = entry.Open();
                    using var to = File.Create(path);
                    from.CopyTo(to);
                }
            (BrowserPage.WantMouse, BrowserPage.Fullscreen) = (WantMouse, Fullscreen);
            BrowserPage.MouseMoved = () => new((float)MovedX(), (float)MovedY());
            _app = new GameApp(ContentLoader.LoadFromDirectory(Path.Combine(root, "data")), Program.ParseOptions(args));
            _app.Start(new BrowserStore());
            return "";
        }
        catch (Exception e) { return e.ToString(); }
    }

    [JSImport("wantMouse", "page")] private static partial void WantMouse(bool wanted);
    [JSImport("movedX", "page")] private static partial double MovedX();
    [JSImport("movedY", "page")] private static partial double MovedY();
    [JSImport("fullscreen", "page")] private static partial void Fullscreen(bool wanted);
    [JSExport] internal static void MouseTaken() => BrowserPage.MouseTaken = true;
    [JSExport] internal static void SaveNow() => _app?.SaveNow();
    [JSExport] internal static void LeftFullscreen() => BrowserPage.LeftFullscreen = true;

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
            // A first visit starts on Medium graphics: a browser has less to spare than the download.
            return _memory.Load<T>(name) ?? (typeof(T) == typeof(Core.Models.Settings) ? new Core.Models.Settings { Graphics = Core.Models.GraphicsQuality.Medium } as T : null);
        }
        catch (Exception e) when (e is JsonException or NotSupportedException) { return null; }
    }

    public bool Save<T>(string name, T value) where T : class =>
        Write(name, JsonSerializer.Serialize(value, JsonDefaults.Options)) || _memory.Save(name, value);

    [JSImport("load", "store")] private static partial string? Read(string name);
    [JSImport("save", "store")] private static partial bool Write(string name, string text);
}
