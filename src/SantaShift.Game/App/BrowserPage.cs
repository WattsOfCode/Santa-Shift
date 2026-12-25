using System.Numerics;

namespace SantaShift.Game.App;

/// <summary>
/// What the game and the web page around it tell each other in the browser build (SantaShift.Web fills this in). On desktop nothing here is used.
/// </summary>
public static class BrowserPage
{
    /// <summary>Tells the page whether the game wants the mouse to itself; the page takes it at the player's next click.</summary>
    public static Action<bool>? WantMouse;

    /// <summary>
    /// How far the mouse has moved since the last call, in pixels, counted by the page. Raylib's own count keeps only the last movement of a frame
    /// once the browser has locked the mouse, and stops at the window's edge when the browser won't lock it.
    /// </summary>
    public static Func<Vector2>? MouseMoved;

    /// <summary>Asks the page to fill the screen, or to stop.</summary>
    public static Action<bool>? Fullscreen;

    /// <summary>The browser gave the mouse back to the player (Escape does that before the game can see the key): time to pause.</summary>
    public static bool MouseTaken;

    /// <summary>The page has just filled the screen (true) or stopped (false), whoever asked for it.</summary>
    public static bool? FullscreenNow;

    /// <summary>False where the browser can't fill the screen with a page (an iPhone).</summary>
    public static bool CanFillScreen = true;

    // ---------------------------------------------------------------- phones and tablets

    /// <summary>Played with fingers: the page is on a phone or tablet.</summary>
    public static bool Phone;

    /// <summary>
    /// The canvas as the page has laid it out, in its own pixels: its size, how many of its pixels one of the page's points is, and how much of each
    /// edge a notch or rounded corner takes up. The page sends it whenever it changes, and the game makes its picture that size.
    /// </summary>
    public readonly record struct Glass(int Width, int Height, float Point, float Left, float Top, float Right, float Bottom);

    public static Glass Screen;

    public enum FingerMove { Down, Move, Up }

    /// <summary>What a finger did, and where on the canvas (in its pixels).</summary>
    public readonly record struct Finger(FingerMove Move, long Id, Vector2 At);

    /// <summary>What the fingers have done since the game last looked, in order.</summary>
    public static readonly Queue<Finger> Fingers = new();

    /// <summary>The player went to another app or tab and came back: time to pause.</summary>
    public static bool WentAway;
}
