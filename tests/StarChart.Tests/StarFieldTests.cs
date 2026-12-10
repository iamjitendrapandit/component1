using System.Numerics;
using Raylib_cs;
using StarChart.Models;
using StarChart.Rendering;

namespace StarChart.Tests;

/// <summary>Tests for <see cref="StarField"/> construction, sizing and label selection.</summary>
public class StarFieldTests
{
    private const string Header =
        "id,proper,hip,gl,spect,dist_pc,mag,ci,ra_deg,dec_deg,x_pc,y_pc,z_pc,constellation,bayer,flamsteed";

    private static StarCollection Collection(params string[] rows) =>
        StarCollection.FromCsv(new StringReader(string.Join("\n", new[] { Header }.Concat(rows))));

    private static StarField Field() => new(Collection(
        "0,Sol,,,G2V,0.0,-26.7,0.656,0,0,0,0,0,,,",
        "1,Sirius,,,A1V,2.64,-1.46,0.0,0,0,2.64,0,0,CMa,,",
        "2,,,Gl 65A,M5V,2.0,9.0,1.8,0,0,0,2,0,Cet,,"));

    /// <summary>Every star gets a position, colour and size.</summary>
    [Fact]
    public void Constructor_BuildsAllStars()
    {
        var field = Field();

        Assert.Equal(3, field.StarCount);
        Assert.Equal(2, field.NamedCount);
        Assert.Equal(new Vector3(2.64f, 0, 0), field.PositionOf(1));
    }

    /// <summary>Filtering by proper name changes the number of visible stars.</summary>
    [Fact]
    public void VisibleCount_RespectsFilter()
    {
        var field = Field();

        Assert.Equal(3, field.VisibleCount(includeUnnamed: true));
        Assert.Equal(2, field.VisibleCount(includeUnnamed: false));
    }

    /// <summary>Brighter stars are drawn larger.</summary>
    [Fact]
    public void SizeForMagnitude_BrighterIsLarger()
    {
        Assert.True(StarField.SizeForMagnitude(-1.5) > StarField.SizeForMagnitude(6));
        Assert.True(StarField.SizeForMagnitude(6) > StarField.SizeForMagnitude(11));
    }

    /// <summary>Sizes stay positive for absurd magnitudes.</summary>
    [Theory]
    [InlineData(-30)]
    [InlineData(100)]
    public void SizeForMagnitude_IsAlwaysPositive(double magnitude)
    {
        Assert.True(StarField.SizeForMagnitude(magnitude) > 0);
    }

    /// <summary>Colours follow spectral class: the G star is warm, the A star is not.</summary>
    [Fact]
    public void ColourOf_FollowsSpectralClass()
    {
        var field = Field();

        Assert.True(field.ColourOf(0).R >= field.ColourOf(0).B); // G2V
        Assert.True(field.ColourOf(1).B >= field.ColourOf(1).R); // A1V
    }

    /// <summary>A camera looking at a named star projects a label for it.</summary>
    [Fact]
    public void SelectLabels_FindsStarInView()
    {
        var field = Field();
        var camera = new Camera3D
        {
            Position = new Vector3(0, 0, 12),
            Target = Vector3.Zero,
            Up = Vector3.UnitY,
            FovY = 60,
        };

        var labels = field.SelectLabels(camera, 1440, 900);

        Assert.Contains(labels, l => l.Index == 0);
    }

    /// <summary>A camera looking away from the stars projects no labels.</summary>
    [Fact]
    public void SelectLabels_ReturnsNothingWhenLookingAway()
    {
        var field = Field();
        var camera = new Camera3D
        {
            Position = new Vector3(0, 0, 12),
            Target = new Vector3(0, 0, 100),
            Up = Vector3.UnitY,
            FovY = 60,
        };

        Assert.Empty(field.SelectLabels(camera, 1440, 900));
    }

    /// <summary>Labels that would overlap an already-placed label are skipped.</summary>
    [Fact]
    public void SelectLabels_AvoidsOverlappingLabels()
    {
        var field = new StarField(Collection(
            "1,Alpha,,,G2V,1,0,,0,0,0,0,0,,,",
            "2,Beta,,,G2V,1,0,,0,0,0,0,0,,,"));
        var camera = new Camera3D
        {
            Position = new Vector3(0, 0, 10),
            Target = Vector3.Zero,
            Up = Vector3.UnitY,
            FovY = 60,
        };

        var labels = field.SelectLabels(camera, 1440, 900);

        Assert.Single(labels);
    }

    /// <summary>Labels are only produced for named stars.</summary>
    [Fact]
    public void SelectLabels_OnlyLabelsNamedStars()
    {
        var field = Field();
        var camera = new Camera3D
        {
            Position = new Vector3(0, 0, 30),
            Target = Vector3.Zero,
            Up = Vector3.UnitY,
            FovY = 60,
        };

        var labels = field.SelectLabels(camera, 1440, 900);

        Assert.DoesNotContain(labels, l => l.Index == 2);
    }

    /// <summary>Twinkle stays subtle and actually varies over time.</summary>
    [Fact]
    public void TwinkleFactor_StaysSubtleAndVaries()
    {
        var field = Field();
        var values = Enumerable.Range(0, 60)
            .Select(step => field.TwinkleFactor(0, step * 0.1f))
            .ToArray();

        Assert.All(values, value => Assert.InRange(value, 0.8f, 1.2f));
        Assert.True(values.Distinct().Count() > 5);
    }

    /// <summary>Fainter stars twinkle more than bright ones, which stay steadier.</summary>
    [Fact]
    public void TwinkleFactor_FaintStarsVaryMoreThanBrightOnes()
    {
        var field = Field();
        float Spread(int index) =>
            Enumerable.Range(0, 120).Select(s => field.TwinkleFactor(index, s * 0.05f)).Max()
            - Enumerable.Range(0, 120).Select(s => field.TwinkleFactor(index, s * 0.05f)).Min();

        Assert.True(Spread(2) > Spread(0));
    }
}
