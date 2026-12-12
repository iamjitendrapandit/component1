using Raylib_cs;
using StarChart.Rendering;

namespace StarChart.Tests;

/// <summary>Tests for <see cref="SpectralColours"/>.</summary>
public class SpectralColoursTests
{
    /// <summary>O-type stars are blue: blue channel dominates red.</summary>
    [Fact]
    public void FromSpectralType_OClass_IsBlue()
    {
        var colour = SpectralColours.FromSpectralType("O5V");

        Assert.True(colour.B > colour.R);
    }

    /// <summary>M-type stars are red: red channel dominates blue.</summary>
    [Fact]
    public void FromSpectralType_MClass_IsRed()
    {
        var colour = SpectralColours.FromSpectralType("M5Ve");

        Assert.True(colour.R > colour.B);
    }

    /// <summary>The sequence O→M gets progressively redder (red minus blue increases).</summary>
    [Fact]
    public void FromSpectralType_SequenceGetsRedder()
    {
        var classes = new[] { "O5", "B5", "A5", "F5", "G5", "K5", "M5" };
        var redMinusBlue = classes
            .Select(c => SpectralColours.FromSpectralType(c))
            .Select(c => c.R - c.B)
            .ToArray();

        for (var i = 1; i < redMinusBlue.Length; i++)
        {
            Assert.True(redMinusBlue[i] >= redMinusBlue[i - 1],
                $"{classes[i]} is not redder than {classes[i - 1]}");
        }
    }

    /// <summary>Lower-case luminosity prefixes such as "sd" are skipped when finding the class.</summary>
    [Fact]
    public void FromSpectralType_SkipsLuminosityPrefix()
    {
        var subdwarf = SpectralColours.FromSpectralType("sdM4");
        var plain = SpectralColours.FromSpectralType("M4");

        Assert.Equal(plain, subdwarf);
    }

    /// <summary>D-type spectra are white dwarfs, which should stay blue-white.</summary>
    [Fact]
    public void FromSpectralType_WhiteDwarf_IsBlueWhite()
    {
        var colour = SpectralColours.FromSpectralType("DA2");

        Assert.True(colour.B >= colour.R);
    }

    /// <summary>An empty spectral type falls back to the colour index.</summary>
    [Fact]
    public void FromSpectralType_UsesColourIndex_WhenSpectralTypeMissing()
    {
        var fromIndex = SpectralColours.FromSpectralType(null, 0.65);

        Assert.Equal(SpectralColours.FromColourIndex(0.65), fromIndex);
    }

    /// <summary>No spectral or colour data yields the neutral unknown colour.</summary>
    [Fact]
    public void FromSpectralType_ReturnsUnknown_WhenNoData()
    {
        Assert.Equal(SpectralColours.Unknown, SpectralColours.FromSpectralType("", null));
        Assert.Equal(SpectralColours.Unknown, SpectralColours.FromSpectralType(null, double.NaN));
    }

    /// <summary>Colour index interpolation clamps at both ends.</summary>
    [Fact]
    public void FromColourIndex_ClampsOutOfRangeValues()
    {
        Assert.Equal(SpectralColours.FromColourIndex(-0.4), SpectralColours.FromColourIndex(-5));
        Assert.Equal(SpectralColours.FromColourIndex(2.0), SpectralColours.FromColourIndex(5));
    }

    /// <summary>Cool colour indices are redder than hot ones.</summary>
    [Fact]
    public void FromColourIndex_HotIsBluerThanCool()
    {
        var hot = SpectralColours.FromColourIndex(-0.2);
        var cool = SpectralColours.FromColourIndex(1.6);

        Assert.True(hot.B > cool.B);
        Assert.True(cool.R > hot.R);
    }
}
