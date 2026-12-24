namespace SantaShift.Core.Models;

/// <summary>Which names a controller's buttons carry. The buttons themselves are read by position, the same on every pad.</summary>
public enum ControllerLayout { Xbox, Nintendo }

/// <summary>
/// Controller helpers that need no Raylib: which pad the player is using, what kind it is, and what its buttons are called.
/// Button names are Raylib's position names ("RightFaceDown" is the bottom face button on any pad).
/// </summary>
public static class GamepadInfo
{
    /// <summary>
    /// The kind of pad from the name the system or browser gives it. Browsers name a Switch Pro Controller like
    /// "Pro Controller (STANDARD GAMEPAD Vendor: 057e Product: 2009)" (057e is Nintendo's vendor number) or "057e-2009-Pro Controller".
    /// </summary>
    public static ControllerLayout LayoutFor(string? padName)
    {
        if (string.IsNullOrEmpty(padName)) return ControllerLayout.Xbox;
        string n = padName.ToLowerInvariant();
        return n.Contains("nintendo") || n.Contains("joy-con") || n.Contains("joycon") || n.Contains("pro controller") || n.Contains("057e")
            ? ControllerLayout.Nintendo : ControllerLayout.Xbox;
    }

    /// <summary>
    /// Which pad to read this frame. The pad the player last touched stays chosen while it is connected, so a second
    /// device that reports nothing (a lone Joy-Con, a pad the system can't read, a virtual device) can't take over.
    /// With nothing touched yet, the first connected pad.
    /// </summary>
    /// <param name="current">The pad chosen last frame, or -1.</param>
    /// <param name="available">Which pad slots are connected.</param>
    /// <param name="active">Which pads have a button down or a stick pushed this frame.</param>
    public static int ChoosePad(int current, IReadOnlyList<bool> available, IReadOnlyList<bool> active)
    {
        bool Connected(int pad) => pad >= 0 && pad < available.Count && available[pad];
        bool Touched(int pad) => pad < active.Count && active[pad];
        if (Connected(current) && Touched(current)) return current;
        for (int i = 0; i < available.Count; i++) if (Connected(i) && Touched(i)) return i;
        if (Connected(current)) return current;
        for (int i = 0; i < available.Count; i++) if (Connected(i)) return i;
        return -1;
    }

    /// <summary>A button's name for prompts and the settings screen, as printed on this kind of pad.</summary>
    public static string ButtonName(string name, ControllerLayout layout) => layout == ControllerLayout.Nintendo
        ? name switch
        {
            "" => "-",
            // Same positions as an Xbox pad, other letters: the bottom button is B and the right one A.
            "RightFaceDown" => "B", "RightFaceRight" => "A", "RightFaceLeft" => "Y", "RightFaceUp" => "X",
            "LeftTrigger1" => "L", "LeftTrigger2" => "ZL", "RightTrigger1" => "R", "RightTrigger2" => "ZR",
            "MiddleLeft" => "Minus", "MiddleRight" => "Plus", "Middle" => "Home",
            _ => XboxName(name),
        }
        : XboxName(name);

    private static string XboxName(string name) => name switch
    {
        "" => "-",
        "RightFaceDown" => "A", "RightFaceRight" => "B", "RightFaceLeft" => "X", "RightFaceUp" => "Y",
        "LeftFaceUp" => "D-Up", "LeftFaceDown" => "D-Down", "LeftFaceLeft" => "D-Left", "LeftFaceRight" => "D-Right",
        "LeftTrigger1" => "LB", "LeftTrigger2" => "LT", "RightTrigger1" => "RB", "RightTrigger2" => "RT",
        "MiddleLeft" => "View", "MiddleRight" => "Start", "Middle" => "Guide",
        "LeftThumb" => "L-Stick", "RightThumb" => "R-Stick",
        _ => name,
    };
}
