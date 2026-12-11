using StarChart.Models;
using StarChart.Navigation;

namespace StarChart.Tests;

/// <summary>Tests for spectral / distance / brightness / named-only filtering.</summary>
public class StarFilterTests
{
    private const string Header =
        "id,proper,hip,gl,hd,spect,dist_pc,mag,ci,ra_deg,dec_deg,x_pc,y_pc,z_pc,constellation,bayer,flamsteed,var";

    private static StarCollection Collection(params string[] rows) =>
        StarCollection.FromCsv(new StringReader(string.Join("\n", new[] { Header }.Concat(rows))));

    private static Star Make(
        string spectral = "G2V",
        double distanceLightYears = 10,
        double magnitude = 5,
        bool named = false) => new()
    {
        Id = 1,
        ProperName = named ? "Named" : null,
        HipparcosId = named ? null : "12345",
        SpectralType = spectral,
        DistanceParsecs = distanceLightYears / Star.LightYearsPerParsec,
        ApparentMagnitude = magnitude,
    };

    /// <summary>The spectral class is the first uppercase letter, skipping lower-case prefixes.</summary>
    [Theory]
    [InlineData("G2V", 'G')]
    [InlineData("sdM4", 'M')]
    [InlineData("DA2", 'D')]
    [InlineData("C5", 'C')]
    [InlineData("K2IIIp", 'K')]
    [InlineData("A0m...", 'A')]
    [InlineData("B8V SB", 'B')]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void ClassOf_ReturnsFirstUppercaseLetter(string? spectral, char? expected)
    {
        Assert.Equal(expected, StarFilter.ClassOf(spectral));
    }

    /// <summary>The default filter is empty and matches everything.</summary>
    [Fact]
    public void Default_MatchesEveryStar()
    {
        var filter = new StarFilter();

        Assert.True(filter.IsEmpty);
        Assert.True(filter.Matches(Make()));
        Assert.True(filter.Matches(Make(spectral: "M5", distanceLightYears: 160, magnitude: 18)));
    }

    /// <summary>Distance is a maximum in light years.</summary>
    [Fact]
    public void Matches_LimitsDistance()
    {
        var filter = new StarFilter { MaxDistanceLightYears = 20 };

        Assert.True(filter.Matches(Make(distanceLightYears: 20)));
        Assert.False(filter.Matches(Make(distanceLightYears: 20.1)));
    }

    /// <summary>Magnitude is a faintness limit: larger magnitude means fainter.</summary>
    [Fact]
    public void Matches_LimitsMagnitude()
    {
        var filter = new StarFilter { MaxMagnitude = 6 };

        Assert.True(filter.Matches(Make(magnitude: 6)));
        Assert.True(filter.Matches(Make(magnitude: 2)));
        Assert.False(filter.Matches(Make(magnitude: 6.5)));
    }

    /// <summary>A spectral class keeps only that class.</summary>
    [Fact]
    public void Matches_LimitsSpectralClass()
    {
        var filter = new StarFilter { SpectralClass = 'M' };

        Assert.True(filter.Matches(Make(spectral: "M5V")));
        Assert.True(filter.Matches(Make(spectral: "sdM4")));
        Assert.False(filter.Matches(Make(spectral: "G2V")));
    }

    /// <summary>Named-only drops catalogue-designated stars.</summary>
    [Fact]
    public void Matches_NamedOnly()
    {
        var filter = new StarFilter { NamedOnly = true };

        Assert.True(filter.Matches(Make(named: true)));
        Assert.False(filter.Matches(Make(named: false)));
    }

    /// <summary>All criteria combine with AND.</summary>
    [Fact]
    public void Matches_CombinesCriteria()
    {
        var filter = new StarFilter
        {
            SpectralClass = 'G',
            MaxDistanceLightYears = 30,
            MaxMagnitude = 6,
            NamedOnly = true,
        };

        Assert.True(filter.Matches(Make(spectral: "G2V", distanceLightYears: 25, magnitude: 5, named: true)));
        Assert.False(filter.Matches(Make(spectral: "G2V", distanceLightYears: 35, magnitude: 5, named: true)));
        Assert.False(filter.Matches(Make(spectral: "G2V", distanceLightYears: 25, magnitude: 7, named: true)));
        Assert.False(filter.Matches(Make(spectral: "K2V", distanceLightYears: 25, magnitude: 5, named: true)));
        Assert.False(filter.Matches(Make(spectral: "G2V", distanceLightYears: 25, magnitude: 5, named: false)));
    }

    /// <summary>Any active criterion makes the filter non-empty.</summary>
    [Fact]
    public void IsEmpty_FalseWhenAnyCriterionIsActive()
    {
        Assert.False((new StarFilter { SpectralClass = 'G' }).IsEmpty);
        Assert.False((new StarFilter { MaxDistanceLightYears = 100 }).IsEmpty);
        Assert.False((new StarFilter { MaxMagnitude = 6 }).IsEmpty);
        Assert.False((new StarFilter { NamedOnly = true }).IsEmpty);
    }

    /// <summary>Count reports the number of matching stars and short-circuits the empty filter.</summary>
    [Fact]
    public void Count_ReturnsMatchingStars()
    {
        var stars = Collection(
            "0,Sol,,,,G2V,0.0,-26.7,0.656,0,0,0,0,0,,,,",
            "1,Named,,,,M5V,3.0,12.0,1.8,0,0,9,0,0,,,,",
            "2,,,,,K2V,40.0,6.0,1.1,0,0,0,0,19,,,,");

        Assert.Equal(3, new StarFilter().Count(stars));
        Assert.Equal(1, new StarFilter { SpectralClass = 'G' }.Count(stars));
        Assert.Equal(2, new StarFilter { NamedOnly = true }.Count(stars));
        Assert.Equal(2, new StarFilter { MaxMagnitude = 10 }.Count(stars));
        Assert.Equal(2, new StarFilter { MaxDistanceLightYears = 100 }.Count(stars));
    }
}
