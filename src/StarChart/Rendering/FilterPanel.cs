using System.Numerics;
using Raylib_cs;
using StarChart.Navigation;

namespace StarChart.Rendering;

/// <summary>What a click on the filter panel asked the app to change.</summary>
public enum FilterActionKind
{
    None,
    Spectral,
    NamedOnly,
    DistanceDown,
    DistanceUp,
    MagnitudeDown,
    MagnitudeUp,
}

/// <summary>A filter-panel action and, for <see cref="FilterActionKind.Spectral"/>, its class.</summary>
public readonly record struct FilterAction(FilterActionKind Kind, char SpectralClass = '\0');

/// <summary>Right-hand filter panel: spectral chips, distance, brightness and a named-only toggle.</summary>
public static class FilterPanel
{
    public const int Width = 320;
    public const int Height = 252;
    private const int Padding = 14;
    private const int ChipWidth = 32;
    private const int ChipHeight = 28;
    private const int ChipGap = 4;
    private const int ToggleSize = 18;

    private static readonly char[] Classes = { 'O', 'B', 'A', 'F', 'G', 'K', 'M' };

    private static readonly Color Background = new(8, 11, 19, 226);
    private static readonly Color Border = new(70, 92, 140, 255);
    private static readonly Color TitleColour = new(140, 200, 255, 255);
    private static readonly Color LabelColour = new(180, 194, 215, 255);
    private static readonly Color ValueColour = new(240, 244, 252, 255);
    private static readonly Color HintColour = new(125, 140, 165, 255);
    private static readonly Color ChipFill = new(18, 25, 38, 255);
    private static readonly Color ChipActive = new(42, 82, 135, 255);
    private static readonly Color ButtonFill = new(28, 38, 56, 255);

    public static Rectangle Bounds(int x, int y) => new(x, y, Width, Height);

    public static Rectangle SpectralChipBounds(int x, int y, int index) =>
        new(x + Padding + index * (ChipWidth + ChipGap), y + 76, ChipWidth, ChipHeight);

    private static Rectangle MinusBounds(char row, int x, int y) =>
        new(x + Width - 92, y + (row == 'd' ? 118 : 154), 24, 24);

    private static Rectangle PlusBounds(char row, int x, int y) =>
        new(x + Width - 54, y + (row == 'd' ? 118 : 154), 24, 24);

    public static Rectangle NamedToggleBounds(int x, int y) =>
        new(x + Padding, y + 188, Width - Padding * 2, 26);

    /// <summary>Returns the chip index (0 = All, 1–7 = O…M) under the mouse, or <c>null</c>.</summary>
    public static int? HitSpectralChip(Vector2 mouse, int x, int y)
    {
        for (var index = 0; index < Classes.Length + 1; index++)
        {
            if (Raylib.CheckCollisionPointRec(mouse, SpectralChipBounds(x, y, index)))
            {
                return index;
            }
        }

        return null;
    }

    /// <summary>Maps any click inside the panel to an action. Clicks outside return None.</summary>
    public static FilterAction HitTest(Vector2 mouse, int x, int y)
    {
        if (!Raylib.CheckCollisionPointRec(mouse, Bounds(x, y)))
        {
            return default;
        }

        if (HitSpectralChip(mouse, x, y) is int chip)
        {
            return chip == 0
                ? new FilterAction(FilterActionKind.Spectral, '\0')
                : new FilterAction(FilterActionKind.Spectral, Classes[chip - 1]);
        }

        if (Raylib.CheckCollisionPointRec(mouse, MinusBounds('d', x, y)))
        {
            return new FilterAction(FilterActionKind.DistanceDown);
        }

        if (Raylib.CheckCollisionPointRec(mouse, PlusBounds('d', x, y)))
        {
            return new FilterAction(FilterActionKind.DistanceUp);
        }

        if (Raylib.CheckCollisionPointRec(mouse, MinusBounds('m', x, y)))
        {
            return new FilterAction(FilterActionKind.MagnitudeDown);
        }

        if (Raylib.CheckCollisionPointRec(mouse, PlusBounds('m', x, y)))
        {
            return new FilterAction(FilterActionKind.MagnitudeUp);
        }

        if (Raylib.CheckCollisionPointRec(mouse, NamedToggleBounds(x, y)))
        {
            return new FilterAction(FilterActionKind.NamedOnly);
        }

        return default;
    }

    public static void Draw(
        StarFilter filter,
        int shownCount,
        int totalCount,
        int x,
        int y,
        Vector2 mouse)
    {
        Raylib.DrawRectangleRec(Bounds(x, y), Background);
        Raylib.DrawRectangleLinesEx(Bounds(x, y), 1f, Border);

        Raylib.DrawText("FILTERS", x + Padding, y + 10, 17, TitleColour);
        Raylib.DrawText($"Showing {shownCount:N0} of {totalCount:N0}", x + Padding, y + 33, 13, HintColour);

        Raylib.DrawText("SPECTRAL CLASS", x + Padding, y + 57, 11, LabelColour);
        var activeChip = filter.SpectralClass is char wanted
            ? Array.IndexOf(Classes, wanted) + 1
            : 0;
        var hoverChip = HitSpectralChip(mouse, x, y);

        for (var index = 0; index < Classes.Length + 1; index++)
        {
            var rect = SpectralChipBounds(x, y, index);
            var label = index == 0 ? "All" : Classes[index - 1].ToString();
            var active = index == activeChip;
            Raylib.DrawRectangleRec(rect, active ? ChipActive : index == hoverChip ? ButtonFill : ChipFill);
            Raylib.DrawRectangleLinesEx(rect, 1f, active ? Border : new Color(38, 50, 70, 255));
            var width = Raylib.MeasureText(label, 13);
            Raylib.DrawText(
                label,
                (int)(rect.X + (rect.Width - width) / 2f),
                (int)rect.Y + 7,
                13,
                active ? ValueColour : LabelColour);
        }

        DrawAdjustRow("DISTANCE", DistanceText(filter.MaxDistanceLightYears), 'd', x, y, mouse);
        DrawAdjustRow("BRIGHTNESS", MagnitudeText(filter.MaxMagnitude), 'm', x, y, mouse);

        var toggle = NamedToggleBounds(x, y);
        var toggleActive = filter.NamedOnly;
        var box = new Rectangle(toggle.X, toggle.Y + 4, ToggleSize, ToggleSize);
        Raylib.DrawRectangleRec(box, toggleActive ? ChipActive : ChipFill);
        Raylib.DrawRectangleLinesEx(box, 1f, toggleActive ? Border : new Color(50, 64, 86, 255));
        if (toggleActive)
        {
            Raylib.DrawText("x", (int)box.X + 4, (int)box.Y + 1, 15, ValueColour);
        }

        Raylib.DrawText("Named stars only", (int)toggle.X + ToggleSize + 8, (int)toggle.Y + 5, 14, LabelColour);

        Raylib.DrawText("F close   ·   [ ] distance   ·   , . brightness", x + Padding, y + 226, 11, HintColour);
    }

    private static void DrawAdjustRow(
        string label, string value, char row, int x, int y, Vector2 mouse)
    {
        var rowY = y + (row == 'd' ? 118 : 154);
        Raylib.DrawText(label, x + Padding, rowY + 2, 11, LabelColour);
        Raylib.DrawText(value, x + 116, rowY + 1, 14, ValueColour);

        DrawButton(MinusBounds(row, x, y), "-", mouse);
        DrawButton(PlusBounds(row, x, y), "+", mouse);
    }

    private static void DrawButton(Rectangle rect, string label, Vector2 mouse)
    {
        var hovered = Raylib.CheckCollisionPointRec(mouse, rect);
        Raylib.DrawRectangleRec(rect, hovered ? ChipActive : ButtonFill);
        Raylib.DrawRectangleLinesEx(rect, 1f, new Color(50, 64, 86, 255));
        var width = Raylib.MeasureText(label, 16);
        Raylib.DrawText(label, (int)(rect.X + (rect.Width - width) / 2f), (int)rect.Y + 3, 16, ValueColour);
    }

    private static string DistanceText(double lightYears) =>
        double.IsPositiveInfinity(lightYears) ? "All" : $"{lightYears:0} ly";

    private static string MagnitudeText(double magnitude) =>
        magnitude >= 20 ? "All" : $"mag {magnitude:0.0}";
}
