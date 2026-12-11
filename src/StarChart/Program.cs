using System.Numerics;
using Raylib_cs;
using StarChart.Data;
using StarChart.Models;
using StarChart.Rendering;

const int ScreenWidth = 1440;
const int ScreenHeight = 900;

var dataPath = Path.Combine(AppContext.BaseDirectory, "data", "stars.csv");
var stars = StarCollection.Load(dataPath);
var facts = StarFacts.Load(Path.Combine(AppContext.BaseDirectory, "data", "star-facts.json"));
var field = new StarField(stars);
var camera = new OrbitCamera();
var dust = new DustField();

Console.WriteLine($"Loaded {field.StarCount} stars ({field.NamedCount} named) from {dataPath}");
Console.WriteLine($"Curated facts for {facts.Count} stars");

Raylib.InitWindow(ScreenWidth, ScreenHeight, "Star Chart — ASE Component 1");
Raylib.SetTargetFPS(60);

var showUnnamed = true;
var showLabels = true;
var showGrid = false;
int? selected = null;

// Development aid: STAR_CHART_PIN=<star name> starts with that star's details pinned.
if (Environment.GetEnvironmentVariable("STAR_CHART_PIN") is { Length: > 0 } pinnedName)
{
    selected = Enumerable.Range(0, stars.Count)
        .Cast<int?>()
        .FirstOrDefault(index =>
            string.Equals(stars.Stars[index!.Value].DisplayName, pinnedName, StringComparison.OrdinalIgnoreCase));
}

// Distinguishes a click from a camera drag.
var pressPosition = Vector2.Zero;
var pressMoved = false;

// Development aid: STAR_CHART_ZOOM=<pc> starts at that zoom distance.
if (double.TryParse(Environment.GetEnvironmentVariable("STAR_CHART_ZOOM"), out var startZoom))
{
    camera.SetDistance((float)startZoom);
}

// Development aid: set STAR_CHART_SCREENSHOT=/path/shot.png to capture the rendered frame and exit.
var screenshotPath = Environment.GetEnvironmentVariable("STAR_CHART_SCREENSHOT");
var screenshotFrame = int.TryParse(
    Environment.GetEnvironmentVariable("STAR_CHART_SCREENSHOT_FRAME"), out var requestedFrame)
    ? requestedFrame
    : 45;
var forceIntro = Environment.GetEnvironmentVariable("STAR_CHART_INTRO") == "1";
var frame = 0;

// Opening fly-in: start far outside the local bubble and glide in to the Sun. Skipped for
// screenshots unless STAR_CHART_INTRO=1, so captures show the settled view.
if (forceIntro || string.IsNullOrEmpty(screenshotPath))
{
    camera.SetDistance(camera.MaxDistance - 60f);
    camera.FlyTo(Vector3.Zero, OrbitCamera.DefaultDistance, 4f);
}

var previousCameraPosition = camera.Position;

while (!Raylib.WindowShouldClose())
{
    var dt = Raylib.GetFrameTime();
    var mouse = Raylib.GetMousePosition();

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

    var cameraPosition = camera.Position;
    var velocity = cameraPosition - previousCameraPosition;
    previousCameraPosition = cameraPosition;
    var dustRadius = Math.Clamp(camera.Distance * 0.09f, 0.3f, 8f);
    dust.Update(cameraPosition, dustRadius);

    // Click-to-pin: press, release with almost no movement.
    if (Raylib.IsMouseButtonPressed(MouseButton.Left))
    {
        pressPosition = mouse;
        pressMoved = false;
    }

    if (Raylib.IsMouseButtonDown(MouseButton.Left) &&
        Vector2.Distance(mouse, pressPosition) > 5f)
    {
        pressMoved = true;
    }

    var hovered = field.Pick(camera.Camera, mouse, ScreenWidth, ScreenHeight, showUnnamed);

    if (Raylib.IsMouseButtonReleased(MouseButton.Left) && !pressMoved)
    {
        selected = selected == hovered ? null : hovered;
    }

    if (Raylib.IsKeyPressed(KeyboardKey.Escape) && selected is not null)
    {
        selected = null;
    }

    Raylib.BeginDrawing();
    Raylib.ClearBackground(new Color(2, 3, 8, 255));

    if (showGrid)
    {
        Raylib.BeginMode3D(camera.Camera);
        Raylib.DrawGrid(40, 5);
        Raylib.EndMode3D();
    }

    Raylib.BeginMode3D(camera.Camera);
    dust.Draw(camera.Camera, velocity, (float)Raylib.GetTime());
    Raylib.EndMode3D();

    field.Draw(camera.Camera, showUnnamed, showLabels, (float)Raylib.GetTime());

    // Highlight the star under the cursor, and any pinned star.
    if (hovered is int hoverIndex)
    {
        DrawRing(field.Project(camera.Camera, hoverIndex, ScreenWidth, ScreenHeight), new Color(255, 255, 255, 170));
    }

    if (selected is int selectedIndex)
    {
        DrawRing(field.Project(camera.Camera, selectedIndex, ScreenWidth, ScreenHeight), new Color(120, 200, 255, 255));
    }

    DrawHud(camera, field, showUnnamed, showLabels, showGrid, boost > 1f, selected is not null);

    var infoIndex = selected ?? hovered;
    if (infoIndex is int index && index >= 0 && index < field.StarCount)
    {
        var star = stars.Stars[index];
        var hasFacts = facts.TryGet(star.ProperName, out var fact);
        var anchor = hovered == index
            ? mouse
            : field.Project(camera.Camera, index, ScreenWidth, ScreenHeight) ?? mouse;

        StarInfoPanel.Draw(star, hasFacts ? fact : null, anchor, ScreenWidth, ScreenHeight);
    }

    Raylib.EndDrawing();

    frame++;
    if (!string.IsNullOrEmpty(screenshotPath) && frame == screenshotFrame)
    {
        Raylib.TakeScreenshot(screenshotPath);
        break;
    }
}

field.Dispose();
Raylib.CloseWindow();

static void DrawRing(Vector2? position, Color colour)
{
    if (position is not Vector2 p)
    {
        return;
    }

    Raylib.DrawCircleLines((int)p.X, (int)p.Y, 12f, colour);
    Raylib.DrawCircleLines((int)p.X, (int)p.Y, 13f, colour);
}

static void DrawHud(
    OrbitCamera camera,
    StarField field,
    bool showUnnamed,
    bool showLabels,
    bool showGrid,
    bool boosting,
    bool hasSelection)
{
    var visible = field.VisibleCount(showUnnamed);
    var panel = new Color(0, 0, 0, 170);

    Raylib.DrawRectangle(12, 12, 400, 150, panel);
    Raylib.DrawText("3D Star Chart", 24, 22, 22, Color.RayWhite);
    Raylib.DrawText($"Stars: {visible} / {field.StarCount}   Named: {field.NamedCount}   Labelled: {field.LabelCandidateCount}", 24, 52, 16, Color.LightGray);
    Raylib.DrawText($"Zoom: {camera.Distance:0.0} pc   (target {camera.DesiredDistance:0.0})", 24, 74, 16, Color.LightGray);
    Raylib.DrawText($"FPS: {Raylib.GetFPS()}{(boosting ? "   BOOST x5" : string.Empty)}", 24, 96, 16, Color.DarkGray);

    var flags = $"Unnamed {(showUnnamed ? "ON" : "OFF")}  |  Labels {(showLabels ? "ON" : "OFF")}  |  Grid {(showGrid ? "ON" : "OFF")}" +
                (hasSelection ? "  |  PINNED" : string.Empty);
    Raylib.DrawText(flags, 24, 124, 14, Color.SkyBlue);

    Raylib.DrawRectangle(12, ScreenHeight - 104, 760, 92, panel);
    Raylib.DrawText("Hover a star for details   |   Click to pin   |   Click again or ESC to unpin", 24, ScreenHeight - 94, 16, Color.SkyBlue);
    Raylib.DrawText("Wheel or Z/X: zoom   |   Left drag: orbit   |   Right drag: pan   |   Shift: boost x5", 24, ScreenHeight - 70, 16, Color.LightGray);
    Raylib.DrawText("W/S fly   A/D strafe   Q/E up-down   Arrows pan   R reset   U/N/G toggles   ESC quit", 24, ScreenHeight - 46, 16, Color.LightGray);
}
