using System.Numerics;
using StarChart.Models;
using StarChart.Navigation;

namespace StarChart.Tests;

/// <summary>Tests for the local star list and the bearing / path maths.</summary>
public class NavigationTests
{
    private const string Header =
        "id,proper,hip,gl,hd,spect,dist_pc,mag,ci,ra_deg,dec_deg,x_pc,y_pc,z_pc,constellation,bayer,flamsteed,var";

    private static StarCollection Collection(params string[] rows) =>
        StarCollection.FromCsv(new StringReader(string.Join("\n", new[] { Header }.Concat(rows))));

    private static StarCollection Sample() => Collection(
        "0,Sol,,,,G2V,0.0,-26.7,0.656,0,0,0,0,0,,,,",
        "1,Close,,,,K2V,1.0,6.0,1.0,0,0,1,0,0,,,,",
        "2,Mid,,,,G2V,3.0,5.0,0.6,0,0,3,0,0,,,,",
        "3,High,,,,A1V,5.0,2.0,0.0,0,0,0,5,0,,,,",
        "4,Far,,,,M5V,10.0,9.0,1.8,0,0,0,0,10,,,,");

    /// <summary>Neighbours are ordered by distance from the focus.</summary>
    [Fact]
    public void Nearest_OrdersByDistance()
    {
        var list = StarNeighbourhood.Nearest(Sample(), Vector3.Zero, 7);

        Assert.Equal(
            new[] { "Close", "Mid", "High", "Far" },
            list.Select(n => n.Name).ToArray());
    }

    /// <summary>The focus star itself never appears in its own neighbourhood.</summary>
    [Fact]
    public void Nearest_ExcludesFocusStar()
    {
        var list = StarNeighbourhood.Nearest(Sample(), new Vector3(1, 0, 0), 7);

        Assert.DoesNotContain(list, n => n.Name == "Close");
        Assert.Equal("Sol", list[0].Name);
    }

    /// <summary>The list respects the requested count.</summary>
    [Fact]
    public void Nearest_RespectsCount()
    {
        Assert.Equal(2, StarNeighbourhood.Nearest(Sample(), Vector3.Zero, 2).Count);
        Assert.Empty(StarNeighbourhood.Nearest(Sample(), Vector3.Zero, 0));
    }

    /// <summary>Distances are reported in light years.</summary>
    [Fact]
    public void Nearest_ReportsLightYears()
    {
        var closest = StarNeighbourhood.Nearest(Sample(), Vector3.Zero, 1)[0];

        Assert.Equal(1.0 * Star.LightYearsPerParsec, closest.DistanceLightYears, 3);
    }

    /// <summary>Bearing is measured from +X towards +Z and wrapped to 0–360.</summary>
    [Theory]
    [InlineData(1f, 0f, 0f, 0.0)]
    [InlineData(0f, 0f, 1f, 90.0)]
    [InlineData(-1f, 0f, 0f, 180.0)]
    [InlineData(0f, 0f, -1f, 270.0)]
    [InlineData(1f, 0f, 1f, 45.0)]
    public void Bearing_IsMeasuredFromPositiveX(float x, float y, float z, double expected)
    {
        Assert.Equal(expected, FlightMath.BearingDegrees(new Vector3(x, y, z)), 3);
    }

    /// <summary>Path is the elevation above the horizontal plane, in −90 to +90 degrees.</summary>
    [Theory]
    [InlineData(1f, 1f, 0f, 45.0)]
    [InlineData(0f, 1f, 0f, 90.0)]
    [InlineData(1f, -1f, 0f, -45.0)]
    [InlineData(1f, 0f, 0f, 0.0)]
    public void Path_IsElevation(float x, float y, float z, double expected)
    {
        Assert.Equal(expected, FlightMath.PathDegrees(new Vector3(x, y, z)), 3);
    }

    /// <summary>A zero-length direction has no meaningful angles but must not produce NaN.</summary>
    [Fact]
    public void Angles_AreSafeAtZeroLength()
    {
        Assert.Equal(0.0, FlightMath.PathDegrees(Vector3.Zero));
        Assert.False(double.IsNaN(FlightMath.BearingDegrees(Vector3.Zero)));
    }

    /// <summary>Distances between two points convert parsecs to light years.</summary>
    [Fact]
    public void DistanceLightYears_ConvertsParsecs()
    {
        Assert.Equal(Star.LightYearsPerParsec, FlightMath.DistanceLightYears(Vector3.Zero, new Vector3(1, 0, 0)), 3);
        Assert.Equal(30.0 * Star.LightYearsPerParsec, FlightMath.DistanceLightYears(Vector3.Zero, new Vector3(0, 0, 30)), 3);
    }
}
