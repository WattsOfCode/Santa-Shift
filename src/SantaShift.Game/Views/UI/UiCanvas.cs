using System.Numerics;
using Raylib_cs;

namespace SantaShift.Game.Views.UI;

public enum Align { Left, Center, Right }

/// <summary>
/// Draws 2D interface in logical 960 x 540 coordinates and scales it to the real window,
/// so text stays sharp at any window size. All UI views draw through this.
/// </summary>
public sealed class UiCanvas
{
    public const float Width = 960, Height = 540;

    public float Scale { get; }
    public Vector2 Offset { get; }
    public Font Font { get; }

    /// <summary>
    /// The left and right edges of the picture: 0 and 960, or beyond them on a phone, whose screen is wider than 16:9 and is filled all the way.
    /// The interface itself stays between 0 and 960.
    /// </summary>
    public float Left { get; }
    public float Right => Width - Left;

    /// <summary>The widest a picture gets for its height, however long the phone.</summary>
    private const float WidestAspect = 2.6f;

    /// <param name="wide">Fill a screen wider than 16:9 instead of leaving its sides black.</param>
    public UiCanvas(int screenWidth, int screenHeight, Font font, bool wide = false)
    {
        Scale = MathF.Min(screenWidth / Width, screenHeight / Height);
        Offset = new Vector2((screenWidth - Width * Scale) / 2, (screenHeight - Height * Scale) / 2);
        Left = wide && Scale > 0 ? -MathF.Min(Offset.X / Scale, (Height * WidestAspect - Width) / 2) : 0;
        Font = font;
    }

    private UiCanvas(float scale, Font font)
    {
        Scale = scale;
        Offset = Vector2.Zero;
        Font = font;
    }

    /// <summary>For painting into a square texture <paramref name="pixels"/> wide: logical coordinates 0..100 cover it.</summary>
    public static UiCanvas ForSquare(int pixels, Font font) => new(pixels / 100f, font);

    /// <summary>A window pixel (e.g. the mouse) in logical UI coordinates.</summary>
    public static Vector2 FromScreen(Vector2 screen, int screenWidth, int screenHeight)
    {
        float scale = MathF.Min(screenWidth / Width, screenHeight / Height);
        var offset = new Vector2((screenWidth - Width * scale) / 2, (screenHeight - Height * scale) / 2);
        return (screen - offset) / scale;
    }

    /// <summary>The other way round: logical UI coordinates in window pixels.</summary>
    public static Vector2 ToWindow(Vector2 at, int screenWidth, int screenHeight)
    {
        float scale = MathF.Min(screenWidth / Width, screenHeight / Height);
        return at * scale + new Vector2((screenWidth - Width * scale) / 2, (screenHeight - Height * scale) / 2);
    }

    /// <summary>The area of the real window the game picture occupies (letterboxed).</summary>
    public Rectangle ScreenArea => new(Offset.X + Left * Scale, Offset.Y, (Right - Left) * Scale, Height * Scale);

    public Rectangle ToScreen(float x, float y, float w, float h) =>
        new(Offset.X + x * Scale, Offset.Y + y * Scale, w * Scale, h * Scale);

    public void Fill(float x, float y, float w, float h, Color c) => Raylib.DrawRectangleRec(ToScreen(x, y, w, h), c);

    /// <summary>Covers the whole picture (dimming it behind a menu), out to its edges on a wide phone.</summary>
    public void Cover(Color c) => Fill(Left, 0, Right - Left, Height, c);

    /// <summary>A strip right across the picture.</summary>
    public void Band(float y, float h, Color c) => Fill(Left, y, Right - Left, h, c);

    /// <summary>A box that changes smoothly from one colour at its left edge to another at its right.</summary>
    public void FillAcross(float x, float y, float w, float h, Color left, Color right) => Raylib.DrawRectangleGradientEx(ToScreen(x, y, w, h), left, left, right, right);

    public void FillRounded(float x, float y, float w, float h, Color c, float roundness = 0.25f) =>
        Raylib.DrawRectangleRounded(ToScreen(x, y, w, h), roundness, 6, c);

    public void OutlineRounded(float x, float y, float w, float h, Color c, float thickness = 2, float roundness = 0.25f) =>
        Raylib.DrawRectangleRoundedLinesEx(ToScreen(x, y, w, h), roundness, 6, thickness * Scale, c);

    public void Circle(float x, float y, float r, Color c) =>
        Raylib.DrawCircleV(new Vector2(Offset.X + x * Scale, Offset.Y + y * Scale), r * Scale, c);

    public void Ring(float x, float y, float r, float thickness, Color c) =>
        Raylib.DrawRing(new Vector2(Offset.X + x * Scale, Offset.Y + y * Scale), (r - thickness) * Scale, r * Scale, 0, 360, 48, c);

    public void Line(float x1, float y1, float x2, float y2, float thickness, Color c) =>
        Raylib.DrawLineEx(new Vector2(Offset.X + x1 * Scale, Offset.Y + y1 * Scale),
                          new Vector2(Offset.X + x2 * Scale, Offset.Y + y2 * Scale), thickness * Scale, c);

    /// <summary>A filled, opaque triangle; the corners can be in either winding order.</summary>
    public void Triangle(Vector2 a, Vector2 b, Vector2 c, Color color)
    {
        Vector2 S(Vector2 p) => new(Offset.X + p.X * Scale, Offset.Y + p.Y * Scale);
        // Raylib draws one winding order only (counter-clockwise on screen): put the corners in that order once,
        // rather than drawing both orders.
        float cross = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
        if (cross > 0) Raylib.DrawTriangle(S(a), S(c), S(b), color);
        else Raylib.DrawTriangle(S(a), S(b), S(c), color);
    }

    /// <summary>Text turned by <paramref name="degrees"/> around its centre at (cx, cy).</summary>
    public void TextRotated(string text, float cx, float cy, float size, float degrees, Color c)
    {
        var measured = Raylib.MeasureTextEx(Font, text, size * Scale, Spacing(size) * Scale);
        Raylib.DrawTextPro(Font, text, new Vector2(Offset.X + cx * Scale, Offset.Y + cy * Scale), measured / 2,
            degrees, size * Scale, Spacing(size) * Scale, c);
    }

    public float MeasureText(string text, float size) => Raylib.MeasureTextEx(Font, text, size, Spacing(size)).X;

    /// <summary>Draws text with its top edge at y. Align sets which edge x refers to.</summary>
    public void Text(string text, float x, float y, float size, Color c, Align align = Align.Left)
    {
        float w = MeasureText(text, size);
        float left = align switch { Align.Center => x - w / 2, Align.Right => x - w, _ => x };
        Raylib.DrawTextEx(Font, text, new Vector2(Offset.X + left * Scale, Offset.Y + y * Scale), size * Scale, Spacing(size) * Scale, c);
    }

    /// <summary>Shortens text with "..." so it fits a width.</summary>
    public string Fit(string text, float size, float maxWidth)
    {
        if (MeasureText(text, size) <= maxWidth) return text;
        while (text.Length > 1 && MeasureText(text + "...", size) > maxWidth) text = text[..^1];
        return text + "...";
    }

    /// <summary>Space between letters as a share of the text size (set by <see cref="UiFont"/> to suit the font).</summary>
    public static float LetterSpacing { get; set; } = 0.1f;

    private static float Spacing(float size) => size * LetterSpacing;
}
