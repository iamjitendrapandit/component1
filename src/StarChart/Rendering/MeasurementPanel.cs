using Raylib_cs;
using StarChart.Navigation;

namespace StarChart.Rendering;

/// <summary>Bottom-centre panel showing the two measured stars, distance and angular separation.</summary>
public static class MeasurementPanel
{
    public const int Width = 600;
    public const int Height = 94;

    private static readonly Color Background = new(8, 11, 19, 226);
    private static readonly Color Border = new(80, 150, 200, 255);
    private static readonly Color TitleColour = new(120, 220, 255, 255);
    private static readonly Color NameColour = new(240, 246, 252, 255);
    private static readonly Color ValueColour = new(255, 215, 150, 255);
    private static readonly Color HintColour = new(140, 158, 184, 255);

    public static Rectangle Bounds(int x, int y) => new(x, y, Width, Height);

    public static void Draw(
        bool active,
        string? firstName,
        string? secondName,
        StarPair? pair,
        int x,
        int y)
    {
        Raylib.DrawRectangleRec(Bounds(x, y), Background);
        Raylib.DrawRectangleLinesEx(Bounds(x, y), 1f, Border);

        Raylib.DrawText("MEASURE", x + 16, y + 10, 15, TitleColour);
        Raylib.DrawText(active ? "C or Esc to close" : "measurement saved", x + Width - 150, y + 12, 11, HintColour);

        if (pair is StarPair measured)
        {
            Raylib.DrawText($"A  {measured.FirstName}", x + 16, y + 34, 16, NameColour);
            Raylib.DrawText($"B  {measured.SecondName}", x + 300, y + 34, 16, NameColour);
            Raylib.DrawText(
                $"{measured.DistanceLightYears:0.00} ly apart   ·   {measured.AngularSeparationDegrees:0.0}° apart as seen from the Sun",
                x + 16,
                y + 62,
                15,
                ValueColour);
            return;
        }

        if (firstName is not null)
        {
            Raylib.DrawText($"A  {firstName}", x + 16, y + 34, 16, NameColour);
            Raylib.DrawText("Now click a second star.", x + 16, y + 62, 15, HintColour);
            return;
        }

        Raylib.DrawText("Click a star to set point A, then a second star to measure.", x + 16, y + 48, 15, HintColour);
    }
}
