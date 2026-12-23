using System.Numerics;
using Raylib_cs;
using SantaShift.Core.Content;
using SantaShift.Core.Persistence;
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
    private static (int W, int H) TargetSize(RenderSettings render, Core.Models.Settings settings)
    {
        if (!render.FollowWindow) return (render.InternalWidth, render.InternalHeight);
        int sw = Raylib.GetScreenWidth(), sh = Raylib.GetScreenHeight();
        if (sw <= 0 || sh <= 0) return (render.InternalWidth, render.InternalHeight); // minimised
        float scale = MathF.Min(sw / UiCanvas.Width, sh / UiCanvas.Height) * settings.RenderScale;
        int w = Math.Clamp((int)(UiCanvas.Width * scale), 480, render.MaxRenderWidth);
        return (w, w * 9 / 16);
    }

    /// <summary>
    /// Settings > Game > Frame rate: a cap (see <see cref="FramePacer"/>), vertical sync with the display, or flat out.
    /// Profiling runs flat out, to show the real cost of a frame (unless --profile-capped). Returns the cap to pace to.
    /// </summary>
    private static int ApplyFrameRate(int rate)
    {
        bool vsync = rate == Core.Models.Settings.MatchDisplay && !FrameProfiler.Uncapped;
        if (vsync) Raylib.SetWindowState(ConfigFlags.VSyncHint);
        else Raylib.ClearWindowState(ConfigFlags.VSyncHint);
        Raylib.SetTargetFPS(0); // the pacer holds the cap; Raylib's own limiter oversleeps
        return vsync || FrameProfiler.Uncapped ? 0 : Math.Max(0, rate);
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

    public void Run()
    {
        string baseDir = AppContext.BaseDirectory;
        string contentDir = Path.Combine(baseDir, "Content");
        var render = RenderSettings.Load(Path.Combine(contentDir, "data"));

        var flags = ConfigFlags.ResizableWindow;
        if (render.Msaa) flags |= ConfigFlags.Msaa4xHint;
        Raylib.SetConfigFlags(flags);
        Raylib.SetTraceLogLevel(FrameProfiler.Enabled ? TraceLogLevel.Info : TraceLogLevel.Warning); // profiling: show the GPU in use
        Raylib.InitWindow(render.WindowWidth, render.WindowHeight, "Santa Shift");
        Raylib.SetWindowMinSize(640, 360);
        SetWindowIcons(Path.Combine(contentDir, "textures"));
        if (DebugPhoto != null) { Raylib.SetWindowState(ConfigFlags.UndecoratedWindow); Raylib.SetWindowSize(1920, 1080); Raylib.SetWindowPosition(0, 0); }
        Raylib.SetExitKey(KeyboardKey.Null); // Escape pauses; it must not close the game

        var assets = new AssetLibrary(Path.Combine(contentDir, "models"));
        var lighting = new Lighting(render.Lighting, content.Lights);
        assets.Preload(content, lighting.Apply);
        ToyPictures.PaintAll(content, assets); // the toy pictures on kit crates and bin signs
        var audio = RaylibAudioService.Create(Path.Combine(contentDir, "audio"));

        var save = new SaveData(new JsonFileStore(options.SaveFolder ?? JsonFileStore.DefaultDirectory));
        var settings = save.LoadSettings();
        var player = new PlayerInputService(settings.Controls);
        player.UseSettings(settings);
        IInputService input = player;
#if DEBUG
        if (options.BotSeed is { } seed) input = new BotInputService(seed);
#endif
        var best = save.LoadBest();
        var progress = save.LoadProgress();
        if (!save.SaveSettings(settings)) save = new SaveData(new MemoryStore()); // can't write: keep playing without saves
        audio.ApplySettings(settings);

        var services = new GameServices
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
            _ = new WorldView(content, assets, services.World).Outdoors;

        var target = Raylib.LoadRenderTexture(render.InternalWidth, render.InternalHeight);
        Raylib.SetTextureFilter(target.Texture, TextureFilter.Bilinear);
        var font = UiFont.Load(contentDir);

        services.Scenes.Switch(
            options.StartOutside is { } place ? YardController.Debug(services, place)
            : options.StartInWorkshop ? new WorkshopController(services, WorkshopController.NewRunProgress(services, settings.PreferredMode))
            : options.StartOnList ? WorkshopController.NewRun(services, settings.PreferredMode)
            : options.StartOnPerks ? DebugPerkPick(services, settings.PreferredMode)
            : new TitleController(services));

        double accumulator = 0;
        int frame = 0;
        var visited = new Dictionary<string, int>(); // screens a bot has been through
        int frameRate = int.MinValue, cap = 0; // none applied yet
        var pacer = new FramePacer();
        while (!Raylib.WindowShouldClose() && (!services.Scenes.QuitRequested || options.BotSeed != null))
        {
            if (frameRate != services.Settings.FrameRate) cap = ApplyFrameRate(frameRate = services.Settings.FrameRate);
            services.Scenes.ApplyPendingSwitch();
            var screen = services.Scenes.Current!;

            input.Poll();
            accumulator += Math.Min(Raylib.GetFrameTime(), MaxCatchUpSeconds);
            using (FrameProfiler.Time("update"))
            {
                while (accumulator >= StepSeconds)
                {
                    screen.FixedUpdate();
                    accumulator -= StepSeconds;
                }
                FrameClock.StepFraction = (float)(accumulator / StepSeconds);
                screen.FrameUpdate();
            }
            if (DebugPhoto is [var px, var py, var pz, var tx, var ty, var tz, var fov])
                services.World.Camera = new Camera3D { Position = new(px, py, pz), Target = new(tx, ty, tz), Up = Vector3.UnitY, FovY = fov, Projection = CameraProjection.Perspective };
            audio.UpdateMusic(screen.Music, Raylib.GetFrameTime());
            audio.UpdateAmbience(screen.Ambience, Raylib.GetFrameTime());

            WorldEffects.ReducedMotion = services.Settings.ReducedMotion;
            // The 3D picture follows the window's size (times the resolution setting), so edges stay crisp instead of
            // being stretched up from a small picture.
            var (tw, th) = TargetSize(render, services.Settings);
            if (tw != target.Texture.Width || th != target.Texture.Height)
            {
                Raylib.UnloadRenderTexture(target);
                target = Raylib.LoadRenderTexture(tw, th);
                Raylib.SetTextureFilter(target.Texture, TextureFilter.Bilinear);
                services.World.Resize(tw, th);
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
            var ui = new UiCanvas(Raylib.GetScreenWidth(), Raylib.GetScreenHeight(), font);
            var source = new Rectangle(0, 0, target.Texture.Width, -target.Texture.Height); // render textures are upside down
            lighting.SetPostFrame(target.Texture.Width, target.Texture.Height, services.Settings.SmoothEdges);
            if (lighting.UsePost) Raylib.BeginShaderMode(lighting.Post); // edge smoothing, vignette and colour grade
            Raylib.DrawTexturePro(target.Texture, source, ui.ScreenArea, Vector2.Zero, 0, Color.White);
            if (lighting.UsePost) Raylib.EndShaderMode();
            using (FrameProfiler.Time("ui")) if (DebugPhoto is not { Length: 7 }) screen.DrawUi(ui);
            using (FrameProfiler.Time("present")) Raylib.EndDrawing();
            pacer.Wait(cap);
            FrameProfiler.EndFrame();

            frame++;
            if (options.BotSeed != null)
            {
                if (accumulator < StepSeconds) accumulator = StepSeconds; // a bot plays as fast as the machine goes
                string where = screen.GetType().Name;
                visited[where] = visited.GetValueOrDefault(where) + 1;
                if (frame >= options.BotFrames) { Console.WriteLine("[bot] ok: " + string.Join(", ", visited.Select(v => $"{v.Key} {v.Value}"))); break; }
            }
            if (options.ScreenshotPath != null && frame == options.ScreenshotFrame)
            {
                var image = Raylib.LoadImageFromScreen();
                Raylib.ExportImage(image, options.ScreenshotPath);
                Raylib.UnloadImage(image);
                break;
            }
        }

        services.Scenes.Current?.Exit();
        Raylib.UnloadRenderTexture(target);
        if (UiFont.IsCustom) Raylib.UnloadFont(font);
        assets.Dispose();
        lighting.Dispose();
        audio.Dispose();
        Raylib.CloseWindow();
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
