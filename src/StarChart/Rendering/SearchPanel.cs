using System.Numerics;
using Raylib_cs;
using StarChart.Navigation;

namespace StarChart.Rendering;

/// <summary>
/// A command-palette style search overlay. It dims the chart, shows the query box and ranks the
/// best matches with their spectral type, distance and constellation.
/// </summary>
public static class SearchPanel
{
    public const int Width = 660;
    public const int RowHeight = 44;
    public const int HeaderHeight = 96;
    private const int Padding = 14;

    private static readonly Color Backdrop = new(0, 0, 0, 130);
    private static readonly Color Background = new(9, 12, 21, 248);
    private static readonly Color Border = new(90, 140, 210, 255);
    private static readonly Color TitleColour = new(150, 205, 255, 255);
    private static readonly Color HintColour = new(120, 135, 160, 255);
    private static readonly Color InputBackground = new(4, 6, 12, 255);
    private static readonly Color NameColour = new(240, 244, 252, 255);
    private static readonly Color DetailColour = new(150, 168, 195, 255);
    private static readonly Color ActiveFill = new(34, 62, 105, 255);
    private static readonly Color HoverFill = new(22, 34, 54, 255);
    private static readonly Color EmptyColour = new(160, 140, 120, 255);

    /// <summary>Panel rectangle for a list of the given length (always at least one row tall).</summary>
    public static Rectangle Bounds(int x, int y, int rows) =>
        new(x, y, Width, HeaderHeight + Math.Max(1, rows) * RowHeight);

    /// <summary>Rectangle of one result row.</summary>
    public static Rectangle RowBounds(int x, int y, int row) =>
        new(x, y + HeaderHeight + row * RowHeight, Width, RowHeight);

    /// <summary>Returns the result row under the mouse, or <c>null</c> when the cursor is elsewhere.</summary>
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

    /// <summary>Draws the dimmed screen, query box and results.</summary>
    public static void Draw(
        string query,
        IReadOnlyList<SearchHit> results,
        int highlighted,
        Vector2 mouse,
        int x,
        int y)
    {
        Raylib.DrawRectangle(0, 0, Raylib.GetScreenWidth(), Raylib.GetScreenHeight(), Backdrop);

        var bounds = Bounds(x, y, results.Count);
        Raylib.DrawRectangleRec(bounds, Background);
        Raylib.DrawRectangleLinesEx(bounds, 1f, Border);

        Raylib.DrawText("SEARCH STARS", x + Padding, y + 10, 19, TitleColour);
        Raylib.DrawText(
            "Name, Greek designation, HIP / HD / Gliese, or constellation   ·   Up/Down choose   ·   Enter fly   ·   Esc close",
            x + Padding,
            y + 33,
            12,
            HintColour);

        var input = new Rectangle(x + Padding, y + 54, Width - Padding * 2, 32);
        Raylib.DrawRectangleRec(input, InputBackground);
        Raylib.DrawRectangleLinesEx(input, 1f, new Color(50, 70, 100, 255));

        var shown = string.IsNullOrEmpty(query) ? "e.g. Sirius, alpha cma, HIP 32349" : query;
        var inputColour = string.IsNullOrEmpty(query) ? HintColour : NameColour;
        Raylib.DrawText(shown, (int)input.X + 10, (int)input.Y + 7, 20, inputColour);

        if (string.IsNullOrEmpty(query) || (int)(Raylib.GetTime() * 2) % 2 == 0)
        {
            var caretX = (int)input.X + 10 + Raylib.MeasureText(shown, 20) + 1;
            Raylib.DrawRectangle(caretX, (int)input.Y + 8, 2, 17, TitleColour);
        }

        if (results.Count == 0)
        {
            var message = string.IsNullOrEmpty(query)
                ? "Type to search the catalogue."
                : $"No stars match \"{query}\".";
            Raylib.DrawText(message, x + Padding, y + HeaderHeight + 13, 16, EmptyColour);
            return;
        }

        var rowHover = HitTest(mouse, x, y, results.Count);
        for (var row = 0; row < results.Count; row++)
        {
            var rect = RowBounds(x, y, row);
            if (row == highlighted)
            {
                Raylib.DrawRectangleRec(rect, ActiveFill);
                Raylib.DrawRectangle((int)rect.X, (int)rect.Y, 3, (int)rect.Height, TitleColour);
            }
            else if (row == rowHover)
            {
                Raylib.DrawRectangleRec(rect, HoverFill);
            }

            var hit = results[row];
            Raylib.DrawText(hit.Name, (int)rect.X + Padding + 8, (int)rect.Y + 5, 18, NameColour);
            Raylib.DrawText(hit.Detail, (int)rect.X + Padding + 8, (int)rect.Y + 25, 13, DetailColour);
            Raylib.DrawText("Enter", (int)(rect.X + rect.Width) - 50, (int)rect.Y + 13, 12, HintColour);
        }
    }
}
