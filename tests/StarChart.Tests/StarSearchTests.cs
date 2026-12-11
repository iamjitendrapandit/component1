using StarChart.Models;
using StarChart.Navigation;

namespace StarChart.Tests;

/// <summary>Tests for catalogue search: name forms, identifiers, ranking and limits.</summary>
public class StarSearchTests
{
    private static Star Make(
        int id,
        string? proper = null,
        string? bayer = null,
        string? constellation = null,
        string? hip = null,
        string? gliese = null,
        string? draper = null,
        string? flamsteed = null,
        string? variable = null,
        string spectral = "G2V",
        double magnitude = 5.0,
        double distance = 10.0) => new()
    {
        Id = id,
        ProperName = proper,
        Bayer = bayer,
        Constellation = constellation,
        HipparcosId = hip,
        GlieseId = gliese,
        HenryDraperId = draper,
        Flamsteed = flamsteed,
        VariableDesignation = variable,
        SpectralType = spectral,
        ApparentMagnitude = magnitude,
        DistanceParsecs = distance,
    };

    private static readonly Star[] Catalogue =
    {
        Make(0, "Sol", spectral: "G2V", magnitude: -26.7, distance: 0),
        Make(1, "Sirius", "Alp", "CMa", "32349", "Gl 244A", "48915", "9", spectral: "A0m", magnitude: -1.44, distance: 2.64),
        Make(2, "Sirius B", "Alp", "CMa", spectral: "DA2", magnitude: 8.4, distance: 2.64),
        Make(3, "Rigil Kentaurus", "Alp", "Cen", "71683", "Gl 559A", "128620", spectral: "G2V", magnitude: -0.01, distance: 1.34),
        Make(4, "Vega", "Alp", "Lyr", "91262", "Gl 721", "172167", "3", spectral: "A0V", magnitude: 0.03, distance: 7.68),
        Make(5, "Alphä", spectral: "K0V", magnitude: 6.0),
        Make(6, null, flamsteed: "52", constellation: "Ori", spectral: "A5V", magnitude: 4.0),
        Make(7, null, variable: "RR", constellation: "Lyr", spectral: "M5", magnitude: 9.0),
        Make(8, "Barnard's Star", hip: "87937", gliese: "Gl 699", spectral: "sdM4", magnitude: 9.5, distance: 1.82),
        Make(9, null, hip: "99999", constellation: "Cen", spectral: "K1V", magnitude: 7.0),
    };

    private static IReadOnlyList<SearchHit> Search(string query, int limit = 8) =>
        StarSearch.Search(Catalogue, query, limit);

    /// <summary>A proper name finds the star, case-insensitively and with surrounding spaces.</summary>
    [Theory]
    [InlineData("sirius")]
    [InlineData("SIRIUS")]
    [InlineData("  Sirius  ")]
    public void Search_MatchesProperName(string query)
    {
        var hit = Search(query)[0];

        Assert.Equal("Sirius", hit.Name);
        Assert.Equal(1, hit.Index);
    }

    /// <summary>Exact names rank ahead of names that merely start with the query.</summary>
    [Fact]
    public void Search_ExactNameRanksFirst()
    {
        var names = Search("sirius").Select(hit => hit.Name).ToArray();

        Assert.Equal("Sirius", names[0]);
        Assert.Contains("Sirius B", names);
    }

    /// <summary>Prefix and interior matches both work.</summary>
    [Theory]
    [InlineData("sir")]
    [InlineData("iriu")]
    public void Search_MatchesNameFragments(string query)
    {
        Assert.Equal("Sirius", Search(query)[0].Name);
    }

    /// <summary>The Greek-letter Bayer form can be typed as a word.</summary>
    [Theory]
    [InlineData("alpha cma")]
    [InlineData("α cma")]
    [InlineData("alpha cm")]
    public void Search_MatchesBayerDesignation(string query)
    {
        Assert.Equal("Sirius", Search(query)[0].Name);
    }

    /// <summary>Hipparcos numbers work with or without the catalogue prefix.</summary>
    [Theory]
    [InlineData("HIP 32349")]
    [InlineData("hip 32349")]
    [InlineData("32349")]
    public void Search_MatchesHipparcosId(string query)
    {
        Assert.Equal("Sirius", Search(query)[0].Name);
    }

    /// <summary>Gliese and Henry Draper identifiers are searchable.</summary>
    [Theory]
    [InlineData("Gl 244A", "Sirius")]
    [InlineData("HD 48915", "Sirius")]
    [InlineData("Gl 699", "Barnard's Star")]
    public void Search_MatchesCatalogueIds(string query, string expected)
    {
        Assert.Equal(expected, Search(query)[0].Name);
    }

    /// <summary>Flamsteed and variable designations combine with the constellation.</summary>
    [Theory]
    [InlineData("52 Ori", "52 Ori")]
    [InlineData("RR Lyr", "RR Lyr")]
    public void Search_MatchesDesignations(string query, string expected)
    {
        Assert.Equal(expected, Search(query)[0].Name);
    }

    /// <summary>A constellation returns its stars; short queries do not flood results.</summary>
    [Fact]
    public void Search_MatchesConstellationOnlyWhenLongEnough()
    {
        var hits = Search("CMa");

        Assert.NotEmpty(hits);
        Assert.All(hits, hit => Assert.Contains("CMa", hit.Detail));

        // Two-letter queries only match names, not the constellation field: HIP 99999 is in Cen
        // but its name contains neither "ce" nor "cen".
        Assert.Contains(Search("Cen"), hit => hit.Name == "HIP 99999");
        Assert.DoesNotContain(Search("Ce"), hit => hit.Name == "HIP 99999");
    }

    /// <summary>Accented names compare by their base letters.</summary>
    [Fact]
    public void Search_StripsAccents()
    {
        Assert.Equal("Alphä", Search("alpha")[0].Name);
    }

    /// <summary>Results respect the requested limit.</summary>
    [Fact]
    public void Search_RespectsLimit()
    {
        Assert.Equal(2, Search("a", 2).Count);
        Assert.Empty(Search("sirius", 0));
    }

    /// <summary>Blank and unmatched queries return nothing.</summary>
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("no such star")]
    public void Search_ReturnsEmptyWhenNothingMatches(string? query)
    {
        Assert.Empty(StarSearch.Search(Catalogue, query));
    }

    /// <summary>Equal names are ordered by brightness, then name.</summary>
    [Fact]
    public void Search_TiesBreakOnMagnitude()
    {
        var stars = new[]
        {
            Make(1, "Twin", magnitude: 6.0),
            Make(2, "Twin", magnitude: 2.0),
        };

        Assert.Equal(1, StarSearch.Search(stars, "twin")[0].Index);
    }

    /// <summary>Result rows carry useful context for the search panel.</summary>
    [Fact]
    public void Search_DetailShowsTypeDistanceAndConstellation()
    {
        var detail = Search("sirius")[0].Detail;

        Assert.Contains("A0m", detail);
        Assert.Contains("ly", detail);
        Assert.Contains("CMa", detail);
    }
}
