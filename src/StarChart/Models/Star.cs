namespace StarChart.Models;

/// <summary>
/// A single star loaded from the HYG catalogue.
/// Positions are stored in the equatorial Cartesian frame, in parsecs, with the Sun at the origin.
/// </summary>
public sealed class Star
{
    /// <summary>Number of light years in one parsec.</summary>
    public const double LightYearsPerParsec = 3.26156;

    private static readonly Dictionary<string, string> GreekLetters = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Alp"] = "α", ["Bet"] = "β", ["Gam"] = "γ", ["Del"] = "δ", ["Eps"] = "ε",
        ["Zet"] = "ζ", ["Eta"] = "η", ["The"] = "θ", ["Iot"] = "ι", ["Kap"] = "κ",
        ["Lam"] = "λ", ["Mu"] = "μ", ["Nu"] = "ν", ["Xi"] = "ξ", ["Omi"] = "ο",
        ["Pi"] = "π", ["Rho"] = "ρ", ["Sig"] = "σ", ["Tau"] = "τ", ["Ups"] = "υ",
        ["Phi"] = "φ", ["Chi"] = "χ", ["Psi"] = "ψ", ["Ome"] = "ω",
    };

    private static readonly Dictionary<char, char> SuperscriptDigits = new()
    {
        ['0'] = '⁰', ['1'] = '¹', ['2'] = '²', ['3'] = '³', ['4'] = '⁴',
        ['5'] = '⁵', ['6'] = '⁶', ['7'] = '⁷', ['8'] = '⁸', ['9'] = '⁹',
    };

    /// <summary>HYG catalogue record id.</summary>
    public required int Id { get; init; }

    /// <summary>Proper name in common use (for example "Sirius"), or <c>null</c> if the star has none.</summary>
    public string? ProperName { get; init; }

    /// <summary>Hipparcos catalogue number, or <c>null</c>.</summary>
    public string? HipparcosId { get; init; }

    /// <summary>Gliese catalogue designation such as "Gl 551", or <c>null</c>.</summary>
    public string? GlieseId { get; init; }

    /// <summary>Henry Draper catalogue number, or <c>null</c>.</summary>
    public string? HenryDraperId { get; init; }

    /// <summary>Variable-star designation such as "RR" (combined with the constellation), or <c>null</c>.</summary>
    public string? VariableDesignation { get; init; }

    /// <summary>Bayer designation such as "Alp-2", or <c>null</c>.</summary>
    public string? Bayer { get; init; }

    /// <summary>Flamsteed number such as "52", or <c>null</c>.</summary>
    public string? Flamsteed { get; init; }

    /// <summary>IAU constellation abbreviation such as "Cen", or <c>null</c>.</summary>
    public string? Constellation { get; init; }

    /// <summary>Spectral type such as "G2V". Empty when unknown.</summary>
    public string SpectralType { get; init; } = string.Empty;

    /// <summary>Distance from the Sun in parsecs.</summary>
    public double DistanceParsecs { get; init; }

    /// <summary>Apparent visual magnitude (lower is brighter).</summary>
    public double ApparentMagnitude { get; init; }

    /// <summary>B−V colour index, when known.</summary>
    public double? ColourIndex { get; init; }

    /// <summary>Right ascension in degrees.</summary>
    public double RightAscensionDeg { get; init; }

    /// <summary>Declination in degrees.</summary>
    public double DeclinationDeg { get; init; }

    /// <summary>Cartesian x coordinate in parsecs.</summary>
    public double X { get; init; }

    /// <summary>Cartesian y coordinate in parsecs.</summary>
    public double Y { get; init; }

    /// <summary>Cartesian z coordinate in parsecs.</summary>
    public double Z { get; init; }

    /// <summary>Distance from the Sun in light years.</summary>
    public double DistanceLightYears => DistanceParsecs * LightYearsPerParsec;

    /// <summary>True when the star has a genuine proper name.</summary>
    public bool HasProperName => !string.IsNullOrWhiteSpace(ProperName);

    /// <summary>
    /// The name to display: the proper name if one exists, otherwise a catalogue designation
    /// generated from the Bayer / Flamsteed / Hipparcos / Gliese data, falling back to the HYG id.
    /// </summary>
    public string DisplayName => HasProperName ? ProperName!.Trim() : GenerateCatalogueName();

    /// <summary>
    /// Builds a designation for a star that has no proper name. Catalogue data is preferred so the
    /// generated name stays stable and traceable; the HYG id is used only as a last resort.
    /// </summary>
    private string GenerateCatalogueName()
    {
        if (!string.IsNullOrWhiteSpace(Bayer) && !string.IsNullOrWhiteSpace(Constellation))
        {
            return $"{GreekLetter(Bayer)} {Constellation}";
        }

        if (!string.IsNullOrWhiteSpace(Flamsteed) && !string.IsNullOrWhiteSpace(Constellation))
        {
            return $"{Flamsteed} {Constellation}";
        }

        if (!string.IsNullOrWhiteSpace(VariableDesignation) && !string.IsNullOrWhiteSpace(Constellation))
        {
            return $"{VariableDesignation} {Constellation}";
        }

        if (!string.IsNullOrWhiteSpace(HipparcosId))
        {
            return $"HIP {HipparcosId}";
        }

        if (!string.IsNullOrWhiteSpace(GlieseId))
        {
            return GlieseId!;
        }

        if (!string.IsNullOrWhiteSpace(HenryDraperId))
        {
            return $"HD {HenryDraperId}";
        }

        return $"HYG {Id}";
    }

    private static string GreekLetter(string bayer)
    {
        var parts = bayer.Split('-', StringSplitOptions.RemoveEmptyEntries);
        var letter = GreekLetters.TryGetValue(parts[0], out var greek) ? greek : parts[0];

        if (parts.Length > 1 && int.TryParse(parts[1], out var component) && component > 0)
        {
            var superscript = new string(
                component.ToString().Select(d => SuperscriptDigits.GetValueOrDefault(d, d)).ToArray());
            return letter + superscript;
        }

        return letter;
    }
}
