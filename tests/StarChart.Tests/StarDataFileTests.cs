using StarChart.Models;

namespace StarChart.Tests;

/// <summary>
/// Loads the real star catalogue that ships with the project and checks it satisfies the brief
/// (at least 2,000 real local stars with usable 3D positions).
/// </summary>
public class StarDataFileTests
{
    private static string FindDataFile()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "data", "stars.csv");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException("Could not locate data/stars.csv above the test output directory.");
    }

    /// <summary>The shipped catalogue contains at least the 2,000 stars required by the brief.</summary>
    [Fact]
    public void Catalogue_ContainsAtLeast2000Stars()
    {
        var collection = StarCollection.Load(FindDataFile());

        Assert.True(collection.Count >= 2000, $"Only {collection.Count} stars loaded.");
    }

    /// <summary>Sol is present at the origin, which is the anchor of the 3D coordinate system.</summary>
    [Fact]
    public void Catalogue_ContainsSolAtOrigin()
    {
        var sol = StarCollection.Load(FindDataFile()).FindByName("Sol");

        Assert.NotNull(sol);
        Assert.Equal(0, sol!.DistanceParsecs, 3);
    }

    /// <summary>Every star has a non-negative distance and a generated display name.</summary>
    [Fact]
    public void Catalogue_AllStarsHaveValidDistanceAndName()
    {
        var collection = StarCollection.Load(FindDataFile());

        Assert.All(collection.Stars, star =>
        {
            Assert.True(star.DistanceParsecs >= 0, $"Star {star.Id} has a negative distance.");
            Assert.False(string.IsNullOrWhiteSpace(star.DisplayName), $"Star {star.Id} has no display name.");
        });
    }

    /// <summary>The catalogue contains a meaningful number of named stars and many unnamed ones to generate names for.</summary>
    [Fact]
    public void Catalogue_HasBothNamedAndUnnamedStars()
    {
        var collection = StarCollection.Load(FindDataFile());

        Assert.True(collection.WithProperName().Count() >= 100);
        Assert.True(collection.WithoutProperName().Count() >= 2000);
    }
}
