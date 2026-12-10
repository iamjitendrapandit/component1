using StarChart.Data;

namespace StarChart.Tests;

/// <summary>Tests for loading curated star facts from JSON.</summary>
public class StarFactsTests
{
    private static string WriteTemp(string json)
    {
        var path = Path.Combine(Path.GetTempPath(), $"starchart-facts-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, json);
        return path;
    }

    /// <summary>A missing fact file degrades to an empty set instead of throwing.</summary>
    [Fact]
    public void Load_ReturnsEmpty_WhenFileMissing()
    {
        var facts = StarFacts.Load(Path.Combine(Path.GetTempPath(), $"missing-{Guid.NewGuid():N}.json"));

        Assert.Equal(0, facts.Count);
        Assert.False(facts.TryGet("Sirius", out _));
    }

    /// <summary>Facts are parsed and looked up by name, ignoring case.</summary>
    [Fact]
    public void Load_ReadsFacts_AndLooksThemUp()
    {
        var path = WriteTemp("""
            { "stars": [
                { "name": "Sirius", "age": "~225 million years", "discovered": "Alvan Clark, 1862", "note": "Brightest star." }
            ] }
            """);

        try
        {
            var facts = StarFacts.Load(path);

            Assert.Equal(1, facts.Count);
            Assert.True(facts.TryGet("sirius", out var fact));
            Assert.Equal("~225 million years", fact.Age);
            Assert.Equal("Alvan Clark, 1862", fact.Discovered);
            Assert.Equal("Brightest star.", fact.Note);
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>A malformed file also degrades to empty rather than crashing the app.</summary>
    [Fact]
    public void Load_ReturnsEmpty_WhenJsonInvalid()
    {
        var path = WriteTemp("{ not json ");

        try
        {
            Assert.Equal(0, StarFacts.Load(path).Count);
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Missing optional fields stay null instead of producing empty strings.</summary>
    [Fact]
    public void Load_AllowsPartialFacts()
    {
        var path = WriteTemp("""
            { "stars": [ { "name": "Vega", "note": "First star photographed." } ] }
            """);

        try
        {
            Assert.True(StarFacts.Load(path).TryGet("Vega", out var fact));
            Assert.Null(fact.Age);
            Assert.Null(fact.Discovered);
            Assert.Equal("First star photographed.", fact.Note);
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Unknown names and blank input are reported as not found.</summary>
    [Fact]
    public void TryGet_ReturnsFalse_ForUnknownName()
    {
        var path = WriteTemp("""{ "stars": [ { "name": "Sirius" } ] }""");

        try
        {
            var facts = StarFacts.Load(path);

            Assert.False(facts.TryGet("Betelgeuse", out _));
            Assert.False(facts.TryGet("", out _));
            Assert.False(facts.TryGet(null, out _));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
