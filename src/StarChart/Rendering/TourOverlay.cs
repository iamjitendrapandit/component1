using Raylib_cs;
using StarChart.Navigation;

namespace StarChart.Rendering;

/// <summary>Cinematic letterbox and captions for the guided tour.</summary>
public static class TourOverlay
{
    private const int TopBar = 58;
    private const int BottomBar = 122;

    private static readonly Color Bar = new(2, 3, 7, 238);
    private static readonly Color Accent = new(120, 185, 255, 255);
    private static readonly Color NameColour = new(244, 247, 252, 255);
    private static readonly Color CaptionColour = new(190, 202, 220, 255);
    private static readonly Color HintColour = new(120, 135, 160, 255);

    public static void Draw(StarTour tour, bool flying, float elapsed)
    {
        var width = Raylib.GetScreenWidth();
        var height = Raylib.GetScreenHeight();

        Raylib.DrawRectangle(0, 0, width, TopBar, Bar);
        Raylib.DrawRectangle(0, height - BottomBar, width, BottomBar, Bar);
        Raylib.DrawRectangle(0, TopBar - 2, width, 2, new Color(30, 55, 88, 255));
        Raylib.DrawRectangle(0, height - BottomBar, width, 2, new Color(30, 55, 88, 255));

        Raylib.DrawText("GUIDED TOUR", 24, 19, 18, Accent);
        Raylib.DrawText("of the local neighbourhood", 168, 22, 14, HintColour);
        var progress = $"STOP {tour.Index + 1} OF {tour.Count}";
        var progressWidth = Raylib.MeasureText(progress, 14);
        Raylib.DrawText(progress, width - progressWidth - 24, 22, 14, HintColour);

        var stop = tour.Current;
        Raylib.DrawText(stop.StarName, 24, height - BottomBar + 18, 24, NameColour);
        Raylib.DrawText(stop.Caption, 24, height - BottomBar + 50, 16, CaptionColour);

        var hint = tour.IsLast
            ? "Space finish   |   Backspace previous   |   T or Esc end tour"
            : "Space next   |   Backspace previous   |   T or Esc end tour";
        var hintWidth = Raylib.MeasureText(hint, 13);
        Raylib.DrawText(hint, width - hintWidth - 24, height - 34, 13, HintColour);

        if (flying)
        {
            Raylib.DrawText("travelling...", width - 124, height - BottomBar + 22, 13, Accent);
        }

        var fraction = tour.Count == 0 ? 0f : (tour.Index + 1f) / tour.Count;
        Raylib.DrawRectangle(0, height - 4, width, 4, new Color(15, 24, 38, 255));
        Raylib.DrawRectangle(0, height - 4, (int)(width * fraction), 4, Accent);

        // A soft vignette at the very start of a stop helps the caption settle.
        if (elapsed < 0.35f)
        {
            var alpha = (byte)(70 * (1f - elapsed / 0.35f));
            Raylib.DrawRectangle(0, 0, width, height, new Color((byte)0, (byte)0, (byte)0, alpha));
        }
    }
}
