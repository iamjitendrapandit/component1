using System.Numerics;
using StarChart.Models;

namespace StarChart.Navigation;

/// <summary>One nearby star, with its distance and chart angles seen from a focus point.</summary>
public sealed record Neighbour(
    int Index,
    string Name,
    double DistanceLightYears,
    double BearingDegrees,
    double PathDegrees);

/// <summary>
/// Finds the stars nearest to a focus point, for the local star list. Distances and angles are
/// computed in the chart's equatorial Cartesian frame (X toward RA 0h, Z toward RA 6h, Y north).
/// </summary>
public static class StarNeighbourhood
{
    /// <summary>
    /// Returns up to <paramref name="count"/> stars nearest to <paramref name="focus"/>, ordered by
    /// distance. Stars at the focus — including duplicate catalogue entries for the same system —
    /// are excluded.
    /// </summary>
    public static IReadOnlyList<Neighbour> Nearest(
        StarCollection stars,
        Vector3 focus,
        int count = 7)
    {
        if (count <= 0 || stars.Count == 0)
        {
            return Array.Empty<Neighbour>();
        }

        var candidates = new List<(int Index, Vector3 Delta, double Distance)>(stars.Count);
        for (var i = 0; i < stars.Count; i++)
        {
            var star = stars.Stars[i];
            var delta = new Vector3((float)star.X, (float)star.Y, (float)star.Z) - focus;
            var distance = delta.Length();
            // HYG contains duplicate records for some systems (for example Sirius A and B),
            // which would otherwise appear as 0 ly neighbours of themselves.
            if (distance < 0.05f)
            {
                continue;
            }

            candidates.Add((i, delta, distance));
        }

        return candidates
            .OrderBy(candidate => candidate.Distance)
            .Take(count)
            .Select(candidate => new Neighbour(
                candidate.Index,
                stars.Stars[candidate.Index].DisplayName,
                candidate.Distance * Star.LightYearsPerParsec,
                FlightMath.BearingDegrees(candidate.Delta),
                FlightMath.PathDegrees(candidate.Delta)))
            .ToArray();
    }
}

/// <summary>Pure helpers for the distance, bearing and path readouts.</summary>
public static class FlightMath
{
    /// <summary>
    /// Horizontal bearing in degrees, measured from the +X axis towards +Z, normalised to 0–360.
    /// </summary>
    public static double BearingDegrees(Vector3 delta)
    {
        var degrees = Math.Atan2(delta.Z, delta.X) * (180.0 / Math.PI);
        return (degrees + 360.0) % 360.0;
    }

    /// <summary>Angle above the X–Z plane in degrees, in the range −90 to +90.</summary>
    public static double PathDegrees(Vector3 delta)
    {
        var length = delta.Length();
        if (length < 1e-9f)
        {
            return 0.0;
        }

        return Math.Asin(Math.Clamp(delta.Y / length, -1f, 1f)) * (180.0 / Math.PI);
    }

    /// <summary>Straight-line distance between two points in parsecs, converted to light years.</summary>
    public static double DistanceLightYears(Vector3 from, Vector3 to) =>
        Vector3.Distance(from, to) * Star.LightYearsPerParsec;
}
