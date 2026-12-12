using StarChart.Models;

namespace StarChart.Navigation;

/// <summary>One stop on the guided tour, already resolved to a catalogue index.</summary>
public sealed record TourStop(int StarIndex, string StarName, string Caption, float ViewDistance);

/// <summary>
/// A curated cinematic tour of well-known local stars. Stops are resolved by proper name at
/// construction, so a smaller catalogue simply produces a shorter tour.
/// </summary>
public sealed class StarTour
{
    private static readonly (string Name, string Caption, float ViewDistance)[] Definitions =
    {
        ("Sol", "Home. Every position, distance and bearing in this chart is measured from the Sun.", 2.2f),
        ("Rigil Kentaurus", "The nearest Sun-like system. Its faint third member, Proxima Centauri, is the closest star of all.", 1.5f),
        ("Barnard's Star", "A red dwarf moving faster across our sky than any other star - over a degree every century.", 1.2f),
        ("Sirius", "The brightest star in the night sky: a hot white star orbited by a dense white-dwarf companion.", 1.4f),
        ("Procyon", "Only 11 light years away, Procyon is a binary whose white dwarf is slowly cooling.", 1.3f),
        ("Altair", "A fast spinner. Altair rotates once every nine hours, flattening it into an oblate spheroid.", 1.3f),
        ("Vega", "A young A-type star and a former pole star. Vega was first photographed in 1850.", 1.4f),
        ("Fomalhaut", "A young star with a striking dusty debris disc and at least one directly imaged planet.", 1.5f),
        ("Arcturus", "An orange giant that has swollen to roughly 25 times the Sun's diameter.", 1.6f),
        ("Capella", "A quadruple system: two yellow giants orbiting each other, plus a pair of red dwarfs.", 1.7f),
        ("Aldebaran", "The fiery eye of Taurus, an orange giant 65 light years from the Sun.", 1.6f),
        ("Regulus", "A blue-white star spinning so fast that it is close to breaking apart.", 1.4f),
        ("Achernar", "A hot B-type star and one of the most oblate stars known - its equator bulges hugely.", 1.5f),
    };

    private readonly TourStop[] _stops;

    public StarTour(IReadOnlyList<Star> stars)
    {
        var byName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var index = 0; index < stars.Count; index++)
        {
            var star = stars[index];
            if (star.HasProperName)
            {
                byName.TryAdd(star.ProperName!.Trim(), index);
            }
        }

        _stops = Definitions
            .Where(definition => byName.ContainsKey(definition.Name))
            .Select(definition => new TourStop(
                byName[definition.Name],
                stars[byName[definition.Name]].DisplayName,
                definition.Caption,
                definition.ViewDistance))
            .ToArray();

        Index = 0;
    }

    /// <summary>Resolved stops, in tour order.</summary>
    public IReadOnlyList<TourStop> Stops => _stops;

    public int Count => _stops.Length;

    public bool IsEmpty => _stops.Length == 0;

    /// <summary>Zero-based position in the tour.</summary>
    public int Index { get; private set; }

    public TourStop Current => _stops[Index];

    public bool IsFirst => Index == 0;

    public bool IsLast => Index >= _stops.Length - 1;

    /// <summary>Moves forward. Returns false when already at the last stop.</summary>
    public bool Next()
    {
        if (Index >= _stops.Length - 1)
        {
            return false;
        }

        Index++;
        return true;
    }

    /// <summary>Moves back. Returns false when already at the first stop.</summary>
    public bool Previous()
    {
        if (Index <= 0)
        {
            return false;
        }

        Index--;
        return true;
    }

    public void Reset() => Index = 0;
}
