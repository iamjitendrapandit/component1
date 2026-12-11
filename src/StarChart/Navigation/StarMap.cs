using System.Numerics;
using StarChart.Models;

namespace StarChart.Navigation;

/// <summary>
/// Pure top-down projection helpers for the minimap. The map looks down the Y axis: +X is right
/// and +Z is down the screen, so the chart's equatorial plane reads as a map.
/// </summary>
public static class StarMap
{
    /// <summary>Projects a world point onto the map in light-year units, relative to the focus.</summary>
    public static Vector2 ProjectLightYears(Vector3 world, Vector3 focus, float scale)
    {
        var x = (world.X - focus.X) * (float)Star.LightYearsPerParsec;
        var z = (world.Z - focus.Z) * (float)Star.LightYearsPerParsec;
        return new Vector2(x * scale, z * scale);
    }

    /// <summary>Pixels per light year for a map of the given radius.</summary>
    public static float ScaleFor(float radiusPixels, float rangeLightYears) =>
        rangeLightYears <= 0f ? 0f : radiusPixels / rangeLightYears;

    /// <summary>Horizontal distance from the focus in light years, ignoring the Y axis.</summary>
    public static double HorizontalDistanceLightYears(Vector3 world, Vector3 focus)
    {
        var dx = (world.X - focus.X) * Star.LightYearsPerParsec;
        var dz = (world.Z - focus.Z) * Star.LightYearsPerParsec;
        return Math.Sqrt(dx * dx + dz * dz);
    }

    /// <summary>
    /// The camera's heading on the map as a unit vector, where +X is right and +Z is down. A
    /// zero-length heading falls back to "north" (up the screen) so the marker never becomes NaN.
    /// </summary>
    public static Vector2 Heading(Vector3 forward)
    {
        var heading = new Vector2(forward.X, forward.Z);
        return heading.LengthSquared() < 1e-8f ? new Vector2(0f, -1f) : Vector2.Normalize(heading);
    }

    /// <summary>Clamps a map point inside the circular map, keeping its direction.</summary>
    public static Vector2 ClampToCircle(Vector2 point, float radius)
    {
        var length = point.Length();
        return length <= radius || length < 1e-6f ? point : point * (radius / length);
    }
}
