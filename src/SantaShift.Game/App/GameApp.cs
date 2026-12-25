using SantaShift.Core.Models;
using System.Numerics;
using Raylib_cs;
using SantaShift.Core.Content;
using SantaShift.Core.Persistence;
using SantaShift.Core.Rules;
using SantaShift.Game.Controllers;
using SantaShift.Game.Services;
using SantaShift.Game.Views;
using SantaShift.Game.Views.UI;
using SantaShift.Game.Views.World;

namespace SantaShift.Game.App;

/// <summary>Options for automated checks (debug builds only).</summary>
public sealed class LaunchOptions
{
    public string? ScreenshotPath { get; init; }
    public int ScreenshotFrame { get; init; } = 90;
    public bool StartInWorkshop { get; init; }

    /// <summary>Start on a new run's naughty and nice list.</summary>
    public bool StartOnList { get; init; }

    /// <summary>Start on the perk pick after a round passed well over quota (debug).</summary>
    public bool StartOnPerks { get; init; }

    /// <summary>Start outside on a break (debug): "yard", "tavern", "sled", "range", "advent" or "shop".</summary>
    public string? StartOutside { get; init; }

    /// <summary>Let a bot press things at random with this seed (debug), and stop after this many frames.</summary>
    public int? BotSeed { get; init; }
    public int BotFrames { get; init; } = 20000;

    /// <summary>Keep saves in this folder instead of the player's (debug).</summary>
    public string? SaveFolder { get; init; }
}

/// <summary>
/// Opens the window and runs the main loop: a fixed 60 Hz simulation, drawn at the player's frame rate (120 by default,
/// with motion smoothed between steps, see <see cref="FrameClock"/>). The 3D scene is drawn at the window's resolution
/// times the resolution setting, then scaled to the window, with sharp UI on top.
/// </summary>
public sealed class GameApp(GameContent content, LaunchOptions options)
{
    private const double StepSeconds = 1.0 / 60.0;
    private const double MaxCatchUpSeconds = 0.25; // after a long stall, don't burn the player's time

    /// <summary>
    /// The 3D picture's size: the game area of the window (16:9) times the player's resolution setting, within limits.
    /// With render.json > followWindow off, the fixed internalWidth x internalHeight instead (for very weak devices).
    /// </summary>
    /// <param name="across">How much wider than 16:9 the picture is (1 = not at all), where it fills a phone's long screen.</param>
    private static (int W, int H) TargetSize(RenderSettings render, Core.Models.Settings settings, float across)
    {
        if (!render.FollowWindow) return (render.InternalWidth, render.InternalHeight);
        int sw = Raylib.GetScreenWidth(), sh = Raylib.GetScreenHeight();
        if (sw <= 0 || sh <= 0) return (render.InternalWidth, render.InternalHeight); // minimised
        float scale = MathF.Min(sw / UiCanvas.Width, sh / UiCanvas.Height) * settings.RenderScale;
        int w = Math.Clamp((int)(UiCanvas.Width * scale), 480, render.MaxRenderWidth);
        return ((int)(w * across), w * 9 / 16);
    }

    /// <summary>
    /// Settings > Display > Frame rate: a cap (see <see cref="FramePacer"/>), vertical sync with the display, or flat out.
    /// Profiling runs flat out, to show the real cost of a frame (unless --profile-capped). Returns the cap to pace to.
    /// </summary>
    private static int ApplyFrameRate(int rate)
    {
        if (OperatingSystem.IsBrowser()) return 0; // it draws when the browser asks
        bool vsync = rate == Core.Models.Settings.MatchDisplay && !FrameProfiler.Uncapped;
        if (vsync) Raylib.SetWindowState(ConfigFlags.VSyncHint);
        else Raylib.ClearWindowState(ConfigFlags.VSyncHint);
        Raylib.SetTargetFPS(0); // the pacer holds the cap; Raylib's own limiter oversleeps
        if (FrameProfiler.Uncapped) return 0;
        // VSync does the waiting, if the driver allows it: see the check in Run. The cap just above it is for the moments until then.
        if (vsync) return Raylib.GetMonitorRefreshRate(Raylib.GetCurrentMonitor()) is > 0 and var hz ? (int)Math.Ceiling(hz * 1.03) : 0;
        return Math.Max(0, rate);
    }

    /// <summary>Settings > Display > Fullscreen (or Alt+Enter, F11): a borderless window over the whole screen.</summary>
    private static bool ApplyFullscreen(bool wanted)
    {
        if (BrowserPage.Fullscreen != null) { BrowserPage.Fullscreen(wanted); return wanted; }
        if (DebugPhoto == null && Raylib.IsWindowState(ConfigFlags.BorderlessWindowMode) != wanted) Raylib.ToggleBorderlessWindowed();
        return wanted;
    }

    private static IScreen DebugPerkPick(GameServices services, Core.Models.GameMode mode)
    {
        var run = WorkshopController.NewRunProgress(services, mode);
        int quota = services.Content.Tuning.QuotaFor(mode, 1);
        run.CompleteRound(new Core.Models.RunState { Delivered = quota + 3, Score = 1500 }, quota);
        run.AddPerk(services.Content.Perks[0]);
        return new PerkPickController(services, run);
    }

    /// <summary>Debug builds (--photo x,y,z,atX,atY,atZ,fov): a still camera, no interface and a full HD picture, for showing the game off. --photo 0 keeps the game's own camera and interface.</summary>
    public static float[]? DebugPhoto;

    // What one frame hands to the next (the browser calls Frame itself, so nothing can live in a loop).
    private RenderSettings render = null!;
    private AssetLibrary assets = null!;
    private Lighting lighting = null!;
    private IAudioService audio = null!;
    private IInputService input = null!;
    private GameServices services = null!;
    private BackgroundStore? writer;
    private RenderTexture2D target;
    private Font font;
    private double accumulator, countedFrom;
    private int frame, shownFps, counted;
    private int frameRate = int.MinValue, cap; // none applied yet
    private bool fullscreen, checkVsync;
    private GraphicsQuality? graphics;
    private readonly Dictionary<string, int> visited = new(); // screens a bot has been through
    private readonly FramePacer pacer = new();
    private readonly GraphicsEase ease = new();

    public void Run()
    {
        Start(null);
        while (!Raylib.WindowShouldClose() && (!services.Scenes.QuitRequested || options.BotSeed != null) && Frame()) { }
        Stop();
    }

    /// <summary>Opens the window and loads everything.</summary>
    private void Start(ISaveStore? store) { foreach (var _ in Starting(store)) { } }

    /// <summary>The same a step at a time, for a page that shows how far it has got. Each value is how much is done, 0 to 1.</summary>
    /// <param name="store">Where to keep saves, or null for files in the player's folder.</param>
    public IEnumerable<double> Starting(ISaveStore? store)
    {
        string contentDir = Path.Combine(AppContext.BaseDirectory, "Content");
        render = RenderSettings.Load(Path.Combine(contentDir, "data"));

        // In a browser the page says how big the canvas is (FitPage); Raylib would make it the window's size, or bigger than a small phone.
        bool web = OperatingSystem.IsBrowser();
        var flags = web ? 0 : ConfigFlags.ResizableWindow;
        if (render.Msaa) flags |= ConfigFlags.Msaa4xHint;
        Raylib.SetConfigFlags(flags);
        Raylib.SetTraceLogLevel(FrameProfiler.Enabled ? TraceLogLevel.Info : TraceLogLevel.Warning); // profiling: show the GPU in use
        Raylib.InitWindow(render.WindowWidth, render.WindowHeight, "Santa Shift");
        if (web) FitPage();
        else Raylib.SetWindowMinSize(640, 360);
        SetWindowIcons(Path.Combine(contentDir, "textures"));
        if (DebugPhoto != null) { Raylib.SetWindowState(ConfigFlags.UndecoratedWindow); Raylib.SetWindowSize(1920, 1080); Raylib.SetWindowPosition(0, 0); }
        Raylib.SetExitKey(KeyboardKey.Null); // Escape pauses; it must not close the game

        assets = new AssetLibrary(Path.Combine(contentDir, "models"));
        lighting = new Lighting(render.Lighting, content.Lights);
        yield return 0.15;
        foreach (double part in assets.Preload(content, lighting.Apply)) yield return 0.15 + part * 0.3;
        ToyPictures.PaintAll(content, assets); // the toy pictures on kit crates and bin signs
        yield return 0.5;
        audio = RaylibAudioService.Create(Path.Combine(contentDir, "audio"));
        yield return 0.7;

        var files = new JsonFileStore(options.SaveFolder ?? JsonFileStore.DefaultDirectory);
        var save = new SaveData(store ?? files);
        var settings = save.LoadSettings();
        var player = new PlayerInputService(settings.Controls);
        player.UseSettings(settings);
        input = player;
#if DEBUG || TOOLS
        if (options.BotSeed is { } seed) input = new BotInputService(seed);
#endif
        var best = save.LoadBest();
        var progress = save.LoadProgress();
        // Can't write: keep playing without saves. Otherwise the disk is left to a worker from here on, so saving never holds up a frame.
        if (store == null)
        {
            writer = new BackgroundStore(files);
            save = new SaveData(save.SaveSettings(settings) ? writer : new MemoryStore());
            AppDomain.CurrentDomain.UnhandledException += (_, _) => writer.Flush();
        }
        audio.ApplySettings(settings);

        services = new GameServices
        {
            Content = content,
            Render = render,
            Input = input,
            Audio = audio,
            Assets = assets,
            Save = save,
            Scenes = new SceneManager(input),
            World = new WorldSpace(render, content.Tuning),
            Settings = settings,
            Best = best,
            Progress = progress,
            PauseOnFocusLoss = options.ScreenshotPath == null && options.BotSeed == null,
        };
        services.World.Lighting = lighting;
        if (content.Winter.HasYard) // build the hills and the forest now, not in the middle of play
        {
            var world = new WorldView(content, assets, services.World);
            var yard = new YardView(content, assets, services.World, world); // and the villagers' map of the lanes
            yield return 0.85;
            _ = new RoomView(content, assets, services.World, yard);
            _ = new TavernView(content, assets, services.World, yard, []);
        }

        target = Raylib.LoadRenderTexture(render.InternalWidth, render.InternalHeight);
        Raylib.SetTextureFilter(target.Texture, TextureFilter.Bilinear);
        yield return 0.9;
        assets.WarmUp(target);
        font = UiFont.Load(contentDir);

        services.Scenes.Switch(
            options.StartOutside is { } place ? YardController.Debug(services, place)
            : options.StartInWorkshop ? new WorkshopController(services, WorkshopController.NewRunProgress(services, settings.PreferredMode))
            : options.StartOnList ? WorkshopController.NewRun(services, settings.PreferredMode)
            : options.StartOnPerks ? DebugPerkPick(services, settings.PreferredMode)
            : new TitleController(services));

        countedFrom = Raylib.GetTime();
    }

    /// <summary>One turn of the game: steps the rules to now and draws. False when an automated check is finished.</summary>
    public bool Frame()
    {
        if (frameRate != services.Settings.FrameRate)
        {
            cap = ApplyFrameRate(frameRate = services.Settings.FrameRate);
            checkVsync = frameRate == Core.Models.Settings.MatchDisplay && cap > 0;
            (counted, countedFrom) = (0, Raylib.GetTime());
        }
        if (Raylib.IsKeyPressed(KeyboardKey.F11) || (Raylib.IsKeyDown(KeyboardKey.LeftAlt) && Raylib.IsKeyPressed(KeyboardKey.Enter)))
        {
            services.Settings.Fullscreen = !services.Settings.Fullscreen;
            services.SaveSettings();
        }
        FitPage();
        if (BrowserPage.FullscreenNow is { } filled) (BrowserPage.FullscreenNow, fullscreen, services.Settings.Fullscreen) = (null, filled, filled);
        if (fullscreen != services.Settings.Fullscreen) { fullscreen = ApplyFullscreen(services.Settings.Fullscreen); frameRate = int.MinValue; } // perhaps another monitor
        if (graphics != services.Settings.Graphics) lighting.SetQuality((graphics = services.Settings.Graphics).ToString()!.ToLowerInvariant());
        using (FrameProfiler.Time("switch")) services.Scenes.ApplyPendingSwitch();
        var screen = services.Scenes.Current!;

        var ui = new UiCanvas(Raylib.GetScreenWidth(), Raylib.GetScreenHeight(), font, wide: BrowserPage.Phone);
        input.Touch?.Show(screen.Touch, GlassOf(ui));
        input.Poll();
        content.Dialogue.Touch = UiHits.Fingers = input.UsingTouch;
        accumulator += Math.Min(Raylib.GetFrameTime(), MaxCatchUpSeconds);
        using (FrameProfiler.Time("update"))
        {
            while (accumulator >= StepSeconds && !services.Scenes.Switching)
            {
                screen.FixedUpdate();
                accumulator -= StepSeconds;
                BrowserPage.WentAway = false; // whoever wanted to pause for that has
            }
            FrameClock.StepFraction = (float)(accumulator / StepSeconds);
            screen.FrameUpdate();
        }
        if (DebugPhoto is [var px, var py, var pz, var tx, var ty, var tz, var fov])
            services.World.Camera = new Camera3D { Position = new(px, py, pz), Target = new(tx, ty, tz), Up = Vector3.UnitY, FovY = fov, Projection = CameraProjection.Perspective };
        using (FrameProfiler.Time("audio"))
        {
            audio.UpdateMusic(screen.Music, Raylib.GetFrameTime());
            audio.UpdateAmbience(screen.Ambience, Raylib.GetFrameTime());
        }

        WorldEffects.ReducedMotion = services.Settings.ReducedMotion;
        // The 3D picture follows the window's size (times the resolution setting), so edges stay crisp instead of
        // being stretched up from a small picture.
        var (tw, th) = TargetSize(render, services.Settings, (ui.Right - ui.Left) / UiCanvas.Width);
        if (tw != target.Texture.Width || th != target.Texture.Height)
        {
            Raylib.UnloadRenderTexture(target);
            target = Raylib.LoadRenderTexture(tw, th);
            Raylib.SetTextureFilter(target.Texture, TextureFilter.Bilinear);
            services.World.Resize(tw, th, ui.Left);
        }
        lighting.Update(Raylib.GetTime(), services.World.Camera.Position, services.World.Camera.Target, services.Settings.ReducedMotion);
        using (FrameProfiler.Time("world"))
        {
            Raylib.BeginTextureMode(target);
            screen.DrawWorld();
            Raylib.EndTextureMode();
        }

        Raylib.BeginDrawing();
        Raylib.ClearBackground(Color.Black);
        var source = new Rectangle(0, 0, target.Texture.Width, -target.Texture.Height); // render textures are upside down
        lighting.SetPostFrame(target.Texture.Width, target.Texture.Height, services.Settings.SmoothEdges);
        if (lighting.UsePost) Raylib.BeginShaderMode(lighting.Post); // edge smoothing, vignette and colour grade
        Raylib.DrawTexturePro(target.Texture, source, ui.ScreenArea, Vector2.Zero, 0, Color.White);
        if (lighting.UsePost) Raylib.EndShaderMode();
        using (FrameProfiler.Time("ui"))
            if (DebugPhoto is not { Length: 7 })
            {
                screen.DrawUi(ui);
                if (input.UsingTouch && input.Touch is { } pad) TouchView.Draw(ui, pad);
            }
        if (services.Settings.ShowFrameRate && DebugPhoto == null)
        {
            ui.FillRounded(2, 526, 52, 13, Views.Palette.WithAlpha(Views.Palette.Ink, 190), 0.4f);
            ui.Text($"{shownFps} fps", 28, 527, 11, Views.Palette.Snow, Views.UI.Align.Center);
        }
        using (FrameProfiler.Time("present")) Raylib.EndDrawing();
        if (!OperatingSystem.IsBrowser()) pacer.Wait(cap); // a browser keeps its own time
        FrameProfiler.EndFrame(screen.GetType().Name);

        frame++;
        counted++;
        double span = Raylib.GetTime() - countedFrom;
        if (span >= 1)
        {
            shownFps = (int)Math.Round(counted / span);
            if (screen.Touch.Scene != TouchScene.Tap && ease.Second(shownFps, services.Settings)) services.SaveSettings(); // in play only: menus say little about it
            // Faster than the monitor means the driver ignores VSync (some are set to): keep to the monitor's rate by the clock instead.
            int hz = Raylib.GetMonitorRefreshRate(Raylib.GetCurrentMonitor());
            if (checkVsync && hz > 0 && counted / span > hz * 1.015) (cap, checkVsync) = (hz, false);
            (counted, countedFrom) = (0, Raylib.GetTime());
        }
        if (options.BotSeed != null)
        {
            if (accumulator < StepSeconds) accumulator = StepSeconds; // a bot plays as fast as the machine goes
            string where = screen.GetType().Name;
            visited[where] = visited.GetValueOrDefault(where) + 1;
            if (frame >= options.BotFrames) { Console.WriteLine("[bot] ok: " + string.Join(", ", visited.Select(v => $"{v.Key} {v.Value}"))); return false; }
        }
        if (options.ScreenshotPath != null && frame == options.ScreenshotFrame)
        {
            var image = Raylib.LoadImageFromScreen();
            Raylib.ExportImage(image, options.ScreenshotPath);
            Raylib.UnloadImage(image);
            return false;
        }
        return true;
    }

    /// <summary>In a browser: keeps the canvas the size the page wants. (Emscripten changes it by itself on the way in and out of fullscreen.)</summary>
    private static void FitPage()
    {
        var (w, h) = (BrowserPage.Screen.Width, BrowserPage.Screen.Height);
        if (w > 0 && h > 0 && (w != Raylib.GetScreenWidth() || h != Raylib.GetScreenHeight())) Raylib.SetWindowSize(w, h);
    }

    /// <summary>A phone's screen in the interface's coordinates, inside its notch and rounded corners.</summary>
    private TouchGlass GlassOf(UiCanvas ui)
    {
        var (g, scale) = (BrowserPage.Screen, Math.Max(0.01f, ui.Scale));
        return new TouchGlass((g.Left - ui.Offset.X) / scale, (g.Top - ui.Offset.Y) / scale, (g.Width - g.Right - ui.Offset.X) / scale,
            (g.Height - g.Bottom - ui.Offset.Y) / scale, Math.Max(0.1f, g.Point / scale), services.Settings.LeftHanded);
    }

    /// <summary>Saves progress now: a browser tab can be closed at any moment.</summary>
    public void SaveNow() => services.SaveProgress();

    /// <summary>Puts everything away.</summary>
    private void Stop()
    {
        services.Scenes.Current?.Exit();
        Raylib.UnloadRenderTexture(target);
        if (UiFont.IsCustom) Raylib.UnloadFont(font);
        assets.Dispose();
        lighting.Dispose();
        audio.Dispose();
        Raylib.CloseWindow();
        writer?.Dispose();
    }

    /// <summary>
    /// Title bar and taskbar icons (candy cane and holly, from tools/icon/make_icon.py). The window needs its own copy:
    /// GLFW doesn't use the .exe icon. macOS ignores this (the Dock icon comes from an .app bundle). Missing files are
    /// skipped, so the game still starts without them.
    /// </summary>
    private static void SetWindowIcons(string textureDir)
    {
        var images = new List<Image>();
        foreach (int size in new[] { 16, 32, 48, 64, 256 })
        {
            string path = Path.Combine(textureDir, $"icon_{size}.png");
            if (!File.Exists(path)) continue;
            var image = Raylib.LoadImage(path);
            Raylib.ImageFormat(ref image, PixelFormat.UncompressedR8G8B8A8); // GLFW wants 32-bit RGBA
            images.Add(image);
        }
        if (images.Count == 0) return;
        Raylib.SetWindowIcons(images.ToArray());
        foreach (var image in images) Raylib.UnloadImage(image);
    }
}
