using System.Numerics;
using StarChart.Rendering;

namespace StarChart.Tests;

/// <summary>Tests for <see cref="OrbitCamera"/> maths.</summary>
public class OrbitCameraTests
{
    /// <summary>The camera sits exactly <c>Distance</c> from its target.</summary>
    [Fact]
    public void Position_IsDistanceFromTarget()
    {
        var camera = new OrbitCamera();

        Assert.Equal(camera.Distance, Vector3.Distance(camera.Position, camera.Target), 3);
    }

    /// <summary>Orbiting moves the camera but keeps the radius.</summary>
    [Fact]
    public void Orbit_KeepsDistanceAndMovesPosition()
    {
        var camera = new OrbitCamera();
        var before = camera.Position;

        camera.Orbit(0.5f, 0.1f);

        Assert.NotEqual(before, camera.Position);
        Assert.Equal(camera.Distance, Vector3.Distance(camera.Position, camera.Target), 3);
    }

    /// <summary>Pitch is clamped so the camera never flips over the poles.</summary>
    [Fact]
    public void Orbit_ClampsPitch()
    {
        var camera = new OrbitCamera();

        camera.Orbit(0, 100f);
        Assert.Equal(OrbitCamera.MaxPitch, camera.Pitch, 4);

        camera.Orbit(0, -200f);
        Assert.Equal(OrbitCamera.MinPitch, camera.Pitch, 4);
    }

    /// <summary>Positive zoom moves the camera closer.</summary>
    [Fact]
    public void Zoom_InReducesDistance()
    {
        var camera = new OrbitCamera();
        var before = camera.Distance;

        camera.Zoom(1f);

        Assert.True(camera.Distance < before);
    }

    /// <summary>Zoom never goes closer than the minimum distance.</summary>
    [Fact]
    public void Zoom_ClampsToMinimum()
    {
        var camera = new OrbitCamera();

        for (var i = 0; i < 200; i++)
        {
            camera.Zoom(1f);
        }

        Assert.Equal(camera.MinDistance, camera.Distance, 4);
    }

    /// <summary>Zoom never goes further than the maximum distance.</summary>
    [Fact]
    public void Zoom_ClampsToMaximum()
    {
        var camera = new OrbitCamera();

        for (var i = 0; i < 200; i++)
        {
            camera.Zoom(-1f);
        }

        Assert.Equal(camera.MaxDistance, camera.Distance, 4);
    }

    /// <summary>Panning shifts the target and the camera follows.</summary>
    [Fact]
    public void Pan_MovesTarget()
    {
        var camera = new OrbitCamera();
        var before = camera.Target;

        camera.Pan(5f, 0);

        Assert.NotEqual(before, camera.Target);
        Assert.Equal(camera.Distance, Vector3.Distance(camera.Position, camera.Target), 3);
    }

    /// <summary>Reset restores the default view.</summary>
    [Fact]
    public void Reset_RestoresDefaults()
    {
        var camera = new OrbitCamera();
        camera.Orbit(2f, 1f);
        camera.Zoom(3f);
        camera.Pan(10f, -4f);

        camera.Reset();

        Assert.Equal(Vector3.Zero, camera.Target);
        Assert.Equal(OrbitCamera.DefaultDistance, camera.Distance, 3);
        Assert.Equal(OrbitCamera.DefaultDistance, Vector3.Distance(camera.Position, camera.Target), 3);
    }

    /// <summary>The forward vector always points from the camera at the target.</summary>
    [Fact]
    public void Forward_PointsAtTarget()
    {
        var camera = new OrbitCamera();
        var expected = Vector3.Normalize(camera.Target - camera.Position);

        Assert.Equal(expected.X, camera.Forward.X, 4);
        Assert.Equal(expected.Y, camera.Forward.Y, 4);
        Assert.Equal(expected.Z, camera.Forward.Z, 4);
    }

    /// <summary>Looking at a point recentres the camera without changing zoom.</summary>
    [Fact]
    public void LookAt_ChangesTargetOnly()
    {
        var camera = new OrbitCamera();
        var distance = camera.Distance;

        camera.LookAt(new Vector3(1, 2, 3));

        Assert.Equal(new Vector3(1, 2, 3), camera.Target);
        Assert.Equal(distance, camera.Distance, 3);
    }
}
