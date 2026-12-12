using StarChart.Models;

namespace StarChart.Navigation;

/// <summary>
/// A display filter over the loaded catalogue: spectral class, maximum distance, faintest
/// magnitude and proper-name-only. The default instance matches every star.
/// </summary>
public sealed record StarFilter
{
    /// <summary>Maximum distance from the Sun in light years. Positive infinity means no limit.</summary>
    public double MaxDistanceLightYears { get; init; } = double.PositiveInfinity;

    /// <summary>Faintest apparent magnitude to show (larger numbers are fainter). 20 means all.</summary>
    public double MaxMagnitude { get; init; } = 20.0;

    /// <summary>Only show stars with a proper name.</summary>
    public bool NamedOnly { get; init; }

    /// <summary>Restrict to one spectral class (O B A F G K M, or D / C / S etc.), or all.</summary>
    public char? SpectralClass { get; init; }

    /// <summary>True when the filter has no effect.</summary>
    public bool IsEmpty =>
        double.IsPositiveInfinity(MaxDistanceLightYears) &&
        MaxMagnitude >= 20.0 &&
        !NamedOnly &&
        SpectralClass is null;

    /// <summary>Returns true when a star passes every active criterion.</summary>
    public bool Matches(Star star)
    {
        if (NamedOnly && !star.HasProperName)
        {
            return false;
        }

        if (star.DistanceLightYears > MaxDistanceLightYears)
        {
            return false;
        }

        if (star.ApparentMagnitude > MaxMagnitude)
        {
            return false;
        }

        if (SpectralClass is char wanted && ClassOf(star.SpectralType) != wanted)
        {
            return false;
        }

        return true;
    }

    /// <summary>Number of stars in the collection that pass this filter.</summary>
    public int Count(StarCollection stars)
    {
        if (IsEmpty)
        {
            return stars.Count;
        }

        var count = 0;
        foreach (var star in stars.Stars)
        {
            if (Matches(star))
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>
    /// The spectral class letter for a type string. The first uppercase letter is the class, which
    /// skips lower-case prefixes such as "sd" in "sdM4" and still returns D for white dwarfs and C
    /// for carbon stars.
    /// </summary>
    public static char? ClassOf(string? spectralType)
    {
        if (string.IsNullOrWhiteSpace(spectralType))
        {
            return null;
        }

        foreach (var character in spectralType)
        {
            if (char.IsUpper(character))
            {
                return character;
            }
        }

        return null;
    }
}
