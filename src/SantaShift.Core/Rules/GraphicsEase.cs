using SantaShift.Core.Models;

namespace SantaShift.Core.Rules;

/// <summary>
/// Nobody on a phone goes looking for graphics settings, and phones differ a great deal. When the game can't keep up, this turns the picture
/// down a notch by itself, looks whether that helped, and puts it back if it didn't (some phones hold every page to 30 pictures a second to
/// save the battery, whatever is drawn). It stops for good once the player changes the picture by hand.
/// </summary>
public sealed class GraphicsEase
{
    /// <summary>Fewer pictures a second than this is worth doing something about.</summary>
    public const int TooSlow = 42;

    /// <summary>For this many seconds in a row, so one stutter changes nothing.</summary>
    public const int SecondsToBeSure = 4;

    private const float Helped = 1.12f;

    private int _slow, _since, _sum;
    private int? _before; // pictures a second before the last notch, while it is still on trial
    private (GraphicsQuality Graphics, float Scale) _was;
    private bool _done;

    /// <summary>Call once for each second of play. True when it has changed the settings.</summary>
    /// <param name="shown">How many pictures that second had.</param>
    public bool Second(int shown, Settings settings)
    {
        if (_done || !settings.AutoGraphics) return false;
        if (_before is { } before)
        {
            if (++_since == 1) return false; // the second the change itself fell in
            _sum += shown;
            if (_since <= SecondsToBeSure) return false;
            float now = _sum / (float)SecondsToBeSure;
            (_before, _slow, _sum) = (null, 0, 0);
            if (now >= before * Helped) return false; // it did help: carry on, and go further if that is still too slow
            (settings.Graphics, settings.RenderScale, _done) = (_was.Graphics, _was.Scale, true);
            return true;
        }
        if (shown >= TooSlow) { (_slow, _sum) = (0, 0); return false; }
        _sum += shown;
        if (++_slow < SecondsToBeSure) return false;
        int average = _sum / _slow;
        (_slow, _sum, _since) = (0, 0, 0);
        _was = (settings.Graphics, settings.RenderScale);
        if (!Lower(settings)) { _done = true; return false; }
        _before = average;
        return true;
    }

    /// <summary>One notch down: fewer lights first, then a coarser 3D picture. False when there is nothing left to give up.</summary>
    public static bool Lower(Settings settings)
    {
        if (settings.Graphics > GraphicsQuality.Low) settings.Graphics = GraphicsQuality.Low;
        else if (settings.RenderScale > 0.5f) settings.RenderScale = Math.Max(0.5f, MathF.Round((settings.RenderScale - 0.15f) * 100) / 100);
        else return false;
        return true;
    }
}
