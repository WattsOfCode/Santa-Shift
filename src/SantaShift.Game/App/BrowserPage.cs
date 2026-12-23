namespace SantaShift.Game.App;

/// <summary>
/// What the game and the web page around it tell each other in the browser build (SantaShift.Web fills this in). On desktop nothing here is used.
/// </summary>
public static class BrowserPage
{
    /// <summary>Tells the page whether the game wants the mouse to itself; the page takes it at the player's next click.</summary>
    public static Action<bool>? WantMouse;

    /// <summary>Asks the page to fill the screen, or to stop.</summary>
    public static Action<bool>? Fullscreen;

    /// <summary>The browser gave the mouse back to the player (Escape does that before the game can see the key): time to pause.</summary>
    public static bool MouseTaken;

    /// <summary>The player left fullscreen by the browser's own means.</summary>
    public static bool LeftFullscreen;
}
