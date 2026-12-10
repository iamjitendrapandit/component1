using Raylib_cs;
using StarChart.Models;

const int ScreenWidth = 1280;
const int ScreenHeight = 720;

// The catalogue is copied next to the executable by the project file.
var dataPath = Path.Combine(AppContext.BaseDirectory, "data", "stars.csv");
var stars = StarCollection.Load(dataPath);

var namedCount = stars.WithProperName().Count();
var nearest = stars.Stars
    .Where(s => s.DistanceParsecs > 0.01)
    .OrderBy(s => s.DistanceParsecs)
    .FirstOrDefault();

Console.WriteLine($"Loaded {stars.Count} stars ({namedCount} with proper names) from {dataPath}");
if (nearest is not null)
{
    Console.WriteLine($"Closest star: {nearest.DisplayName} at {nearest.DistanceLightYears:F2} ly");
}

Raylib.InitWindow(ScreenWidth, ScreenHeight, "Star Chart — ASE Component 1");
Raylib.SetTargetFPS(60);

while (!Raylib.WindowShouldClose())
{
    Raylib.BeginDrawing();
    Raylib.ClearBackground(Color.Black);

    Raylib.DrawText("Star Chart — Feature 1 data loaded", 24, 24, 22, Color.RayWhite);
    Raylib.DrawText($"Stars: {stars.Count}   Named: {namedCount}   Generated names: {stars.Count - namedCount}",
        24, 60, 20, Color.LightGray);

    if (nearest is not null)
    {
        Raylib.DrawText($"Closest to Sol: {nearest.DisplayName} — {nearest.DistanceLightYears:F2} ly",
            24, 92, 20, Color.SkyBlue);
    }

    Raylib.DrawText("Press ESC to exit", 24, ScreenHeight - 40, 18, Color.DarkGray);
    Raylib.EndDrawing();
}

Raylib.CloseWindow();
