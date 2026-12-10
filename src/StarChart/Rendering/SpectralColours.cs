using Raylib_cs;

namespace StarChart.Rendering;

/// <summary>
/// Maps a star's spectral class and colour index to the colour it is drawn in.
/// Uses the main-sequence colour sequence O → B → A → F → G → K → M.
/// </summary>
public static class SpectralColours
{
    /// <summary>Colour used when the catalogue gives no usable spectral data.</summary>
    public static readonly Color Unknown = new(220, 225, 235, 255);

    private static readonly Color OClass = new(155, 176, 255, 255);
    private static readonly Color BClass = new(170, 191, 255, 255);
    private static readonly Color AClass = new(202, 215, 255, 255);
    private static readonly Color FClass = new(248, 247, 255, 255);
    private static readonly Color GClass = new(255, 244, 234, 255);
    private static readonly Color KClass = new(255, 210, 161, 255);
    private static readonly Color MClass = new(255, 170, 120, 255);
    private static readonly Color WhiteDwarf = new(235, 240, 255, 255);
    private static readonly Color CarbonStar = new(255, 140, 90, 255);
    private static readonly Color WolfRayet = new(160, 200, 255, 255);
    private static readonly Color BrownDwarf = new(190, 110, 90, 255);

    /// <summary>
    /// B−V colour-index anchors, from hot blue stars to cool red stars.
    /// </summary>
    private static readonly (double Index, Color Colour)[] ColourIndexAnchors =
    {
        (-0.40, OClass),
        (0.00, AClass),
        (0.30, FClass),
        (0.58, GClass),
        (0.81, KClass),
        (1.40, MClass),
        (2.00, new Color(255, 140, 100, 255)),
    };

    /// <summary>
    /// Returns the display colour for a spectral type such as <c>"G2V"</c> or <c>"M5Ve"</c>.
    /// Falls back to the B−V colour index, then to <see cref="Unknown"/>.
    /// </summary>
    public static Color FromSpectralType(string? spectralType, double? colourIndex = null)
    {
        if (!string.IsNullOrWhiteSpace(spectralType))
        {
            var spectralClass = FirstUppercaseLetter(spectralType);
            if (spectralClass is not null)
            {
                var colour = ColourForClass(spectralClass.Value);
                if (colour is not null)
                {
                    return colour.Value;
                }
            }
        }

        return colourIndex is double index ? FromColourIndex(index) : Unknown;
    }

    /// <summary>
    /// Interpolates a colour from a B−V colour index. Values outside the known range are clamped.
    /// </summary>
    public static Color FromColourIndex(double colourIndex)
    {
        if (double.IsNaN(colourIndex))
        {
            return Unknown;
        }

        if (colourIndex <= ColourIndexAnchors[0].Index)
        {
            return ColourIndexAnchors[0].Colour;
        }

        var last = ColourIndexAnchors[^1];
        if (colourIndex >= last.Index)
        {
            return last.Colour;
        }

        for (var i = 1; i < ColourIndexAnchors.Length; i++)
        {
            var (upperIndex, upperColour) = ColourIndexAnchors[i];
            if (colourIndex > upperIndex)
            {
                continue;
            }

            var (lowerIndex, lowerColour) = ColourIndexAnchors[i - 1];
            var t = (float)((colourIndex - lowerIndex) / (upperIndex - lowerIndex));
            return Lerp(lowerColour, upperColour, t);
        }

        return last.Colour;
    }

    private static Color? ColourForClass(char spectralClass) => spectralClass switch
    {
        'O' => OClass,
        'B' => BClass,
        'A' => AClass,
        'F' => FClass,
        'G' => GClass,
        'K' => KClass,
        'M' => MClass,
        'D' => WhiteDwarf,
        'C' => CarbonStar,
        'S' => CarbonStar,
        'W' => WolfRayet,
        'L' => BrownDwarf,
        'T' => BrownDwarf,
        _ => null,
    };

    /// <summary>
    /// Finds the first uppercase letter, skipping lower-case luminosity prefixes such as
    /// <c>sd</c>, <c>d</c> and <c>g</c> in types like <c>"sdM4"</c> or <c>"gK0"</c>.
    /// </summary>
    private static char? FirstUppercaseLetter(string spectralType)
    {
        foreach (var c in spectralType)
        {
            if (char.IsUpper(c))
            {
                return c;
            }
        }

        return null;
    }

    private static Color Lerp(Color from, Color to, float t)
    {
        return new Color(
            (byte)MathF.Round(from.R + (to.R - from.R) * t),
            (byte)MathF.Round(from.G + (to.G - from.G) * t),
            (byte)MathF.Round(from.B + (to.B - from.B) * t),
            (byte)255);
    }
}
