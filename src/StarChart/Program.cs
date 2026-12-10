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

    var boost = Raylib.IsKeyDown(KeyboardKey.LeftShift) || Raylib.IsKeyDown(KeyboardKey.RightShift)
        ? 5f
        : 1f;
    var moveSpeed = camera.Distance * 0.8f * dt * boost;

    // Mouse: left drag orbits, right/middle drag pans the sky.
    if (Raylib.IsMouseButtonDown(MouseButton.Left))
    {
        var delta = Raylib.GetMouseDelta();
        camera.Orbit(-delta.X * 0.005f, delta.Y * 0.005f);
    }

    if (Raylib.IsMouseButtonDown(MouseButton.Right) || Raylib.IsMouseButtonDown(MouseButton.Middle))
    {
        var delta = Raylib.GetMouseDelta();
        var panScale = camera.Distance * 0.0015f;
        camera.Pan(-delta.X * panScale, delta.Y * panScale);
    }

    // Zoom: wheel, or Z / X keys.
    var wheel = Raylib.GetMouseWheelMove();
    if (wheel != 0)
    {
        camera.Zoom(wheel);
    }

    if (Raylib.IsKeyDown(KeyboardKey.Z)) camera.Zoom(12f * dt);
    if (Raylib.IsKeyDown(KeyboardKey.X)) camera.Zoom(-12f * dt);

    // Movement: WASD flies along the view, Q/E moves vertically, arrows pan.
    if (Raylib.IsKeyDown(KeyboardKey.W)) camera.Move(moveSpeed, 0, 0);
    if (Raylib.IsKeyDown(KeyboardKey.S)) camera.Move(-moveSpeed, 0, 0);
    if (Raylib.IsKeyDown(KeyboardKey.A)) camera.Move(0, -moveSpeed, 0);
    if (Raylib.IsKeyDown(KeyboardKey.D)) camera.Move(0, moveSpeed, 0);
    if (Raylib.IsKeyDown(KeyboardKey.Q)) camera.Lift(moveSpeed);
    if (Raylib.IsKeyDown(KeyboardKey.E)) camera.Lift(-moveSpeed);

    if (Raylib.IsKeyDown(KeyboardKey.Up)) camera.Pan(moveSpeed, 0);
    if (Raylib.IsKeyDown(KeyboardKey.Down)) camera.Pan(-moveSpeed, 0);
    if (Raylib.IsKeyDown(KeyboardKey.Left)) camera.Pan(0, -moveSpeed);
    if (Raylib.IsKeyDown(KeyboardKey.Right)) camera.Pan(0, moveSpeed);

    if (Raylib.IsKeyPressed(KeyboardKey.R)) camera.Reset();
    if (Raylib.IsKeyPressed(KeyboardKey.U)) showUnnamed = !showUnnamed;
    if (Raylib.IsKeyPressed(KeyboardKey.N)) showLabels = !showLabels;
    if (Raylib.IsKeyPressed(KeyboardKey.G)) showGrid = !showGrid;

    camera.Update(dt);

    Raylib.BeginDrawing();
    Raylib.ClearBackground(new Color(2, 3, 8, 255));

    if (showGrid)
    {
        Raylib.BeginMode3D(camera.Camera);
        Raylib.DrawGrid(40, 5);
        Raylib.EndMode3D();
    }

    field.Draw(camera.Camera, showUnnamed, showLabels, (float)Raylib.GetTime());

    DrawHud(camera, field, showUnnamed, showLabels, showGrid, boost > 1f);

    Raylib.EndDrawing();

    frame++;
    if (!string.IsNullOrEmpty(screenshotPath) && frame == 45)
    {
        Raylib.TakeScreenshot(screenshotPath);
        break;
    }
}

field.Dispose();
Raylib.CloseWindow();

static void DrawHud(
    OrbitCamera camera,
    StarField field,
    bool showUnnamed,
    bool showLabels,
    bool showGrid,
    bool boosting)
{
    var visible = field.VisibleCount(showUnnamed);
    var panel = new Color(0, 0, 0, 170);

    Raylib.DrawRectangle(12, 12, 380, 150, panel);
    Raylib.DrawText("3D Star Chart", 24, 22, 22, Color.RayWhite);
    Raylib.DrawText($"Stars: {visible} / {field.StarCount}   Named: {field.NamedCount}", 24, 52, 16, Color.LightGray);
    Raylib.DrawText($"Zoom: {camera.Distance:0.0} pc   (target {camera.DesiredDistance:0.0})", 24, 74, 16, Color.LightGray);
    Raylib.DrawText($"FPS: {Raylib.GetFPS()}{(boosting ? "   BOOST x5" : string.Empty)}", 24, 96, 16, Color.DarkGray);

    var flags = $"Unnamed {(showUnnamed ? "ON" : "OFF")}  |  Labels {(showLabels ? "ON" : "OFF")}  |  Grid {(showGrid ? "ON" : "OFF")}";
    Raylib.DrawText(flags, 24, 124, 14, Color.SkyBlue);

    Raylib.DrawRectangle(12, ScreenHeight - 104, 700, 92, panel);
    Raylib.DrawText("Wheel or Z/X: zoom   |   Left drag: orbit   |   Right drag: pan", 24, ScreenHeight - 94, 16, Color.LightGray);
    Raylib.DrawText("W/S: fly forward/back   A/D: strafe   Q/E: up/down   Arrows: pan", 24, ScreenHeight - 70, 16, Color.LightGray);
    Raylib.DrawText("Shift: boost x5   |   R: reset   U/N/G: toggles   ESC: quit", 24, ScreenHeight - 46, 16, Color.LightGray);
}
