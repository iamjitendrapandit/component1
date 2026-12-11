using System.Numerics;
using StarChart.Rendering;

namespace StarChart.Tests;

/// <summary>Tests for the dust cloud's wrapping and distribution.</summary>
public class DustFieldTests
{
    /// <summary>The field always has the same number of motes.</summary>
    [Fact]
    public void Constructor_CreatesParticles()
    {
        Assert.Equal(DustField.ParticleCount, new DustField().Count);
    }

    /// <summary>Two fields with the same seed are identical, which keeps screenshots reproducible.</summary>
    [Fact]
    public void Constructor_IsDeterministic()
    {
        var a = new DustField(7);
        var b = new DustField(7);

        Assert.Equal(a.PositionOf(0), b.PositionOf(0));
        Assert.Equal(a.PositionOf(99), b.PositionOf(99));
    }

    /// <summary>Different seeds produce different layouts.</summary>
    [Fact]
    public void Constructor_DifferentSeedsDiffer()
    {
        var a = new DustField(1);
        var b = new DustField(2);

        Assert.NotEqual(a.PositionOf(0), b.PositionOf(0));
    }

    /// <summary>All dust stays inside the cube around the camera after an update.</summary>
    [Theory]
    [InlineData(0f, 0f, 0f, 5f)]
    [InlineData(120f, -4f, 33f, 2f)]
    [InlineData(-500f, 10f, 500f, 0.5f)]
    public void Update_KeepsParticlesInsideCube(float x, float y, float z, float radius)
    {
        var dust = new DustField();
        var camera = new Vector3(x, y, z);

        dust.Update(camera, radius);

        for (var i = 0; i < dust.Count; i++)
        {
            var delta = dust.PositionOf(i) - camera;
            Assert.InRange(delta.X, -radius, radius);
            Assert.InRange(delta.Y, -radius, radius);
            Assert.InRange(delta.Z, -radius, radius);
        }
    }

    /// <summary>A big camera jump wraps motes instead of stretching them across space.</summary>
    [Fact]
    public void Update_WrapsAfterLargeJump()
    {
        var dust = new DustField();
        var before = dust.PositionOf(0);

        dust.Update(new Vector3(1000, 0, 0), 1f);

        var delta = dust.PositionOf(0) - new Vector3(1000, 0, 0);
        Assert.InRange(delta.Length(), 0f, 1.75f);
        Assert.NotEqual(before, dust.PositionOf(0));
    }

    /// <summary>Wrapping preserves a value already inside the range.</summary>
    [Theory]
    [InlineData(0f, 2f, 0f)]
    [InlineData(1.5f, 2f, 1.5f)]
    [InlineData(-1.5f, 2f, -1.5f)]
    [InlineData(2f, 2f, -2f)]
    [InlineData(-2f, 2f, -2f)] // half-open interval: -half is inside
    [InlineData(5f, 2f, 1f)]
    [InlineData(-5f, 2f, -1f)]
    public void Wrap_KeepsCoordinateInsideRange(float value, float half, float expected)
    {
        Assert.Equal(expected, DustField.Wrap(value, half), 4);
    }

    /// <summary>A zero radius collapses safely rather than dividing by zero.</summary>
    [Fact]
    public void Update_HandlesZeroRadius()
    {
        var dust = new DustField();

        dust.Update(new Vector3(3, 0, 0), 0f);

        Assert.Equal(0.05f, dust.Radius, 4);
    }
}
