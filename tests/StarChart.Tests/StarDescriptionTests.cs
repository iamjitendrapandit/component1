using StarChart.Models;

namespace StarChart.Tests;

/// <summary>Tests for the generated star descriptions shown in the details panel.</summary>
public class StarDescriptionTests
{
    /// <summary>Spectral class letters map to colour words, following the OBAFGKM sequence.</summary>
    [Theory]
    [InlineData("O5V", "blue")]
    [InlineData("B8III", "blue")]
    [InlineData("A1V", "white")]
    [InlineData("F2III-IV", "yellow-white")]
    [InlineData("G2V", "yellow")]
    [InlineData("K2IIIb", "orange")]
    [InlineData("M5Ve", "red")]
    [InlineData("DA2", "white dwarf")]
    [InlineData("C5", "carbon star")]
    [InlineData("T3", "brown dwarf")]
    public void Colour_ReadsSpectralClass(string spectralType, string expected)
    {
        Assert.Equal(expected, StarDescription.Colour(spectralType));
    }

    /// <summary>A luminosity prefix such as "sd" must not hide the real class letter.</summary>
    [Fact]
    public void Colour_IgnoresLuminosityPrefix()
    {
        Assert.Equal("red", StarDescription.Colour("sdM4"));
    }

    /// <summary>Roman numerals become luminosity descriptions, longest match first.</summary>
    [Theory]
    [InlineData("K2IIIb", "giant")]
    [InlineData("A3IV", "subgiant")]
    [InlineData("G2V", "main-sequence")]
    [InlineData("B0Ia", "supergiant")]
    [InlineData("M2Iab", "supergiant")]
    [InlineData("K5II", "bright giant")]
    [InlineData("G8VI", "subdwarf")]
    public void LuminosityClass_ReadsRomanNumeral(string spectralType, string expected)
    {
        Assert.Equal(expected, StarDescription.LuminosityClass(spectralType));
    }

    /// <summary>Combined class and luminosity read naturally, with the right article.</summary>
    [Theory]
    [InlineData("K2III", "orange giant")]
    [InlineData("A1V", "white main-sequence star")]
    [InlineData("O5V", "blue main-sequence star")]
    [InlineData("A1m", "white star")]
    [InlineData("DA2", "white dwarf")]
    [InlineData("C5", "carbon star")]
    [InlineData("T3", "brown dwarf")]
    public void Kind_CombinesColourAndClass(string spectralType, string expected)
    {
        Assert.Equal(expected, StarDescription.Kind(spectralType));
    }

    /// <summary>Unusable spectral types simply produce no kind instead of an error.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("X9")]
    public void Kind_ReturnsNull_ForUnknownTypes(string? spectralType)
    {
        Assert.Null(StarDescription.Kind(spectralType));
    }

    /// <summary>A normal star gets a full sentence with its constellation and distance.</summary>
    [Fact]
    public void Describe_UsesConstellationAndDistance()
    {
        var star = new Star
        {
            Id = 1,
            SpectralType = "K2III",
            Constellation = "Sco",
            DistanceParsecs = 19.54,
        };

        Assert.Equal(
            "An orange giant in Scorpius, 63.7 ly from the Sun.",
            StarDescription.Describe(star));
    }

    /// <summary>Sol itself is described as the Sun rather than "a star at 0 ly".</summary>
    [Fact]
    public void Describe_TreatsSolAsTheSun()
    {
        var star = new Star { Id = 0, ProperName = "Sol", SpectralType = "G2V" };

        Assert.Equal("The Sun — our own star, at the origin of the chart.", StarDescription.Describe(star));
    }

    /// <summary>When the spectral type is unknown the sentence still reads correctly.</summary>
    [Fact]
    public void Describe_HandlesMissingSpectralType()
    {
        var star = new Star
        {
            Id = 2,
            Constellation = "Cet",
            DistanceParsecs = 3.0,
        };

        Assert.Equal("A star in Cetus, 9.8 ly from the Sun.", StarDescription.Describe(star));
    }
}
