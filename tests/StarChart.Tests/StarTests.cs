using StarChart.Models;

namespace StarChart.Tests;

/// <summary>Tests for <see cref="Star"/>, including generated catalogue names and unit conversions.</summary>
public class StarTests
{
    /// <summary>A star with a proper name displays that name rather than a catalogue designation.</summary>
    [Fact]
    public void DisplayName_UsesProperName_WhenPresent()
    {
        var star = new Star { Id = 1, ProperName = "Sirius", DistanceParsecs = 2.64 };

        Assert.Equal("Sirius", star.DisplayName);
        Assert.True(star.HasProperName);
    }

    /// <summary>Whitespace-only proper names count as absent.</summary>
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void HasProperName_IsFalse_ForBlankNames(string name)
    {
        var star = new Star { Id = 2, ProperName = name, HipparcosId = "123" };

        Assert.False(star.HasProperName);
        Assert.Equal("HIP 123", star.DisplayName);
    }

    /// <summary>Bayer designation plus constellation is converted to a Greek-letter designation.</summary>
    [Fact]
    public void DisplayName_GeneratesBayerDesignation()
    {
        var star = new Star { Id = 3, Bayer = "Alp-2", Constellation = "Cen" };

        Assert.Equal("α² Cen", star.DisplayName);
    }

    /// <summary>Bayer designations without a component number generate a bare Greek letter.</summary>
    [Fact]
    public void DisplayName_GeneratesBayerDesignation_WithoutComponentNumber()
    {
        var star = new Star { Id = 4, Bayer = "Eps", Constellation = "Ind" };

        Assert.Equal("ε Ind", star.DisplayName);
    }

    /// <summary>Flamsteed number plus constellation is used when there is no Bayer data.</summary>
    [Fact]
    public void DisplayName_GeneratesFlamsteedDesignation()
    {
        var star = new Star { Id = 5, Flamsteed = "52", Constellation = "Cet" };

        Assert.Equal("52 Cet", star.DisplayName);
    }

    /// <summary>Hipparcos number is used when neither Bayer nor Flamsteed data is available.</summary>
    [Fact]
    public void DisplayName_FallsBackToHipparcos()
    {
        var star = new Star { Id = 6, HipparcosId = "70890", GlieseId = "Gl 551" };

        Assert.Equal("HIP 70890", star.DisplayName);
    }

    /// <summary>Gliese designation is used when only Gliese data is available.</summary>
    [Fact]
    public void DisplayName_FallsBackToGliese()
    {
        var star = new Star { Id = 7, GlieseId = "Gl 65A" };

        Assert.Equal("Gl 65A", star.DisplayName);
    }

    /// <summary>The HYG id is the last resort when no catalogue designation exists at all.</summary>
    [Fact]
    public void DisplayName_FallsBackToHygId()
    {
        var star = new Star { Id = 118079 };

        Assert.Equal("HYG 118079", star.DisplayName);
    }

    /// <summary>Bayer data without a constellation falls through to the next available designation.</summary>
    [Fact]
    public void DisplayName_IgnoresBayer_WhenConstellationMissing()
    {
        var star = new Star { Id = 8, Bayer = "Alp", HipparcosId = "42" };

        Assert.Equal("HIP 42", star.DisplayName);
    }

    /// <summary>Distances in parsecs convert to light years using the HYG convention.</summary>
    [Fact]
    public void DistanceLightYears_ConvertsParsecs()
    {
        var star = new Star { Id = 9, DistanceParsecs = 10 };

        Assert.Equal(32.6156, star.DistanceLightYears, 4);
    }

    /// <summary>Variable-star designations produce names such as "RR Lyr".</summary>
    [Fact]
    public void DisplayName_GeneratesVariableStarDesignation()
    {
        var star = new Star { Id = 10, VariableDesignation = "RR", Constellation = "Lyr", HipparcosId = "95497" };

        Assert.Equal("RR Lyr", star.DisplayName);
    }

    /// <summary>The Henry Draper number is used when no closer designation exists.</summary>
    [Fact]
    public void DisplayName_FallsBackToHenryDraper()
    {
        var star = new Star { Id = 11, HenryDraperId = "224930" };

        Assert.Equal("HD 224930", star.DisplayName);
    }
}
