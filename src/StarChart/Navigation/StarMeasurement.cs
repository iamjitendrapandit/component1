using System.Numerics;
using StarChart.Models;

namespace StarChart.Navigation;

/// <summary>A measured pair: two stars, their separation and the angle between them from the Sun.</summary>
public readonly record struct StarPair(
    int FirstIndex,
    string FirstName,
    int SecondIndex,
    string SecondName,
    double DistanceLightYears,
    double AngularSeparationDegrees);

/// <summary>Pure distance and angular-separation maths for the measurement tool.</summary>
public static class StarMeasurement
{
    /// <summary>Straight-line separation between two catalogue entries, in light years.</summary>
    public static double DistanceLightYears(Star first, Star second)
    {
        var dx = second.X - first.X;
        var dy = second.Y - first.Y;
        var dz = second.Z - first.Z;
        return Math.Sqrt(dx * dx + dy * dy + dz * dz) * Star.LightYearsPerParsec;
    }

    public static double DistanceLightYears(Vector3 first, Vector3 second) =>
        Vector3.Distance(first, second) * Star.LightYearsPerParsec;

    /// <summary>
    /// Angle between the two stars as seen from the Sun, in degrees. Stars at the origin (such as
    /// the Sun itself) have no direction, so the result is defined as zero instead of NaN.
    /// </summary>
    public static double AngularSeparationDegrees(Star first, Star second)
    {
        var a = new Vector3((float)first.X, (float)first.Y, (float)first.Z);
        var b = new Vector3((float)second.X, (float)second.Y, (float)second.Z);

        if (a.LengthSquared() < 1e-12f || b.LengthSquared() < 1e-12f)
        {
            return 0;
        }

        var cosine = Math.Clamp(Vector3.Dot(Vector3.Normalize(a), Vector3.Normalize(b)), -1f, 1f);
        return Math.Acos(cosine) * (180.0 / Math.PI);
    }

    /// <summary>
    /// Builds a measurement for two valid, distinct catalogue indexes. Returns <c>null</c> for an
    /// invalid pair or when both clicks land on the same star.
    /// </summary>
    public static StarPair? Between(IReadOnlyList<Star> stars, int firstIndex, int secondIndex)
    {
        if (firstIndex < 0 || secondIndex < 0 ||
            firstIndex >= stars.Count || secondIndex >= stars.Count ||
            firstIndex == secondIndex)
        {
            return null;
        }

        var first = stars[firstIndex];
        var second = stars[secondIndex];
        return new StarPair(
            firstIndex,
            first.DisplayName,
            secondIndex,
            second.DisplayName,
            DistanceLightYears(first, second),
            AngularSeparationDegrees(first, second));
    }
}
