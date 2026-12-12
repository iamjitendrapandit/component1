using StarChart.Models;
using StarChart.Navigation;

namespace StarChart.Tests;

/// <summary>Tests for the curated guided-tour stop list and navigation.</summary>
public class StarTourTests
{
    private static Star Make(int id, string? proper) => new()
    {
        Id = id,
        ProperName = proper,
        SpectralType = "G2V",
        ApparentMagnitude = 1,
        DistanceParsecs = 1,
    };

    private static readonly string[] TourNames =
    {
        "Sol", "Rigil Kentaurus", "Barnard's Star", "Sirius", "Procyon", "Altair", "Vega",
        "Fomalhaut", "Arcturus", "Capella", "Aldebaran", "Regulus", "Achernar",
    };

    private static StarTour FullTour() =>
        new(TourNames.Select((name, index) => Make(index, name)).ToArray());

    /// <summary>Every curated stop resolves when the catalogue contains all thirteen stars.</summary>
    [Fact]
    public void Constructor_ResolvesAllStops()
    {
        var tour = FullTour();

        Assert.Equal(13, tour.Count);
        Assert.False(tour.IsEmpty);
        Assert.Equal("Sol", tour.Current.StarName);
    }

    /// <summary>Stops follow the curated order, not the order stars appear in the catalogue.</summary>
    [Fact]
    public void Constructor_UsesCuratedOrder()
    {
        var stars = TourNames.Reverse().Select((name, index) => Make(index, name)).ToArray();
        var tour = new StarTour(stars);

        Assert.Equal("Sol", tour.Current.StarName);
        Assert.True(tour.Next());
        Assert.Equal("Rigil Kentaurus", tour.Current.StarName);
    }

    /// <summary>Names missing from a smaller catalogue are skipped.</summary>
    [Fact]
    public void Constructor_SkipsMissingStars()
    {
        var tour = new StarTour(new[] { Make(1, "Sirius"), Make(2, "Vega") });

        Assert.Equal(2, tour.Count);
        Assert.Equal("Sirius", tour.Current.StarName);
        Assert.True(tour.Next());
        Assert.Equal("Vega", tour.Current.StarName);
        Assert.False(tour.Next());
    }

    /// <summary>A catalogue with none of the tour stars produces an empty tour.</summary>
    [Fact]
    public void Constructor_CanBeEmpty()
    {
        var tour = new StarTour(new[] { Make(1, "Unknown") });

        Assert.True(tour.IsEmpty);
        Assert.Equal(0, tour.Count);
    }

    /// <summary>Next advances and stops at the last stop.</summary>
    [Fact]
    public void Next_AdvancesAndClamps()
    {
        var tour = new StarTour(new[] { Make(1, "Sol"), Make(2, "Sirius") });

        Assert.True(tour.Next());
        Assert.True(tour.IsLast);
        Assert.False(tour.Next());
        Assert.True(tour.IsLast);
    }

    /// <summary>Previous moves back and stops at the first stop.</summary>
    [Fact]
    public void Previous_MovesBackAndClamps()
    {
        var tour = FullTour();

        Assert.False(tour.Previous());
        Assert.True(tour.IsFirst);

        tour.Next();
        tour.Next();
        Assert.True(tour.Previous());
        Assert.Equal(1, tour.Index);
    }

    /// <summary>Reset returns to the first stop.</summary>
    [Fact]
    public void Reset_ReturnsToStart()
    {
        var tour = FullTour();
        tour.Next();
        tour.Next();

        tour.Reset();

        Assert.Equal(0, tour.Index);
        Assert.Equal("Sol", tour.Current.StarName);
    }

    /// <summary>Each stop points at the right catalogue record and has a usable camera distance.</summary>
    [Fact]
    public void Stops_HaveIndexesAndDistances()
    {
        var tour = FullTour();

        foreach (var stop in tour.Stops)
        {
            Assert.InRange(stop.StarIndex, 0, TourNames.Length - 1);
            Assert.True(stop.ViewDistance > 0);
            Assert.False(string.IsNullOrWhiteSpace(stop.Caption));
        }
    }

    /// <summary>The tour never visits the same star twice.</summary>
    [Fact]
    public void Stops_AreUnique()
    {
        var tour = FullTour();

        Assert.Equal(tour.Count, tour.Stops.Select(stop => stop.StarIndex).Distinct().Count());
        Assert.Equal(tour.Count, tour.Stops.Select(stop => stop.StarName).Distinct().Count());
    }

    /// <summary>Captions are substantial enough for the overlay.</summary>
    [Fact]
    public void Captions_AreDescriptive()
    {
        Assert.All(FullTour().Stops, stop => Assert.True(stop.Caption.Length > 40));
    }
}
