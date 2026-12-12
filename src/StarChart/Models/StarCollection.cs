using System.Globalization;
using System.Text;

namespace StarChart.Models;

/// <summary>
/// An immutable collection of stars loaded from a catalogue CSV file, with lookup and filtering helpers.
/// </summary>
public sealed class StarCollection
{
    private readonly List<Star> _stars;
    private readonly Dictionary<string, Star> _byName;

    private StarCollection(List<Star> stars)
    {
        _stars = stars;
        _byName = new Dictionary<string, Star>(StringComparer.OrdinalIgnoreCase);
        foreach (var star in stars)
        {
            _byName.TryAdd(star.DisplayName, star);
            if (star.HasProperName)
            {
                _byName.TryAdd(star.ProperName!.Trim(), star);
            }
        }
    }

    /// <summary>All loaded stars.</summary>
    public IReadOnlyList<Star> Stars => _stars;

    /// <summary>Number of stars in the collection.</summary>
    public int Count => _stars.Count;

    /// <summary>Loads a star catalogue from a CSV file on disk.</summary>
    /// <exception cref="FileNotFoundException">The file does not exist.</exception>
    /// <exception cref="InvalidDataException">The file is not a valid star catalogue.</exception>
    public static StarCollection Load(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Star catalogue not found: {path}", path);
        }

        using var reader = new StreamReader(path);
        return FromCsv(reader);
    }

    /// <summary>Parses a star catalogue from CSV text.</summary>
    /// <exception cref="InvalidDataException">The header or a row is malformed.</exception>
    public static StarCollection FromCsv(TextReader reader)
    {
        var headerLine = reader.ReadLine();
        if (string.IsNullOrWhiteSpace(headerLine))
        {
            throw new InvalidDataException("Star catalogue is empty — expected a header row.");
        }

        var header = SplitCsvLine(headerLine);
        var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < header.Count; i++)
        {
            columns[header[i].Trim()] = i;
        }

        foreach (var required in new[] { "id", "dist_pc", "x_pc", "y_pc", "z_pc" })
        {
            if (!columns.ContainsKey(required))
            {
                throw new InvalidDataException($"Star catalogue header is missing the '{required}' column.");
            }
        }

        var stars = new List<Star>();
        var lineNumber = 1;
        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            lineNumber++;
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var fields = SplitCsvLine(line);
            stars.Add(ParseStar(fields, columns, lineNumber));
        }

        return new StarCollection(stars);
    }

    /// <summary>Returns stars that have a proper name.</summary>
    public IEnumerable<Star> WithProperName() => _stars.Where(s => s.HasProperName);

    /// <summary>Returns stars that have no proper name (they display a generated catalogue name).</summary>
    public IEnumerable<Star> WithoutProperName() => _stars.Where(s => !s.HasProperName);

    /// <summary>Finds a star by proper name or generated display name. Returns <c>null</c> when absent.</summary>
    public Star? FindByName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        return _byName.TryGetValue(name.Trim(), out var star) ? star : null;
    }

    /// <summary>Returns the star closest to the given 3D position in parsecs.</summary>
    public Star? NearestTo(double x, double y, double z)
    {
        Star? nearest = null;
        var best = double.MaxValue;

        foreach (var star in _stars)
        {
            var dx = star.X - x;
            var dy = star.Y - y;
            var dz = star.Z - z;
            var distanceSquared = dx * dx + dy * dy + dz * dz;

            if (distanceSquared < best)
            {
                best = distanceSquared;
                nearest = star;
            }
        }

        return nearest;
    }

    /// <summary>Returns stars no further away than the given distance in light years.</summary>
    public IEnumerable<Star> WithinLightYears(double lightYears) =>
        _stars.Where(s => s.DistanceLightYears <= lightYears);

    private static Star ParseStar(IReadOnlyList<string> fields, IReadOnlyDictionary<string, int> columns, int lineNumber)
    {
        return new Star
        {
            Id = (int)ParseDouble(fields, columns, "id", lineNumber),
            ProperName = Optional(fields, columns, "proper"),
            HipparcosId = Optional(fields, columns, "hip"),
            GlieseId = Optional(fields, columns, "gl"),
            HenryDraperId = Optional(fields, columns, "hd"),
            VariableDesignation = Optional(fields, columns, "var"),
            Bayer = Optional(fields, columns, "bayer"),
            Flamsteed = Optional(fields, columns, "flamsteed"),
            Constellation = Optional(fields, columns, "constellation"),
            SpectralType = Optional(fields, columns, "spect") ?? string.Empty,
            DistanceParsecs = ParseDouble(fields, columns, "dist_pc", lineNumber),
            ApparentMagnitude = ParseDouble(fields, columns, "mag", lineNumber, defaultValue: 0),
            ColourIndex = ParseOptionalDouble(fields, columns, "ci", lineNumber),
            RightAscensionDeg = ParseDouble(fields, columns, "ra_deg", lineNumber, defaultValue: 0),
            DeclinationDeg = ParseDouble(fields, columns, "dec_deg", lineNumber, defaultValue: 0),
            X = ParseDouble(fields, columns, "x_pc", lineNumber),
            Y = ParseDouble(fields, columns, "y_pc", lineNumber),
            Z = ParseDouble(fields, columns, "z_pc", lineNumber),
        };
    }

    private static string? Optional(IReadOnlyList<string> fields, IReadOnlyDictionary<string, int> columns, string column)
    {
        if (!columns.TryGetValue(column, out var index) || index >= fields.Count)
        {
            return null;
        }

        var value = fields[index].Trim();
        return value.Length == 0 ? null : value;
    }

    private static double ParseDouble(
        IReadOnlyList<string> fields,
        IReadOnlyDictionary<string, int> columns,
        string column,
        int lineNumber,
        double? defaultValue = null)
    {
        if (!columns.TryGetValue(column, out var index))
        {
            if (defaultValue is not null)
            {
                return defaultValue.Value;
            }

            throw new InvalidDataException($"Missing required column '{column}' on line {lineNumber}.");
        }

        var raw = index < fields.Count ? fields[index].Trim() : string.Empty;
        if (raw.Length == 0)
        {
            if (defaultValue is not null)
            {
                return defaultValue.Value;
            }

            throw new InvalidDataException($"Empty value for '{column}' on line {lineNumber}.");
        }

        if (!double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
        {
            throw new InvalidDataException($"Invalid number '{raw}' for '{column}' on line {lineNumber}.");
        }

        return value;
    }

    private static double? ParseOptionalDouble(
        IReadOnlyList<string> fields,
        IReadOnlyDictionary<string, int> columns,
        string column,
        int lineNumber)
    {
        if (!columns.TryGetValue(column, out var index))
        {
            return null;
        }

        var raw = index < fields.Count ? fields[index].Trim() : string.Empty;
        if (raw.Length == 0)
        {
            return null;
        }

        if (!double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
        {
            throw new InvalidDataException($"Invalid number '{raw}' for '{column}' on line {lineNumber}.");
        }

        return value;
    }

    /// <summary>Splits one CSV line, honouring double-quoted fields and escaped quotes.</summary>
    private static List<string> SplitCsvLine(string line)
    {
        var fields = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];

            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    current.Append(c);
                }
            }
            else if (c == '"')
            {
                inQuotes = true;
            }
            else if (c == ',')
            {
                fields.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }

        fields.Add(current.ToString());
        return fields;
    }
}
