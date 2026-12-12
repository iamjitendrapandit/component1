using StarChart.Models;

namespace StarChart.Tests;

/// <summary>Tests for <see cref="StarCollection"/> loading, parsing and lookup behaviour.</summary>
public class StarCollectionTests
{
    private const string Header =
        "id,proper,hip,gl,spect,dist_pc,mag,ci,ra_deg,dec_deg,x_pc,y_pc,z_pc,constellation,bayer,flamsteed";

    private static StarCollection Parse(params string[] rows) =>
        StarCollection.FromCsv(new StringReader(string.Join("\n", new[] { Header }.Concat(rows))));

    /// <summary>Every data row in the CSV becomes one star.</summary>
    [Fact]
    public void FromCsv_ParsesAllRows()
    {
        var collection = Parse(
            "1,Sol,,,G2V,0.0,-26.7,0.656,0,0,0,0,0,,,",
            "2,Proxima Centauri,70890,Gl 551,M5Ve,1.2959,11.01,1.807,14.49,-62.68,-0.47,-0.36,-1.15,Cen,,");

        Assert.Equal(2, collection.Count);
        Assert.Equal("Sol", collection.Stars[0].DisplayName);
        Assert.Equal(1.2959, collection.Stars[1].DistanceParsecs, 4);
    }

    /// <summary>Blank optional fields are stored as null, not empty strings.</summary>
    [Fact]
    public void FromCsv_TreatsBlankOptionalFieldsAsNull()
    {
        var star = Parse("3,,,Gl 65A,,2.0,9.0,,0,0,1,1,1,Cet,,").Stars[0];

        Assert.Null(star.ProperName);
        Assert.Null(star.HipparcosId);
        Assert.Null(star.ColourIndex);
        Assert.Equal("Gl 65A", star.GlieseId);
        Assert.Equal("Gl 65A", star.DisplayName);
    }

    /// <summary>Quoted fields containing commas are parsed as a single value.</summary>
    [Fact]
    public void FromCsv_HandlesQuotedFieldsContainingCommas()
    {
        var star = Parse("4,\"Star, With Comma\",,,K0V,3.0,8.0,,0,0,3,3,3,,,").Stars[0];

        Assert.Equal("Star, With Comma", star.ProperName);
    }

    /// <summary>Escaped quotes inside a quoted field are unescaped.</summary>
    [Fact]
    public void FromCsv_HandlesEscapedQuotes()
    {
        var star = Parse("5,\"Barnard\"\"s Star\",,,M4V,1.8,9.5,,0,0,1,1,1,,,").Stars[0];

        Assert.Equal("Barnard\"s Star", star.ProperName);
    }

    /// <summary>Named and unnamed stars can be filtered separately.</summary>
    [Fact]
    public void Filters_SplitNamedAndUnnamedStars()
    {
        var collection = Parse(
            "1,Sirius,,,A1V,2.64,-1.46,0,0,0,1,1,1,CMa,,",
            "2,,,Gl 65A,M5V,2.0,9.0,,0,0,1,1,1,Cet,,");

        Assert.Single(collection.WithProperName());
        Assert.Single(collection.WithoutProperName());
    }

    /// <summary>Lookup by name is case-insensitive and trims whitespace.</summary>
    [Fact]
    public void FindByName_IsCaseInsensitive()
    {
        var collection = Parse("1,Sirius,,,A1V,2.64,-1.46,0,0,0,1,1,1,CMa,,");

        Assert.NotNull(collection.FindByName("  sirius "));
        Assert.Null(collection.FindByName("Not A Star"));
    }

    /// <summary>Nearest-neighbour search finds the star closest to a 3D position.</summary>
    [Fact]
    public void NearestTo_FindsClosestStar()
    {
        var collection = Parse(
            "1,Alpha,,,G2V,1.0,0,,0,0,0,0,0,,,",
            "2,Beta,,,G2V,10.0,0,,0,0,10,0,0,,,",
            "3,Gamma,,,G2V,20.0,0,,0,0,20,0,0,,,");

        var nearest = collection.NearestTo(9, 0, 0);

        Assert.Equal("Beta", nearest!.DisplayName);
    }

    /// <summary>Distance filtering uses light years, not parsecs.</summary>
    [Fact]
    public void WithinLightYears_ConvertsCorrectly()
    {
        var collection = Parse(
            "1,Near,,,G2V,3.0,0,,0,0,3,0,0,,,",
            "2,Far,,,G2V,30.0,0,,0,0,30,0,0,,,");

        var result = collection.WithinLightYears(10).ToList();

        Assert.Single(result);
        Assert.Equal("Near", result[0].DisplayName);
    }

    /// <summary>A malformed numeric field produces a helpful error with the line number.</summary>
    [Fact]
    public void FromCsv_Throws_OnInvalidNumber()
    {
        var exception = Assert.Throws<InvalidDataException>(() =>
            Parse("1,Sirius,,,A1V,not-a-number,0,,0,0,1,1,1,,,"));

        Assert.Contains("dist_pc", exception.Message);
        Assert.Contains("line 2", exception.Message);
    }

    /// <summary>A header missing a required column is rejected.</summary>
    [Fact]
    public void FromCsv_Throws_WhenHeaderMissingRequiredColumn()
    {
        var csv = "id,proper\n1,Sirius";

        Assert.Throws<InvalidDataException>(() => StarCollection.FromCsv(new StringReader(csv)));
    }

    /// <summary>Loading a file that does not exist fails clearly.</summary>
    [Fact]
    public void Load_Throws_WhenFileMissing()
    {
        Assert.Throws<FileNotFoundException>(() => StarCollection.Load("/definitely/not/here.csv"));
    }
}
