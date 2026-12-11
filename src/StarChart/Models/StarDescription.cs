using StarChart.Data;

namespace StarChart.Models;

/// <summary>
/// Builds a one-sentence description of a star from its spectral type, luminosity class and
/// constellation, so every star in the catalogue has something meaningful to show on hover.
/// </summary>
public static class StarDescription
{
    /// <summary>Describes a star, for example "An orange giant in Scorpius, 63.7 ly from the Sun."</summary>
    public static string Describe(Star star)
    {
        if (star.DistanceParsecs <= 0.0001)
        {
            return "The Sun — our own star, at the origin of the chart.";
        }

        var constellation = Constellations.FullName(star.Constellation) ?? star.Constellation;
        var kind = Kind(star.SpectralType);
        var distance = star.DistanceLightYears.ToString("0.#");
        var place = string.IsNullOrWhiteSpace(constellation) ? "this region of space" : constellation;

        if (kind is null)
        {
            return $"A star in {place}, {distance} ly from the Sun.";
        }

        return $"{Article(kind)} in {place}, {distance} ly from the Sun.";
    }

    /// <summary>
    /// Turns a spectral type such as "K2IIIb" into a phrase like "orange giant", or <c>null</c>
    /// when the type is missing or unrecognised.
    /// </summary>
    public static string? Kind(string? spectralType)
    {
        if (string.IsNullOrWhiteSpace(spectralType))
        {
            return null;
        }

        var colour = Colour(spectralType);
        if (colour is null)
        {
            return null;
        }

        var luminosity = LuminosityClass(spectralType);
        if (luminosity is null)
        {
            // Some colour words are already nouns ("carbon star", "white dwarf").
            return colour.EndsWith("star", StringComparison.Ordinal) || colour.EndsWith("dwarf", StringComparison.Ordinal)
                ? colour
                : $"{colour} star";
        }

        // "main-sequence" is an adjective, so it needs the noun to read naturally.
        return luminosity == "main-sequence"
            ? $"{colour} main-sequence star"
            : $"{colour} {luminosity}";
    }

    /// <summary>Colour word for the first recognised spectral class letter, or <c>null</c>.</summary>
    public static string? Colour(string? spectralType)
    {
        if (string.IsNullOrWhiteSpace(spectralType))
        {
            return null;
        }

        // Ignore luminosity prefixes such as "sd" in "sdM4" or "DA" in white-dwarf types.
        foreach (var c in spectralType.ToUpperInvariant())
        {
            switch (c)
            {
                case 'O':
                case 'B':
                    return "blue";
                case 'A':
                    return "white";
                case 'F':
                    return "yellow-white";
                case 'G':
                    return "yellow";
                case 'K':
                    return "orange";
                case 'M':
                    return "red";
                case 'L':
                case 'T':
                    return "brown dwarf";
                case 'C':
                    return "carbon star";
                case 'S':
                    return "red";
                case 'D':
                    return "white dwarf";
            }
        }

        return null;
    }

    /// <summary>
    /// Parses the luminosity class (I, II, III, IV, V, VI) out of a spectral type. Longer Roman
    /// numerals are checked first so "III" is not mistaken for "II" or "I".
    /// </summary>
    public static string? LuminosityClass(string? spectralType)
    {
        if (string.IsNullOrWhiteSpace(spectralType))
        {
            return null;
        }

        var upper = spectralType.ToUpperInvariant();
        if (upper.Contains("III"))
        {
            return "giant";
        }

        if (upper.Contains("IV"))
        {
            return "subgiant";
        }

        if (upper.Contains("VI"))
        {
            return "subdwarf";
        }

        if (upper.Contains("II"))
        {
            return "bright giant";
        }

        // Supergiants are written Ia, Iab or Ib, so check those before the main sequence.
        if (upper.Contains("IA") || upper.Contains("IB"))
        {
            return "supergiant";
        }

        // A trailing "I" (not part of III/II/IV/VI) marks a supergiant.
        if (upper.EndsWith('I'))
        {
            return "supergiant";
        }

        if (upper.Contains('V'))
        {
            return "main-sequence";
        }

        return null;
    }

    private static string Article(string phrase) =>
        "AEIOU".Contains(char.ToUpperInvariant(phrase[0])) ? $"An {phrase}" : $"A {phrase}";
}
