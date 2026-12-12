using System.Numerics;
using Raylib_cs;
using StarChart.Data;
using StarChart.Models;

namespace StarChart.Rendering;

/// <summary>
/// Draws the details panel shown when a star is hovered or selected.
/// </summary>
public static class StarInfoPanel
{
    private const int Width = 460;
    private const int Padding = 14;
    private const int TitleSize = 20;
    private const int BodySize = 14;
    private const int LineHeight = 19;

    private static readonly Color Background = new(8, 10, 18, 250);
    private static readonly Color Border = new(80, 105, 160, 255);
    private static readonly Color TitleColour = new(255, 255, 255, 255);
    private static readonly Color BodyColour = new(200, 208, 220, 255);
    private static readonly Color AccentColour = new(140, 200, 255, 255);
    private static readonly Color FactColour = new(255, 215, 150, 255);

    /// <summary>Draws the panel near <paramref name="anchor"/>, kept inside the window.</summary>
    public static void Draw(Star star, StarFact? facts, Vector2 anchor, int screenWidth, int screenHeight)
    {
        var lines = BuildLines(star, facts);
        var height = Padding * 2 + TitleSize + 8 + lines.Count * LineHeight;

        var x = anchor.X + 22;
        var y = anchor.Y + 22;
        if (x + Width > screenWidth - 8)
        {
            x = anchor.X - Width - 22;
        }

        if (y + height > screenHeight - 8)
        {
            y = screenHeight - height - 8;
        }

        x = Math.Clamp(x, 8, Math.Max(8, screenWidth - Width - 8));
        y = Math.Clamp(y, 8, Math.Max(8, screenHeight - height - 8));

        Raylib.DrawRectangle((int)x, (int)y, Width, height, Background);
        Raylib.DrawRectangleLines((int)x, (int)y, Width, height, Border);

        Raylib.DrawText(star.DisplayName, (int)x + Padding, (int)y + Padding, TitleSize, TitleColour);

        var lineY = (int)y + Padding + TitleSize + 8;
        foreach (var (text, colour) in lines)
        {
            Raylib.DrawText(text, (int)x + Padding, lineY, BodySize, colour);
            lineY += LineHeight;
        }
    }

    private static List<(string Text, Color Colour)> BuildLines(Star star, StarFact? facts)
    {
        var lines = new List<(string, Color)>();
        var maxWidth = Width - Padding * 2;

        void Add(string? text, Color colour)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            foreach (var wrapped in Wrap(text, maxWidth, BodySize))
            {
                lines.Add((wrapped, colour));
            }
        }

        var constellation = Constellations.FullName(star.Constellation) ?? star.Constellation;
        var subtitle = string.Join("  ·  ", new[] { constellation, star.SpectralType }
            .Where(part => !string.IsNullOrWhiteSpace(part)));
        Add(subtitle, AccentColour);

        Add(StarDescription.Describe(star), FactColour);

        Add($"Distance  {star.DistanceLightYears:0.##} ly  ({star.DistanceParsecs:0.###} pc)", BodyColour);
        Add($"Magnitude {star.ApparentMagnitude:0.##}   ·   B−V {(star.ColourIndex is double ci ? ci.ToString("0.00") : "unknown")}", BodyColour);
        Add($"RA {star.RightAscensionDeg:0.###}°   ·   Dec {star.DeclinationDeg:0.###}°", BodyColour);

        var catalogue = new List<string>();
        if (!string.IsNullOrWhiteSpace(star.HipparcosId)) catalogue.Add($"HIP {star.HipparcosId}");
        if (!string.IsNullOrWhiteSpace(star.GlieseId)) catalogue.Add(star.GlieseId!);
        if (!string.IsNullOrWhiteSpace(star.HenryDraperId)) catalogue.Add($"HD {star.HenryDraperId}");
        Add(catalogue.Count > 0 ? string.Join("  ·  ", catalogue) : null, BodyColour);

        var designation = new List<string>();
        if (!string.IsNullOrWhiteSpace(star.Bayer)) designation.Add($"Bayer {star.Bayer}");
        if (!string.IsNullOrWhiteSpace(star.Flamsteed)) designation.Add($"Flamsteed {star.Flamsteed}");
        Add(designation.Count > 0 ? string.Join("  ·  ", designation) : null, BodyColour);

        if (facts is not null)
        {
            Add($"Age  {facts.Age}", FactColour);
            Add($"Discovered  {facts.Discovered}", FactColour);
            Add(facts.Note, FactColour);
        }

        return lines;
    }

    private static IEnumerable<string> Wrap(string text, int maxWidth, int fontSize)
    {
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var current = string.Empty;

        foreach (var word in words)
        {
            var candidate = current.Length == 0 ? word : current + " " + word;
            if (Raylib.MeasureText(candidate, fontSize) <= maxWidth)
            {
                current = candidate;
            }
            else
            {
                if (current.Length > 0)
                {
                    yield return current;
                }

                current = word;
            }
        }

        if (current.Length > 0)
        {
            yield return current;
        }
    }
}
