using System.Numerics;

namespace SantaShift.Game.Views.UI;

/// <summary>A speech bubble with a tail, wrapped to fit, that pops in and out by its scale. Used over elves' heads.</summary>
public static class SpeechBubble
{
    /// <param name="x">Where the tail points.</param>
    /// <param name="y">The bottom of the tail.</param>
    /// <param name="scale">0 = gone, 1 = full size (a little over 1 while popping in).</param>
    public static void Draw(UiCanvas ui, string text, float x, float y, float scale, float size = 14, float maxWidth = 210)
    {
        if (scale <= 0.05f) return;
        var lines = Wrap(ui, text, size, maxWidth);
        float w = lines.Max(l => ui.MeasureText(l, size)) + 20, h = lines.Count * (size + 3) + 11;
        w *= scale;
        h *= scale;
        float tail = 9 * scale;
        // Kept on screen, with the tail still pointing at whoever is talking.
        float left = Math.Clamp(x - w / 2, 6, UiCanvas.Width - 6 - w), top = Math.Max(114, y - tail - h);
        float tx = Math.Clamp(x, left + 12 * scale, left + w - 12 * scale);
        ui.FillRounded(left + 2, top + 3, w, h, Palette.WithAlpha(Palette.Ink, 90), 0.35f);
        ui.Triangle(new Vector2(tx - 7 * scale, top + h - 1), new Vector2(tx + 7 * scale, top + h - 1), new Vector2(x, top + h + tail), Palette.Snow);
        ui.FillRounded(left, top, w, h, Palette.Snow, 0.35f);
        if (scale < 0.6f) return; // the words come once it is big enough to read
        for (int i = 0; i < lines.Count; i++)
            ui.Text(lines[i], left + w / 2, top + (6 + i * (size + 3)) * scale, size * scale, Palette.Ink, Align.Center);
    }

    /// <summary>Breaks text into lines no wider than <paramref name="width"/>.</summary>
    public static List<string> Wrap(UiCanvas ui, string text, float size, float width)
    {
        var lines = new List<string>();
        string line = "";
        foreach (var word in text.Split(' '))
        {
            string next = line.Length == 0 ? word : line + " " + word;
            if (line.Length > 0 && ui.MeasureText(next, size) > width) { lines.Add(line); line = word; }
            else line = next;
        }
        if (line.Length > 0) lines.Add(line);
        return lines;
    }
}
