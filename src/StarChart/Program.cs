using System.Numerics;
using Raylib_cs;
using StarChart.Models;
using StarChart.Rendering;

const int ScreenWidth = 1440;
const int ScreenHeight = 900;

var dataPath = Path.Combine(AppContext.BaseDirectory, "data", "stars.csv");
var stars = StarCollection.Load(dataPath);
var field = new StarField(stars);
var camera = new OrbitCamera();

Console.WriteLine($"Loaded {field.StarCount} stars ({field.NamedCount} named) from {dataPath}");

Raylib.InitWindow(ScreenWidth, ScreenHeight, "Star Chart — ASE Component 1");
Raylib.SetTargetFPS(60);

var showUnnamed = true;
var showLabels = true;
var showGrid = false;

// Development aid: set STAR_CHART_SCREENSHOT=/path/shot.png to capture the rendered frame and exit.
var screenshotPath = Environment.GetEnvironmentVariable("STAR_CHART_SCREENSHOT");
var frame = 0;

while (!Raylib.WindowShouldClose())
{
    var dt = Raylib.GetFrameTime();

    // Mouse: drag to orbit, wheel to zoom.
    if (Raylib.IsMouseButtonDown(MouseButton.Left))
    {
        var delta = Raylib.GetMouseDelta();
        camera.Orbit(-delta.X * 0.005f, delta.Y * 0.005f);
    }

    var wheel = Raylib.GetMouseWheelMove();
    if (wheel != 0)
    {
        camera.Zoom(wheel);
    }

    // Keyboard: WASD pan, Q/E lift, R reset, toggles.
    var panSpeed = camera.Distance * 0.7f * dt;
    if (Raylib.IsKeyDown(KeyboardKey.W)) camera.Pan(panSpeed, 0);
    if (Raylib.IsKeyDown(KeyboardKey.S)) camera.Pan(-panSpeed, 0);
    if (Raylib.IsKeyDown(KeyboardKey.A)) camera.Pan(0, -panSpeed);
    if (Raylib.IsKeyDown(KeyboardKey.D)) camera.Pan(0, panSpeed);
    if (Raylib.IsKeyDown(KeyboardKey.Q)) camera.Lift(panSpeed);
    if (Raylib.IsKeyDown(KeyboardKey.E)) camera.Lift(-panSpeed);

    if (Raylib.IsKeyPressed(KeyboardKey.R)) camera.Reset();
    if (Raylib.IsKeyPressed(KeyboardKey.U)) showUnnamed = !showUnnamed;
    if (Raylib.IsKeyPressed(KeyboardKey.N)) showLabels = !showLabels;
    if (Raylib.IsKeyPressed(KeyboardKey.G)) showGrid = !showGrid;

    Raylib.BeginDrawing();
    Raylib.ClearBackground(new Color(2, 3, 8, 255));

    if (showGrid)
    {
        Raylib.BeginMode3D(camera.Camera);
        Raylib.DrawGrid(40, 5);
        Raylib.EndMode3D();
    }

    field.Draw(camera.Camera, showUnnamed, showLabels);

    DrawHud(camera, field, showUnnamed, showLabels, showGrid);

    Raylib.EndDrawing();

    frame++;
    if (!string.IsNullOrEmpty(screenshotPath) && frame == 45)
    {
        Raylib.TakeScreenshot(screenshotPath);
        break;
    }
}

Raylib.CloseWindow();

static void DrawHud(OrbitCamera camera, StarField field, bool showUnnamed, bool showLabels, bool showGrid)
{
    var visible = field.VisibleCount(showUnnamed);
    var panel = new Color(0, 0, 0, 170);

    Raylib.DrawRectangle(12, 12, 360, 150, panel);
    Raylib.DrawText("3D Star Chart", 24, 22, 22, Color.RayWhite);
    Raylib.DrawText($"Stars: {visible} / {field.StarCount}   Named: {field.NamedCount}", 24, 52, 16, Color.LightGray);
    Raylib.DrawText($"Camera distance: {camera.Distance:0.0} pc", 24, 74, 16, Color.LightGray);
    Raylib.DrawText($"FPS: {Raylib.GetFPS()}", 24, 96, 16, Color.DarkGray);

    var flags = $"Unnamed stars {(showUnnamed ? "ON" : "OFF")}  |  Labels {(showLabels ? "ON" : "OFF")}  |  Grid {(showGrid ? "ON" : "OFF")}";
    Raylib.DrawText(flags, 24, 124, 14, Color.SkyBlue);

    Raylib.DrawRectangle(12, ScreenHeight - 78, 560, 66, panel);
    Raylib.DrawText("Mouse drag: orbit   |   Wheel: zoom   |   WASD: pan   |   Q/E: up/down", 24, ScreenHeight - 68, 16, Color.LightGray);
    Raylib.DrawText("R: reset   |   U: toggle unnamed stars   |   N: toggle labels   |   G: grid   |   ESC: quit", 24, ScreenHeight - 42, 16, Color.LightGray);
}
