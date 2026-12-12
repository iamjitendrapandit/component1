using System.Numerics;
using StarChart.Models;
using StarChart.Navigation;

namespace StarChart.Tests;

/// <summary>Tests for the minimap projection and camera-heading helpers.</summary>
public class StarMapTests
{
    /// <summary>The focus projects to the centre of the map.</summary>
    [Fact]
    public void ProjectLightYears_FocusIsOrigin()
    {
        Assert.Equal(Vector2.Zero, StarMap.ProjectLightYears(new Vector3(4, 9, -2), new Vector3(4, 9, -2), 3f));
    }

    /// <summary>+X maps to the right and +Z maps down, in light years.</summary>
    [Fact]
    public void ProjectLightYears_UsesEquatorialPlane()
    {
        var focus = new Vector3(1, 2, 3);
        var right = StarMap.ProjectLightYears(focus + new Vector3(1, 0, 0), focus, 4f);
        var down = StarMap.ProjectLightYears(focus + new Vector3(0, 0, 1), focus, 4f);

        Assert.Equal((float)Star.LightYearsPerParsec * 4f, right.X, 4);
        Assert.Equal(0f, right.Y, 4);
        Assert.Equal(0f, down.X, 4);
        Assert.Equal((float)Star.LightYearsPerParsec * 4f, down.Y, 4);
    }

    /// <summary>Scale is pixels per light year.</summary>
    [Theory]
    [InlineData(100f, 25f, 4f)]
    [InlineData(50f, 10f, 5f)]
    [InlineData(100f, 0f, 0f)]
    public void ScaleFor_DividesRadiusByRange(float radius, float range, float expected)
    {
        Assert.Equal(expected, StarMap.ScaleFor(radius, range), 4);
    }

    /// <summary>Horizontal distance ignores the vertical coordinate.</summary>
    [Fact]
    public void HorizontalDistanceLightYears_IgnoresY()
    {
        var focus = new Vector3(0, 0, 0);
        var a = StarMap.HorizontalDistanceLightYears(new Vector3(1, 100, 0), focus);
        var b = StarMap.HorizontalDistanceLightYears(new Vector3(1, -100, 0), focus);

        Assert.Equal(Star.LightYearsPerParsec, a, 4);
        Assert.Equal(a, b, 4);
    }

    /// <summary>Headings are normalised and ignore the vertical component.</summary>
    [Fact]
    public void Heading_NormalisesAndIgnoresY()
    {
        var heading = StarMap.Heading(new Vector3(3, 99, 4));

        Assert.Equal(0.6f, heading.X, 4);
        Assert.Equal(0.8f, heading.Y, 4);
    }

    /// <summary>A zero heading falls back to a valid direction instead of NaN.</summary>
    [Fact]
    public void Heading_ZeroFallsBack()
    {
        var heading = StarMap.Heading(Vector3.Zero);

        Assert.Equal(new Vector2(0, -1), heading);
        Assert.False(float.IsNaN(heading.X) || float.IsNaN(heading.Y));
    }

    /// <summary>Points outside the circle are moved onto its rim, keeping direction.</summary>
    [Fact]
    public void ClampToCircle_KeepsDirectionAndRadius()
    {
        var inside = new Vector2(3, 4);
        var outside = new Vector2(30, 40);

        Assert.Equal(inside, StarMap.ClampToCircle(inside, 10f));
        var clamped = StarMap.ClampToCircle(outside, 10f);
        Assert.Equal(10f, clamped.Length(), 4);
        Assert.Equal(0.6f, clamped.X / 10f, 4);
        Assert.Equal(0.8f, clamped.Y / 10f, 4);
    }

    /// <summary>The map origin clamps safely.</summary>
    [Fact]
    public void ClampToCircle_OriginIsSafe()
    {
        Assert.Equal(Vector2.Zero, StarMap.ClampToCircle(Vector2.Zero, 10f));
    }
}
