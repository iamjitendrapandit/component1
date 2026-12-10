using System.Text.Json;
using System.Text.Json.Serialization;

namespace StarChart.Data;

/// <summary>
/// Curated facts (age, discoverer, notes) for well-known stars, loaded from
/// <c>data/star-facts.json</c>.
/// </summary>
public sealed class StarFacts
{
    private static readonly StarFacts EmptyInstance = new(new Dictionary<string, StarFact>(StringComparer.OrdinalIgnoreCase));
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private readonly Dictionary<string, StarFact> _facts;

    private StarFacts(Dictionary<string, StarFact> facts) => _facts = facts;

    /// <summary>An empty fact set, used when no fact file is available.</summary>
    public static StarFacts Empty => EmptyInstance;

    /// <summary>Number of curated stars.</summary>
    public int Count => _facts.Count;

    /// <summary>Loads facts from a JSON file. Returns <see cref="Empty"/> if the file is missing or invalid.</summary>
    public static StarFacts Load(string path)
    {
        if (!File.Exists(path))
        {
            return Empty;
        }

        try
        {
            using var stream = File.OpenRead(path);
            var file = JsonSerializer.Deserialize<FactFile>(stream, Options);
            var facts = new Dictionary<string, StarFact>(StringComparer.OrdinalIgnoreCase);
            foreach (var fact in file?.Stars ?? [])
            {
                if (!string.IsNullOrWhiteSpace(fact.Name))
                {
                    facts[fact.Name.Trim()] = fact;
                }
            }

            return new StarFacts(facts);
        }
        catch (JsonException)
        {
            return Empty;
        }
    }

    /// <summary>Looks up facts for a star by its proper name.</summary>
    public bool TryGet(string? name, out StarFact fact)
    {
        fact = default!;
        return !string.IsNullOrWhiteSpace(name) && _facts.TryGetValue(name.Trim(), out fact!);
    }

    private sealed class FactFile
    {
        [JsonPropertyName("stars")]
        public List<StarFact>? Stars { get; set; }
    }
}

/// <summary>Curated facts about one named star.</summary>
public sealed class StarFact
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("age")]
    public string? Age { get; set; }

    [JsonPropertyName("discovered")]
    public string? Discovered { get; set; }

    [JsonPropertyName("note")]
    public string? Note { get; set; }
}
