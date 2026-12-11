using System.Globalization;
using System.Text;
using StarChart.Models;

namespace StarChart.Navigation;

/// <summary>One search result: the star's index, its display name, and context for the list row.</summary>
public sealed record SearchHit(int Index, string Name, string Detail, int Score, double Magnitude);

/// <summary>
/// Free-text search over the loaded catalogue. Matches proper names, generated designations,
/// Greek-letter Bayer names ("alpha cma"), catalogue numbers (HIP / HD / Gliese), Flamsteed
/// numbers and constellations. Results are ranked by field importance, match type and brightness.
/// </summary>
public static class StarSearch
{
    private const int NameWeight = 0;
    private const int CatalogueWeight = 20;
    private const int ConstellationWeight = 60;

    private static readonly Dictionary<string, string> BayerGlyphMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Alp"] = "α", ["Bet"] = "β", ["Gam"] = "γ", ["Del"] = "δ", ["Eps"] = "ε",
        ["Zet"] = "ζ", ["Eta"] = "η", ["The"] = "θ", ["Iot"] = "ι", ["Kap"] = "κ",
        ["Lam"] = "λ", ["Mu"] = "μ", ["Nu"] = "ν", ["Xi"] = "ξ", ["Omi"] = "ο",
        ["Pi"] = "π", ["Rho"] = "ρ", ["Sig"] = "σ", ["Tau"] = "τ", ["Ups"] = "υ",
        ["Phi"] = "φ", ["Chi"] = "χ", ["Psi"] = "ψ", ["Ome"] = "ω",
    };

    private static readonly Dictionary<string, string> BayerWordMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Alp"] = "alpha", ["Bet"] = "beta", ["Gam"] = "gamma", ["Del"] = "delta",
        ["Eps"] = "epsilon", ["Zet"] = "zeta", ["Eta"] = "eta", ["The"] = "theta",
        ["Iot"] = "iota", ["Kap"] = "kappa", ["Lam"] = "lambda", ["Mu"] = "mu",
        ["Nu"] = "nu", ["Xi"] = "xi", ["Omi"] = "omicron", ["Pi"] = "pi",
        ["Rho"] = "rho", ["Sig"] = "sigma", ["Tau"] = "tau", ["Ups"] = "upsilon",
        ["Phi"] = "phi", ["Chi"] = "chi", ["Psi"] = "psi", ["Ome"] = "omega",
    };

    /// <summary>
    /// Returns up to <paramref name="limit"/> stars matching <paramref name="query"/>, best match
    /// first. An empty or whitespace-only query returns no results.
    /// </summary>
    public static IReadOnlyList<SearchHit> Search(
        IReadOnlyList<Star> stars, string? query, int limit = 8)
    {
        if (limit <= 0 || stars.Count == 0)
        {
            return Array.Empty<SearchHit>();
        }

        var needle = Normalise(query);
        if (needle.Length == 0)
        {
            return Array.Empty<SearchHit>();
        }

        var hits = new List<SearchHit>();
        for (var i = 0; i < stars.Count; i++)
        {
            var star = stars[i];
            var score = Score(star, needle);
            if (score < 0)
            {
                continue;
            }

            hits.Add(new SearchHit(
                i,
                star.DisplayName,
                Detail(star),
                score,
                star.ApparentMagnitude));
        }

        return hits
            .OrderBy(hit => hit.Score)
            .ThenBy(hit => hit.Magnitude)
            .ThenBy(hit => hit.Name, StringComparer.OrdinalIgnoreCase)
            .Take(Math.Min(limit, 20))
            .ToArray();
    }

    private static int Score(Star star, string needle)
    {
        var best = int.MaxValue;

        // Proper names and generated designations. The display name also covers Bayer/Flamsteed
        // forms such as "α CMa", so searching the glyph works too.
        Consider(star.ProperName, needle, NameWeight, ref best);
        Consider(star.DisplayName, needle, NameWeight, ref best);
        Consider(BayerSearchText(star), needle, NameWeight, ref best);

        // Flamsteed + constellation ("52 Ori") and the variable designation ("RR Lyr").
        if (!string.IsNullOrWhiteSpace(star.Flamsteed) && !string.IsNullOrWhiteSpace(star.Constellation))
        {
            Consider($"{star.Flamsteed} {star.Constellation}", needle, CatalogueWeight, ref best);
        }

        if (!string.IsNullOrWhiteSpace(star.VariableDesignation) && !string.IsNullOrWhiteSpace(star.Constellation))
        {
            Consider($"{star.VariableDesignation} {star.Constellation}", needle, CatalogueWeight, ref best);
        }

        // Catalogue identifiers, with and without their prefix, so "32349" and "HIP 32349"
        // both work.
        if (!string.IsNullOrWhiteSpace(star.HipparcosId))
        {
            Consider($"HIP {star.HipparcosId}", needle, CatalogueWeight, ref best);
            Consider(star.HipparcosId, needle, CatalogueWeight + 2, ref best);
        }

        if (!string.IsNullOrWhiteSpace(star.GlieseId))
        {
            Consider(star.GlieseId, needle, CatalogueWeight, ref best);
        }

        if (!string.IsNullOrWhiteSpace(star.HenryDraperId))
        {
            Consider($"HD {star.HenryDraperId}", needle, CatalogueWeight + 3, ref best);
            Consider(star.HenryDraperId, needle, CatalogueWeight + 5, ref best);
        }

        // Constellation-only searches are common ("Orion", "Cen"), but a one- or two-letter query
        // would match almost every star, so require at least three characters.
        if (needle.Length >= 3 && !string.IsNullOrWhiteSpace(star.Constellation))
        {
            Consider(star.Constellation, needle, ConstellationWeight, ref best);
        }

        return best == int.MaxValue ? -1 : best;
    }

    /// <summary>
    /// Scores one candidate string: exact match beats prefix, which beats a word prefix, which
    /// beats an interior match. <paramref name="best"/> keeps the lowest score seen.
    /// </summary>
    private static void Consider(string? text, string needle, int weight, ref int best)
    {
        var candidate = Normalise(text);
        if (candidate.Length == 0)
        {
            return;
        }

        int offset;
        if (candidate == needle)
        {
            offset = 0;
        }
        else if (candidate.StartsWith(needle, StringComparison.Ordinal))
        {
            offset = 1;
        }
        else if (candidate.Contains($" {needle}", StringComparison.Ordinal))
        {
            offset = 2;
        }
        else if (candidate.Contains(needle, StringComparison.Ordinal))
        {
            offset = 3;
        }
        else
        {
            return;
        }

        best = Math.Min(best, weight + offset);
    }

    private static string BayerSearchText(Star star)
    {
        if (string.IsNullOrWhiteSpace(star.Bayer))
        {
            return string.Empty;
        }

        var parts = star.Bayer.Split('-', StringSplitOptions.RemoveEmptyEntries);
        var word = BayerWordMap.TryGetValue(parts[0], out var mappedWord) ? mappedWord : parts[0];
        var glyph = BayerGlyphMap.TryGetValue(parts[0], out var mappedGlyph) ? mappedGlyph : parts[0];
        var component = parts.Length > 1 ? $" {parts[1]}" : string.Empty;
        var constellation = string.IsNullOrWhiteSpace(star.Constellation)
            ? string.Empty
            : $" {star.Constellation}";

        // Support both "alpha cma" and the glyph form "α CMa", because the chart labels unnamed
        // Bayer stars with the glyph.
        return $"{word}{component}{constellation} {glyph}{component}{constellation}";
    }

    private static string Detail(Star star)
    {
        var spectral = string.IsNullOrWhiteSpace(star.SpectralType) ? "unknown type" : star.SpectralType.Trim();
        var constellation = string.IsNullOrWhiteSpace(star.Constellation)
            ? string.Empty
            : $" · {star.Constellation}";
        return $"{spectral} · {star.DistanceLightYears:0.#} ly{constellation}";
    }

    /// <summary>Lower-cases, trims, collapses whitespace and strips accents for comparison.</summary>
    internal static string Normalise(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var decomposed = text.Trim().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        var lastWasSpace = false;

        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            var lowered = char.ToLowerInvariant(character);
            if (char.IsWhiteSpace(lowered))
            {
                if (builder.Length > 0 && !lastWasSpace)
                {
                    builder.Append(' ');
                }

                lastWasSpace = true;
                continue;
            }

            builder.Append(lowered);
            lastWasSpace = false;
        }

        return builder.ToString().TrimEnd();
    }
}
