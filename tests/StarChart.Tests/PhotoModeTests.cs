using StarChart.Rendering;

namespace StarChart.Tests;

/// <summary>Tests for photo-mode file naming and messages.</summary>
public class PhotoModeTests
{
    /// <summary>Names are timestamped down to the second and end in .png.</summary>
    [Fact]
    public void FileName_IsTimestampedAndSafe()
    {
        var name = PhotoMode.FileName(new DateTime(2026, 12, 11, 20, 5, 9));

        Assert.Equal("photo-20261211-200509.png", name);
        Assert.DoesNotContain(':', name);
        Assert.EndsWith(".png", name);
    }

    /// <summary>Different seconds produce different names.</summary>
    [Fact]
    public void FileName_ChangesWithTime()
    {
        var first = PhotoMode.FileName(new DateTime(2026, 12, 11, 20, 5, 9));
        var second = PhotoMode.FileName(new DateTime(2026, 12, 11, 20, 5, 10));

        Assert.NotEqual(first, second);
    }

    /// <summary>The on-screen confirmation includes the file name.</summary>
    [Fact]
    public void SavedMessage_IncludesFileName()
    {
        Assert.Equal("Saved photo-20261211-200509.png", PhotoMode.SavedMessage("photo-20261211-200509.png"));
    }
}
