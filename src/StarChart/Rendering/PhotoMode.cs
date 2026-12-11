namespace StarChart.Rendering;

/// <summary>Naming and messages for clean screenshots taken in photo mode.</summary>
public static class PhotoMode
{
    /// <summary>
    /// A timestamped, filesystem-safe screenshot name. Colons are avoided because they are illegal
    /// in Windows file names and awkward in shells.
    /// </summary>
    public static string FileName(DateTime time) => $"photo-{time:yyyyMMdd}-{time:HHmmss}.png";

    /// <summary>Short confirmation shown on screen after a save.</summary>
    public static string SavedMessage(string fileName) => $"Saved {fileName}";
}
