using System.Numerics;
using Raylib_cs;
using StarChart.Models;
using StarChart.Navigation;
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

    /// <summary>Stars with only a Bayer designation are labelled with a real catalogue name.</summary>
    [Fact]
    public void SelectLabels_LabelsBayerDesignatedStars()
    {
        var field = new StarField(Collection(
            "1,,,Gl 1,G2V,1,-1,,0,0,1,0,0,CMa,Alp,"));

        var camera = new Camera3D
        {
            Position = new Vector3(0, 0, 8),
            Target = Vector3.Zero,
            Up = Vector3.UnitY,
            FovY = 60,
        };

        var labels = field.SelectLabels(camera, 1440, 900);

        Assert.Single(labels);
        Assert.Equal(1, field.LabelCandidateCount);
        Assert.Equal(0, field.NamedCount);
    }

    /// <summary>Hiding unnamed stars also hides labels for Bayer-only stars.</summary>
    [Fact]
    public void SelectLabels_RespectsUnnamedFilter()
    {
        var field = new StarField(Collection(
            "1,Sirius,,,A1V,1,-1,,0,0,2,0,0,CMa,,",
            "2,,,Gl 1,G2V,1,-1,,0,0,-2,0,0,CMa,Alp,"));

        var camera = new Camera3D
        {
            Position = new Vector3(0, 0, 8),
            Target = Vector3.Zero,
            Up = Vector3.UnitY,
            FovY = 60,
        };

        var withUnnamed = field.SelectLabels(camera, 1440, 900);
        var namedOnly = field.SelectLabels(camera, 1440, 900, includeUnnamed: false);

        Assert.Contains(withUnnamed, l => l.Index == 1);
        Assert.DoesNotContain(namedOnly, l => l.Index == 1);
        Assert.Contains(namedOnly, l => l.Index == 0);
    }

    /// <summary>Picking finds the star under the cursor and ignores the rest.</summary>
    [Fact]
    public void Pick_FindsStarUnderCursor()
    {
        var field = Field();
        var camera = new Camera3D
        {
            Position = new Vector3(0, 0, 12),
            Target = Vector3.Zero,
            Up = Vector3.UnitY,
            FovY = 60,
        };

        // Sol sits at the origin, i.e. the centre of the screen.
        var picked = field.Pick(camera, new Vector2(720, 450), 1440, 900, includeUnnamed: true);

        Assert.Equal(0, picked);
    }

    /// <summary>The display filter reduces the visible count.</summary>
    [Fact]
    public void VisibleCount_AppliesDisplayFilter()
    {
        var field = Field();

        Assert.Equal(1, field.VisibleCount(includeUnnamed: true, new StarFilter { SpectralClass = 'M' }));
        Assert.Equal(0, field.VisibleCount(includeUnnamed: true, new StarFilter { SpectralClass = 'O' }));
        Assert.Equal(2, field.VisibleCount(includeUnnamed: true, new StarFilter { MaxMagnitude = 5 }));
    }

    /// <summary>Stars that fail the filter cannot be picked, even under the cursor.</summary>
    [Fact]
    public void Pick_RespectsDisplayFilter()
    {
        var field = Field();
        var camera = new Camera3D
        {
            Position = new Vector3(0, 0, 12),
            Target = Vector3.Zero,
            Up = Vector3.UnitY,
            FovY = 60,
        };

        var picked = field.Pick(
            camera,
            new Vector2(720, 450),
            1440,
            900,
            includeUnnamed: true,
            filter: new StarFilter { SpectralClass = 'M' });

        Assert.Null(picked);
    }

    /// <summary>Labels respect the display filter as well as the unnamed toggle.</summary>
    [Fact]
    public void SelectLabels_RespectsDisplayFilter()
    {
        var field = Field();
        var camera = new Camera3D
        {
            Position = new Vector3(0, 0, 30),
            Target = Vector3.Zero,
            Up = Vector3.UnitY,
            FovY = 60,
        };

        var labels = field.SelectLabels(
            camera, 1440, 900, includeUnnamed: true, filter: new StarFilter { SpectralClass = 'M' });

        Assert.DoesNotContain(labels, l => l.Index == 0);
    }

    /// <summary>Picking returns nothing when the cursor is far from every star.</summary>
    [Fact]
    public void Pick_ReturnsNull_ForEmptySpace()
    {
        var field = Field();
        var camera = new Camera3D
        {
            Position = new Vector3(0, 0, 12),
            Target = Vector3.Zero,
            Up = Vector3.UnitY,
            FovY = 60,
        };

        Assert.Null(field.Pick(camera, new Vector2(10, 10), 1440, 900, includeUnnamed: true, radiusPixels: 4));
    }
}
