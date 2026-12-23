namespace SantaShift.Core.Models;

/// <summary>
/// The player's controls: up to two keyboard keys and one controller button for each action, saved with the settings.
/// Names are plain text (Raylib's key and gamepad button names, e.g. "E", "Space", "RightFaceDown"), so the rules
/// project never depends on Raylib. Pause / back (Esc, Start), confirm (Enter) and the menu arrows are fixed and
/// always work, so a bad binding can never lock the player out.
/// </summary>
public sealed class ControlBindings
{
    public const int KeySlots = 2;

    public const string MoveUp = "MoveUp", MoveDown = "MoveDown", MoveLeft = "MoveLeft", MoveRight = "MoveRight";
    public const string Interact = "Interact", Part1 = "Part1", Part2 = "Part2", Part3 = "Part3", Part4 = "Part4";
    public const string CameraLeft = "CameraLeft", CameraRight = "CameraRight";

    /// <summary>
    /// Outdoors, on a break: drift (and brake) on the sled, and throw at the snowball range (hold to aim, let go to throw).
    /// Steering the sled and tucking use the move keys.
    /// </summary>
    public const string Drift = "Drift", Throw = "Throw";

    /// <summary>On a break: held, the elf runs (on a controller a press keeps it running until it stops).</summary>
    public const string Run = "Run";

    /// <summary>The bench part keys, key 1 first.</summary>
    public static readonly string[] PartActions = [Part1, Part2, Part3, Part4];

    /// <summary>Every action the player can rebind, in the order the settings screen lists them.</summary>
    public static readonly string[] Actions =
        [MoveUp, MoveDown, MoveLeft, MoveRight, Interact, Part1, Part2, Part3, Part4, CameraLeft, CameraRight, Run, Drift, Throw];

    /// <summary>
    /// Whether two actions can be wanted at the same moment. The bench keys only work indoors and the sled and snowball keys
    /// only outdoors, so those may share a key or button; everything else may not.
    /// </summary>
    public static bool Clash(string a, string b)
    {
        static int Place(string action) => PartActions.Contains(action) ? 1 : action is Run or Drift or Throw ? 2 : 0;
        int pa = Place(a), pb = Place(b);
        return pa == 0 || pb == 0 || pa == pb;
    }

    /// <summary>Keyboard keys by action; each array has <see cref="KeySlots"/> entries ("" = empty slot).</summary>
    public Dictionary<string, string[]> Keys { get; set; } = new();

    /// <summary>Controller button by action ("" = none).</summary>
    public Dictionary<string, string> Pad { get; set; } = new();

    public static ControlBindings Defaults() => new()
    {
        Keys = new()
        {
            [MoveUp] = ["W", "Up"], [MoveDown] = ["S", "Down"], [MoveLeft] = ["A", "Left"], [MoveRight] = ["D", "Right"],
            [Interact] = ["E", "Space"],
            [Part1] = ["One", "Kp1"], [Part2] = ["Two", "Kp2"], [Part3] = ["Three", "Kp3"], [Part4] = ["Four", "Kp4"],
            [CameraLeft] = ["Z", "Comma"], [CameraRight] = ["C", "Period"],
            [Run] = ["LeftShift", ""], [Drift] = ["F", "RightControl"], [Throw] = ["MouseLeft", "V"],
        },
        Pad = new()
        {
            [MoveUp] = "LeftFaceUp", [MoveDown] = "LeftFaceDown", [MoveLeft] = "LeftFaceLeft", [MoveRight] = "LeftFaceRight",
            [Interact] = "RightFaceDown",
            [Part1] = "RightFaceLeft", [Part2] = "RightFaceUp", [Part3] = "RightTrigger1", [Part4] = "LeftTrigger1",
            [CameraLeft] = "LeftTrigger2", [CameraRight] = "RightTrigger2",
            [Run] = "LeftThumb", [Drift] = "RightFaceLeft", [Throw] = "RightTrigger1",
        },
    };

    public string KeyAt(string action, int slot) =>
        Keys.TryGetValue(action, out var keys) && slot >= 0 && slot < keys.Length ? keys[slot] : "";

    public string PadFor(string action) => Pad.GetValueOrDefault(action, "");

    /// <summary>
    /// Puts <paramref name="key"/> in an action's slot. A key does one thing only: if another action (or the other slot)
    /// had it, that slot is emptied, so there are never two actions on one key.
    /// </summary>
    public void SetKey(string action, int slot, string key)
    {
        if (!Actions.Contains(action) || slot < 0 || slot >= KeySlots) return;
        if (key != "")
            foreach (var (other, keys) in Keys)
                for (int i = 0; i < keys.Length; i++)
                    if (keys[i] == key && Clash(action, other)) keys[i] = "";
        Keys[action][slot] = key;
    }

    /// <summary>Puts a controller button on an action, taking it off any other action.</summary>
    public void SetPad(string action, string button)
    {
        if (!Actions.Contains(action)) return;
        if (button != "")
            foreach (var other in Pad.Keys.ToList())
                if (Pad[other] == button && Clash(action, other)) Pad[other] = "";
        Pad[action] = button;
    }

    /// <summary>
    /// Fixes a loaded or hand-edited set: every action present with exactly <see cref="KeySlots"/> keys, missing ones
    /// back to their defaults, unknown actions dropped, and a key or button used twice kept only on its first action.
    /// </summary>
    public ControlBindings Normalized()
    {
        var d = Defaults();
        var keys = new Dictionary<string, string[]>();
        var pad = new Dictionary<string, string>();
        var usedKeys = new List<(string Key, string Action)>();
        var usedPad = new List<(string Button, string Action)>();
        // Free for this action: nothing that could be wanted at the same moment has it.
        static bool Take(List<(string, string)> used, string name, string action)
        {
            if (used.Any(u => u.Item1 == name && Clash(u.Item2, action))) return false;
            used.Add((name, action));
            return true;
        }
        foreach (var action in Actions)
        {
            var source = Keys?.GetValueOrDefault(action) ?? d.Keys[action];
            var slots = new string[KeySlots];
            for (int i = 0; i < KeySlots; i++)
            {
                string k = i < source.Length ? source[i] ?? "" : "";
                slots[i] = k != "" && Take(usedKeys, k, action) ? k : "";
            }
            keys[action] = slots;
            string b = Pad?.GetValueOrDefault(action) ?? d.Pad[action];
            pad[action] = b != "" && Take(usedPad, b, action) ? b : "";
        }
        return new ControlBindings { Keys = keys, Pad = pad };
    }
}
