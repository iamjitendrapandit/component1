using StarChart.Models;
using StarChart.Navigation;

namespace StarChart.Tests;

/// <summary>Tests for star-to-star distance and angular separation.</summary>
public class StarMeasurementTests
{
    private static Star Make(int id, string name, double x, double y, double z) => new()
    {
        Id = id,
        ProperName = name,
        X = x,
        Y = y,
        Z = z,
        SpectralType = "G2V",
        ApparentMagnitude = 1,
        DistanceParsecs = Math.Sqrt(x * x + y * y + z * z),
    };

    private static readonly Star Origin = Make(0, "Sol", 0, 0, 0);
    private static readonly Star OneParsec = Make(1, "Close", 1, 0, 0);
    private static readonly Star TwoParsecs = Make(2, "Far", 2, 0, 0);
    private static readonly Star Up = Make(3, "Up", 0, 1, 0);

    /// <summary>Distance is the straight-line 3D separation in light years.</summary>
    [Fact]
    public void DistanceLightYears_IsStraightLine()
    {
        Assert.Equal(Star.LightYearsPerParsec, StarMeasurement.DistanceLightYears(Origin, OneParsec), 4);
        Assert.Equal(2 * Star.LightYearsPerParsec, StarMeasurement.DistanceLightYears(Origin, TwoParsecs), 4);
    }

    /// <summary>The same star is zero distance away.</summary>
    [Fact]
    public void DistanceLightYears_SameStarIsZero()
    {
        Assert.Equal(0, StarMeasurement.DistanceLightYears(OneParsec, OneParsec), 6);
    }

    /// <summary>Perpendicular directions are ninety degrees apart from the Sun.</summary>
    [Fact]
    public void AngularSeparation_PerpendicularIsNinety()
    {
        Assert.Equal(90, StarMeasurement.AngularSeparationDegrees(OneParsec, Up), 4);
    }

    /// <summary>Stars on the same ray have zero angular separation.</summary>
    [Fact]
    public void AngularSeparation_SameDirectionIsZero()
    {
        Assert.Equal(0, StarMeasurement.AngularSeparationDegrees(OneParsec, TwoParsecs), 4);
    }

    /// <summary>Opposite directions are 180 degrees apart.</summary>
    [Fact]
    public void AngularSeparation_OppositeIsOneEighty()
    {
        var opposite = Make(4, "Opposite", -1, 0, 0);

        Assert.Equal(180, StarMeasurement.AngularSeparationDegrees(OneParsec, opposite), 4);
    }

    /// <summary>A star at the origin has no direction, so the angle is safely zero.</summary>
    [Fact]
    public void AngularSeparation_OriginIsSafe()
    {
        Assert.Equal(0, StarMeasurement.AngularSeparationDegrees(Origin, OneParsec));
        Assert.Equal(0, StarMeasurement.AngularSeparationDegrees(Origin, Origin));
    }

    /// <summary>A pair is built with display names and both measurements.</summary>
    [Fact]
    public void Between_BuildsPair()
    {
        var stars = new[] { Origin, OneParsec, Up };

        var pair = StarMeasurement.Between(stars, 1, 2);

        Assert.NotNull(pair);
        Assert.Equal(1, pair.Value.FirstIndex);
        Assert.Equal("Close", pair.Value.FirstName);
        Assert.Equal(2, pair.Value.SecondIndex);
        Assert.Equal("Up", pair.Value.SecondName);
        Assert.Equal(Math.Sqrt(2) * Star.LightYearsPerParsec, pair.Value.DistanceLightYears, 4);
        Assert.Equal(90, pair.Value.AngularSeparationDegrees, 4);
    }

    /// <summary>Same, negative or out-of-range indexes produce no pair.</summary>
    [Theory]
    [InlineData(0, 0)]
    [InlineData(-1, 1)]
    [InlineData(1, -1)]
    [InlineData(0, 99)]
    [InlineData(99, 0)]
    public void Between_RejectsInvalidPairs(int first, int second)
    {
        var stars = new[] { Origin, OneParsec };

        Assert.Null(StarMeasurement.Between(stars, first, second));
    }
}
