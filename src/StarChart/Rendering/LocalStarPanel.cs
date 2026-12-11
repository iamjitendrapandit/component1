using System.Numerics;
using Raylib_cs;
using StarChart.Navigation;

namespace StarChart.Rendering;

/// <summary>
/// The "local stars" list: the nearest stars to the current focus. Rows are clickable and show the
/// straight-line distance, bearing and path, mirroring the navigation readouts in the HUD.
/// </summary>
public static class LocalStarPanel
{
    public const int Width = 372;
    public const int HeaderHeight = 54;
    public const int RowHeight = 40;
    private const int Padding = 12;

    private static readonly Color Background = new(8, 10, 18, 220);
    private static readonly Color Border = new(70, 92, 140, 255);
    private static readonly Color HeaderColour = new(140, 200, 255, 255);
    private static readonly Color NameColour = new(235, 240, 250, 255);
    private static readonly Color DetailColour = new(150, 165, 190, 255);
    private static readonly Color ActiveFill = new(35, 70, 120, 220);
    private static readonly Color HoverFill = new(25, 40, 65, 200);

    /// <summary>Panel rectangle for a list of the given length.</summary>
    public static Rectangle Bounds(int x, int y, int rows) =>
        new(x, y, Width, HeaderHeight + Math.Max(0, rows) * RowHeight);

    /// <summary>Rectangle of one row, without the panel offset maths leaking into callers.</summary>
    public static Rectangle RowBounds(int x, int y, int row) =>
        new(x, y + HeaderHeight + row * RowHeight, Width, RowHeight);

    /// <summary>Returns the row under the mouse, or <c>null</c> when the cursor is elsewhere.</summary>
    public static int? HitTest(Vector2 mouse, int x, int y, int rowCount)
    {
        for (var row = 0; row < rowCount; row++)
        {
            if (Raylib.CheckCollisionPointRec(mouse, RowBounds(x, y, row)))
            {
                return row;
            }
        }

        return null;
    }

    /// <summary>Draws the panel. The row indices are optional highlights for hover and selection.</summary>
    public static void Draw(
        IReadOnlyList<Neighbour> neighbours,
        string focusName,
        int x,
        int y,
        int? hoveredRow,
        int? activeRow)
    {
        var bounds = Bounds(x, y, neighbours.Count);
        Raylib.DrawRectangleRec(bounds, Background);
        Raylib.DrawRectangleLinesEx(bounds, 1f, Border);

        Raylib.DrawText("LOCAL STARS", x + Padding, y + 12, 16, HeaderColour);
        Raylib.DrawText($"around {focusName}", x + Padding, y + 31, 13, DetailColour);

        for (var row = 0; row < neighbours.Count; row++)
        {
            var rect = RowBounds(x, y, row);
            if (row == activeRow)
            {
                Raylib.DrawRectangleRec(rect, ActiveFill);
            }
            else if (row == hoveredRow)
            {
                Raylib.DrawRectangleRec(rect, HoverFill);
            }

            var neighbour = neighbours[row];
            var rowY = (int)rect.Y;
            Raylib.DrawText($"{row + 1}. {neighbour.Name}", x + Padding, rowY + 5, 16, NameColour);
            Raylib.DrawText(
                $"{neighbour.DistanceLightYears:0.#} ly   bearing {neighbour.BearingDegrees:0}°   path {neighbour.PathDegrees:+0;-0;0}°",
                x + Padding,
                rowY + 23,
                12,
                DetailColour);
        }
    }
}
