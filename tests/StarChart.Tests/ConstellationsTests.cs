using StarChart.Data;

namespace StarChart.Tests;

/// <summary>Tests for the IAU constellation abbreviation table used by the details panel.</summary>
public class ConstellationsTests
{
    /// <summary>Common three-letter abbreviations resolve to their full IAU names.</summary>
    [Theory]
    [InlineData("CMa", "Canis Major")]
    [InlineData("Cen", "Centaurus")]
    [InlineData("UMa", "Ursa Major")]
    [InlineData("Boo", "Boötes")]
    [InlineData("psa", "Piscis Austrinus")]
    public void FullName_ResolvesAbbreviations(string abbreviation, string expected)
    {
        Assert.Equal(expected, Constellations.FullName(abbreviation));
    }

    /// <summary>Unknown, blank and null abbreviations produce no name.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Xyz")]
    public void FullName_ReturnsNull_ForUnknownInput(string? abbreviation)
    {
        Assert.Null(Constellations.FullName(abbreviation));
    }

    /// <summary>All 88 IAU constellations are present.</summary>
    [Fact]
    public void FullName_CoversEveryIauConstellation()
    {
        Assert.Equal(88, Constellations.Count);
    }
}
