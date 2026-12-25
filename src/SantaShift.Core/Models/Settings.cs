namespace SantaShift.Core.Models;

public enum GameMode { Standard, Relaxed }

/// <summary>How the camera comes round behind the elf: after it faces one way for a moment (2 s), almost at once, or never.</summary>
public enum CameraFollow { AfterAMoment, Always, Off }

/// <summary>Player settings, saved to settings.json in the save folder.</summary>
public sealed class Settings
{
    public const int CurrentSchema = 1;

    public int SchemaVersion { get; set; } = CurrentSchema;
    public float MasterVolume { get; set; } = 0.8f;
    public float MusicVolume { get; set; } = 0.25f;
    public float EffectsVolume { get; set; } = 0.7f;
    public bool Muted { get; set; }
    public bool ReducedMotion { get; set; }
    public GameMode PreferredMode { get; set; } = GameMode.Standard;

    /// <summary>Keyboard and controller bindings (Settings > Controls).</summary>
    public ControlBindings Controls { get; set; } = ControlBindings.Defaults();

    /// <summary>Multiplies the mouse look speed (render.json sets the base).</summary>
    public float MouseSensitivity { get; set; } = 1f;

    /// <summary>Multiplies how fast the controller's right stick turns the camera.</summary>
    public float StickSensitivity { get; set; } = 1f;

    /// <summary>Multiplies how fast a drag across a phone's screen turns the camera.</summary>
    public float TouchSensitivity { get; set; } = 1f;

    /// <summary>On a phone: the stick on the right and the buttons on the left.</summary>
    public bool LeftHanded { get; set; }

    /// <summary>Smooth jagged edges (FXAA) on the 3D picture.</summary>
    public bool SmoothEdges { get; set; } = true;

    /// <summary>The 3D picture's resolution as a share of the window's (lower it on a weak machine).</summary>
    public float RenderScale { get; set; } = 1f;

    /// <summary>
    /// The camera swinging round behind the elf. "Always" helps on a trackpad, where mouse look is awkward. With fingers it is on or off, and
    /// means the view turning as the elf walks to one side.
    /// </summary>
    public CameraFollow CameraFollow { get; set; } = CameraFollow.AfterAMoment;

    /// <summary>
    /// The tutorial helpers in round 1 of every run: the lesson's orders, the arrows on the floor, the hint and the
    /// controls card. On by default; players who know the job turn them off in Settings > Game.
    /// (Replaces the older three-way "guide" setting, which turned itself off after the first cleared round; an old
    /// settings file's "guide" is ignored.)
    /// </summary>
    public bool TutorialHelpers { get; set; } = true;

    /// <summary>
    /// The break outside between rounds: the courtyard, sledding and the village. Off goes straight from the perk cards to
    /// the next round.
    /// </summary>
    public bool WinterBreaks { get; set; } = true;

    /// <summary>Frames a second to draw: one of <see cref="FrameRates"/>.</summary>
    public int FrameRate { get; set; } = DefaultFrameRate;

    /// <summary>New players match their monitor: as smooth as it can show, with no tearing and no wasted work.</summary>
    public const int DefaultFrameRate = MatchDisplay;

    /// <summary>Fill the screen (a borderless window), or play in a window.</summary>
    public bool Fullscreen { get; set; }

    /// <summary>How much light and haze is worked out for every pixel; Low is for laptops without a graphics card.</summary>
    public GraphicsQuality Graphics { get; set; } = GraphicsQuality.High;

    /// <summary>
    /// The game may turn the picture down by itself when it can't keep up (see <see cref="Rules.GraphicsEase"/>). On for phones, until the
    /// player changes the picture by hand.
    /// </summary>
    public bool AutoGraphics { get; set; }

    /// <summary>A small count of frames a second in the corner.</summary>
    public bool ShowFrameRate { get; set; }

    /// <summary>Frame rate meaning "as many as the display shows" (vertical sync, no tearing).</summary>
    public const int MatchDisplay = -1;

    /// <summary>Frame rate meaning no cap at all.</summary>
    public const int Unlimited = 0;

    /// <summary>The frame rate choices in Settings > Display, in order: the rates monitors are sold with, then none at all.</summary>
    public static readonly int[] FrameRates = [MatchDisplay, 30, 60, 75, 90, 100, 120, 144, 165, 180, 240, 360, Unlimited];

    /// <summary>What a new player starts with on a phone: a picture it can keep up with.</summary>
    public static Settings ForPhone() => new() { Graphics = GraphicsQuality.Medium, RenderScale = 0.7f, AutoGraphics = true };

    /// <summary>Fixes out-of-range values from a hand-edited or old file.</summary>
    public Settings Clamp()
    {
        MasterVolume = Math.Clamp(float.IsFinite(MasterVolume) ? MasterVolume : 0.8f, 0f, 1f);
        MusicVolume = Math.Clamp(float.IsFinite(MusicVolume) ? MusicVolume : 0.25f, 0f, 1f);
        EffectsVolume = Math.Clamp(float.IsFinite(EffectsVolume) ? EffectsVolume : 0.7f, 0f, 1f);
        if (!Enum.IsDefined(PreferredMode)) PreferredMode = GameMode.Standard;
        if (!Enum.IsDefined(CameraFollow)) CameraFollow = CameraFollow.AfterAMoment;
        MouseSensitivity = Math.Clamp(float.IsFinite(MouseSensitivity) ? MouseSensitivity : 1f, 0.25f, 3f);
        StickSensitivity = Math.Clamp(float.IsFinite(StickSensitivity) ? StickSensitivity : 1f, 0.25f, 3f);
        TouchSensitivity = Math.Clamp(float.IsFinite(TouchSensitivity) ? TouchSensitivity : 1f, 0.25f, 3f);
        RenderScale = Math.Clamp(float.IsFinite(RenderScale) ? RenderScale : 1f, 0.5f, 1.5f);
        if (!FrameRates.Contains(FrameRate)) FrameRate = DefaultFrameRate;
        if (!Enum.IsDefined(Graphics)) Graphics = GraphicsQuality.High;
        Controls = (Controls ?? ControlBindings.Defaults()).Normalized();
        return this;
    }
}

public enum GraphicsQuality { Low, Medium, High }
