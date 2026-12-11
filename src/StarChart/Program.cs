using System.Numerics;
using Raylib_cs;
using StarChart.Data;
using StarChart.Models;
using StarChart.Navigation;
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

// Take over Escape: it closes the search overlay, ends the tour, unpins a star, or quits — in that
// order. Raylib's default exit key would quit during any of those.
Raylib.SetExitKey(KeyboardKey.Null);
var running = true;

var showUnnamed = true;
var showLabels = true;
var showGrid = false;
int? selected = null;

// Search overlay state.
var searchOpen = false;
var searchQuery = string.Empty;
var searchResults = new List<SearchHit>();
var searchHighlight = 0;

// Display filters. The presets give the +/- buttons and [ ] , . keys sensible steps.
var showFilters = false;
var showMinimap = true;
var filter = new StarFilter();
var distancePresets = new[] { 10.0, 25.0, 50.0, 100.0, 163.0, double.PositiveInfinity };
var magnitudePresets = new[] { 2.0, 4.0, 6.0, 8.0, 10.0, 12.0, 20.0 };

// Guided tour. The tour object tracks the stop; the timer auto-advances after a comfortable read.
StarTour? tour = null;
var tourElapsed = 0f;
const float TourStopSeconds = 9f;

// Photo mode hides every panel for clean captures; F12 saves a timestamped PNG.
var photoMode = false;
var photoRequested = false;
var photoMessage = string.Empty;
var photoMessageTimer = 0f;
var photoHintTimer = 0f;

// Measurement tool: click two stars to get their separation and angular separation from the Sun.
var measureMode = false;
int? measureFirst = null;
int? measureSecond = null;

// Navigation state: which star the local list is centred on, where we are flying to, and how far
// the camera has travelled since the last reset.
var focusIndex = SolIndex(stars);
int? targetIndex = null;
var travelledLightYears = 0.0;
var neighbours = StarNeighbourhood.Nearest(stars, PositionOf(stars, focusIndex), 7).ToList();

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

const int searchPanelX = (ScreenWidth - SearchPanel.Width) / 2;
const int searchPanelY = 118;
var filterX = ScreenWidth - FilterPanel.Width - 12;
const int filterY = 220;
const int mapX = ScreenWidth - Minimap.Size - 12;
const int mapY = ScreenHeight - Minimap.Size - 116;

const int measurePanelX = (ScreenWidth - MeasurementPanel.Width) / 2;
const int measurePanelY = ScreenHeight - 104 - MeasurementPanel.Height - 10;

// Development aid: STAR_CHART_FILTER=G opens the filter panel with that spectral class selected.
if (Environment.GetEnvironmentVariable("STAR_CHART_FILTER") is { Length: > 0 } filterAid)
{
    filter = filter with { SpectralClass = char.ToUpperInvariant(filterAid[0]) };
    showFilters = true;
}

// Development aid: STAR_CHART_SEARCH=<query> opens the search overlay pre-filled.
if (Environment.GetEnvironmentVariable("STAR_CHART_SEARCH") is { Length: > 0 } initialSearch)
{
    searchQuery = initialSearch;
    searchResults = StarSearch.Search(stars.Stars, searchQuery, 8).ToList();
    searchOpen = true;
}

// Development aid: STAR_CHART_FLY=<star name> starts a flight to that star, for demos/screenshots.
if (Environment.GetEnvironmentVariable("STAR_CHART_FLY") is { Length: > 0 } flyName)
{
    for (var i = 0; i < stars.Count; i++)
    {
        if (string.Equals(stars.Stars[i].DisplayName, flyName, StringComparison.OrdinalIgnoreCase))
        {
            FlyToStar(i);
            break;
        }
    }
}

// Development aid: STAR_CHART_TOUR=1 starts the guided tour; STAR_CHART_TOUR_STOP jumps ahead.
if (Environment.GetEnvironmentVariable("STAR_CHART_TOUR") == "1")
{
    tour = new StarTour(stars.Stars);
    if (!tour.IsEmpty)
    {
        tour.Reset();
        var stopAid = int.TryParse(Environment.GetEnvironmentVariable("STAR_CHART_TOUR_STOP"), out var requestedStop)
            ? Math.Clamp(requestedStop, 0, tour.Count - 1)
            : 0;
        for (var i = 0; i < stopAid && tour.Next(); i++)
        {
        }

        StartTourStop();
    }
    else
    {
        tour = null;
    }
}

// Development aid: STAR_CHART_PHOTO=1 launches in photo mode for screenshots.
if (Environment.GetEnvironmentVariable("STAR_CHART_PHOTO") == "1")
{
    photoMode = true;
    photoHintTimer = 4f;
}

// Development aid: STAR_CHART_MEASURE=Sirius,Vega opens a prepared measurement.
if (Environment.GetEnvironmentVariable("STAR_CHART_MEASURE") is { Length: > 0 } measureAid)
{
    var names = measureAid.Split(
        ',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    if (names.Length > 0)
    {
        var first = FindStarIndex(names[0]);
        if (first >= 0)
        {
            measureFirst = first;
            measureMode = true;
        }
    }

    if (names.Length > 1)
    {
        var second = FindStarIndex(names[1]);
        if (second >= 0 && second != measureFirst)
        {
            measureSecond = second;
            measureMode = true;
        }
    }
}

while (running && !Raylib.WindowShouldClose())
{
    var dt = Raylib.GetFrameTime();
    var mouse = Raylib.GetMousePosition();
    photoMessageTimer = Math.Max(0f, photoMessageTimer - dt);
    photoHintTimer = Math.Max(0f, photoHintTimer - dt);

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

    var boost = Raylib.IsKeyDown(KeyboardKey.LeftShift) || Raylib.IsKeyDown(KeyboardKey.RightShift)
        ? 5f
        : 1f;
    var moveSpeed = camera.Distance * 0.8f * dt * boost;

    if (searchOpen)
    {
        UpdateSearchKeyboard();
    }
    else
    {
    var manualInput = false;

    // Mouse: left drag orbits, right/middle drag pans the sky.
    if (Raylib.IsMouseButtonDown(MouseButton.Left))
    {
        var delta = Raylib.GetMouseDelta();
        camera.Orbit(-delta.X * 0.005f, delta.Y * 0.005f);
        manualInput = true;
    }

    if (Raylib.IsMouseButtonDown(MouseButton.Right) || Raylib.IsMouseButtonDown(MouseButton.Middle))
    {
        var delta = Raylib.GetMouseDelta();
        var panScale = camera.Distance * 0.0015f;
        camera.Pan(-delta.X * panScale, delta.Y * panScale);
        manualInput = true;
    }

    // Zoom: wheel, or Z / X keys.
    var wheel = Raylib.GetMouseWheelMove();
    if (wheel != 0)
    {
        camera.Zoom(wheel);
        manualInput = true;
    }

    if (Raylib.IsKeyDown(KeyboardKey.Z)) { camera.Zoom(12f * dt); manualInput = true; }
    if (Raylib.IsKeyDown(KeyboardKey.X)) { camera.Zoom(-12f * dt); manualInput = true; }

    // Movement: WASD flies along the view, Q/E moves vertically, arrows pan.
    if (Raylib.IsKeyDown(KeyboardKey.W)) { camera.Move(moveSpeed, 0, 0); manualInput = true; }
    if (Raylib.IsKeyDown(KeyboardKey.S)) { camera.Move(-moveSpeed, 0, 0); manualInput = true; }
    if (Raylib.IsKeyDown(KeyboardKey.A)) { camera.Move(0, -moveSpeed, 0); manualInput = true; }
    if (Raylib.IsKeyDown(KeyboardKey.D)) { camera.Move(0, moveSpeed, 0); manualInput = true; }
    if (Raylib.IsKeyDown(KeyboardKey.Q)) { camera.Lift(moveSpeed); manualInput = true; }
    if (Raylib.IsKeyDown(KeyboardKey.E)) { camera.Lift(-moveSpeed); manualInput = true; }

    if (Raylib.IsKeyDown(KeyboardKey.Up)) { camera.Pan(moveSpeed, 0); manualInput = true; }
    if (Raylib.IsKeyDown(KeyboardKey.Down)) { camera.Pan(-moveSpeed, 0); manualInput = true; }
    if (Raylib.IsKeyDown(KeyboardKey.Left)) { camera.Pan(0, -moveSpeed); manualInput = true; }
    if (Raylib.IsKeyDown(KeyboardKey.Right)) { camera.Pan(0, moveSpeed); manualInput = true; }

    // Taking manual control interrupts an animated flight and ends the tour.
    if (manualInput)
    {
        camera.CancelFlight();
        tour = null;
    }

    if (Raylib.IsKeyPressed(KeyboardKey.R))
    {
        camera.Reset();
        focusIndex = SolIndex(stars);
        targetIndex = null;
        selected = null;
        travelledLightYears = 0;
        neighbours = StarNeighbourhood.Nearest(stars, PositionOf(stars, focusIndex), 7).ToList();
    }

    if (Raylib.IsKeyPressed(KeyboardKey.U)) showUnnamed = !showUnnamed;
    if (Raylib.IsKeyPressed(KeyboardKey.N)) showLabels = !showLabels;
    if (Raylib.IsKeyPressed(KeyboardKey.G)) showGrid = !showGrid;
    if (Raylib.IsKeyPressed(KeyboardKey.M)) showMinimap = !showMinimap;

    if (Raylib.IsKeyPressed(KeyboardKey.P))
    {
        photoMode = !photoMode;
        if (photoMode)
        {
            tour = null;
            photoHintTimer = 4f;
        }
    }

    if (photoMode && Raylib.IsKeyPressed(KeyboardKey.F12))
    {
        photoRequested = true;
    }

    if (Raylib.IsKeyPressed(KeyboardKey.C))
    {
        measureMode = !measureMode;
        if (!measureMode)
        {
            measureFirst = null;
            measureSecond = null;
        }
    }

    // Open the search palette. "/" is the quick key; Ctrl+F also works. Plain F toggles filters.
    var control = Raylib.IsKeyDown(KeyboardKey.LeftControl) || Raylib.IsKeyDown(KeyboardKey.RightControl);
    if (Raylib.IsKeyPressed(KeyboardKey.Slash) || (control && Raylib.IsKeyPressed(KeyboardKey.F)))
    {
        searchOpen = true;
        searchQuery = string.Empty;
        searchResults.Clear();
        searchHighlight = 0;
        tour = null;
        photoMode = false;
    }
    else if (Raylib.IsKeyPressed(KeyboardKey.F))
    {
        showFilters = !showFilters;
    }

    if (showFilters)
    {
        if (Raylib.IsKeyPressed(KeyboardKey.LeftBracket)) StepDistance(-1);
        if (Raylib.IsKeyPressed(KeyboardKey.RightBracket)) StepDistance(1);
        if (Raylib.IsKeyPressed(KeyboardKey.Comma)) StepMagnitude(-1);
        if (Raylib.IsKeyPressed(KeyboardKey.Period)) StepMagnitude(1);
    }

    if (Raylib.IsKeyPressed(KeyboardKey.T))
    {
        if (tour is null)
        {
            StartTour();
            measureMode = false;
            measureFirst = null;
            measureSecond = null;
        }
        else
        {
            tour = null;
        }
    }

    if (tour is not null)
    {
        if (Raylib.IsKeyPressed(KeyboardKey.Space)) AdvanceTour(1);
        if (Raylib.IsKeyPressed(KeyboardKey.Backspace)) AdvanceTour(-1);
    }
    }

    var wasFlying = camera.IsFlying;
    camera.Update(dt);

    // Landing: centre the local list on the star we just flew to. The opening fly-in just resets
    // the travel counter so it measures the user's own flying.
    if (wasFlying && !camera.IsFlying)
    {
        if (targetIndex is int landedIndex)
        {
            focusIndex = landedIndex;
            selected = tour is null ? landedIndex : null;
            travelledLightYears = 0;
            neighbours = StarNeighbourhood.Nearest(stars, PositionOf(stars, focusIndex), 7).ToList();
            targetIndex = null;
        }
        else
        {
            travelledLightYears = 0;
        }
    }

    if (tour is not null)
    {
        tourElapsed += dt;
        if (tourElapsed >= TourStopSeconds)
        {
            if (!tour.Next())
            {
                tour = null;
            }
            else
            {
                StartTourStop();
            }
        }
    }

    var cameraPosition = camera.Position;
    var velocity = cameraPosition - previousCameraPosition;
    previousCameraPosition = cameraPosition;
    travelledLightYears += velocity.Length() * Star.LightYearsPerParsec;
    var dustRadius = Math.Clamp(camera.Distance * 0.09f, 0.3f, 8f);
    dust.Update(cameraPosition, dustRadius);

    int? hovered = null;
    const int listX = 12;
    var listY = 220;
    int? listHover = null;

    if (searchOpen)
    {
        UpdateSearchMouse(mouse);
    }
    else
    {
    // Panels take priority over the sky: stars behind them are not picked, and clicks change
    // filters or fly to a list row.
    var listBounds = LocalStarPanel.Bounds(listX, listY, neighbours.Count);
    var overList = Raylib.CheckCollisionPointRec(mouse, listBounds);
    var overFilters = showFilters && Raylib.CheckCollisionPointRec(mouse, FilterPanel.Bounds(filterX, filterY));
    var overMap = showMinimap && Raylib.CheckCollisionPointRec(mouse, Minimap.Bounds(mapX, mapY));
    var measureVisible = measureMode || (measureFirst is not null && measureSecond is not null);
    var overMeasure = measureVisible && Raylib.CheckCollisionPointRec(mouse, MeasurementPanel.Bounds(measurePanelX, measurePanelY));
    listHover = LocalStarPanel.HitTest(mouse, listX, listY, neighbours.Count);

    hovered = overList || overFilters || overMap || overMeasure || tour is not null
        ? null
        : field.Pick(camera.Camera, mouse, ScreenWidth, ScreenHeight, showUnnamed, filter: filter);

    if (Raylib.IsMouseButtonReleased(MouseButton.Left) && !pressMoved)
    {
        if (overFilters)
        {
            ApplyFilterAction(FilterPanel.HitTest(mouse, filterX, filterY));
        }
        else if (overMeasure)
        {
            // The panel is read-only; clicking it should not change the selection.
        }
        else if (listHover is int row)
        {
            FlyToStar(neighbours[row].Index);
        }
        else if (hovered is int picked)
        {
            if (measureMode)
            {
                UpdateMeasurement(picked);
            }
            else
            {
                FlyToStar(picked);
            }
        }
        else
        {
            selected = null;
        }
    }

    // Number keys 1–7 fly to the matching row without using the mouse.
    for (var i = 0; i < Math.Min(7, neighbours.Count); i++)
    {
        if (Raylib.IsKeyPressed((KeyboardKey)((int)KeyboardKey.One + i)))
        {
            FlyToStar(neighbours[i].Index);
        }
    }

    if (Raylib.IsKeyPressed(KeyboardKey.Escape))
    {
        if (photoMode)
        {
            photoMode = false;
        }
        else if (measureMode || measureFirst is not null || measureSecond is not null)
        {
            measureMode = false;
            measureFirst = null;
            measureSecond = null;
        }
        else if (tour is not null)
        {
            tour = null;
        }
        else if (selected is not null)
        {
            selected = null;
        }
        else
        {
            running = false;
        }
    }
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

    field.Draw(camera.Camera, showUnnamed, showLabels, (float)Raylib.GetTime(), filter);

    if (!photoMode && measureFirst is int lineFirst && measureSecond is int lineSecond)
    {
        Raylib.BeginMode3D(camera.Camera);
        Raylib.DrawLine3D(
            field.PositionOf(lineFirst),
            field.PositionOf(lineSecond),
            new Color(110, 220, 255, 255));
        Raylib.EndMode3D();
    }

    if (!photoMode)
    {
    if (tour is null)
    {
    // Highlight the star under the cursor, and any pinned star.
    if (hovered is int hoverIndex)
    {
        DrawRing(field.Project(camera.Camera, hoverIndex, ScreenWidth, ScreenHeight), new Color(255, 255, 255, 170));
    }

    if (selected is int selectedIndex)
    {
        DrawRing(field.Project(camera.Camera, selectedIndex, ScreenWidth, ScreenHeight), new Color(120, 200, 255, 255));
    }

    if (measureFirst is int markerFirst)
    {
        DrawMarker(field.Project(camera.Camera, markerFirst, ScreenWidth, ScreenHeight), "A", new Color(120, 220, 255, 255));
    }

    if (measureSecond is int markerSecond)
    {
        DrawMarker(field.Project(camera.Camera, markerSecond, ScreenWidth, ScreenHeight), "B", new Color(255, 190, 120, 255));
    }

    var focusStar = stars.Stars[focusIndex];
    var focusPosition = PositionOf(stars, focusIndex);
    var focusLine = $"Focus: {focusStar.DisplayName}   {FlightMath.DistanceLightYears(Vector3.Zero, focusPosition):0.0} ly from the Sun";
    var navLine =
        $"Bearing {FlightMath.BearingDegrees(focusPosition):0}°   Path {FlightMath.PathDegrees(focusPosition):+0;-0;0}°   Travelled {travelledLightYears:0.0} ly";

    var targetLine = "Click a star or list row to fly there";
    if (targetIndex is int readoutTarget)
    {
        var targetPosition = PositionOf(stars, readoutTarget);
        var delta = targetPosition - focusPosition;
        targetLine =
            $"Target: {stars.Stars[readoutTarget].DisplayName}   " +
            $"{FlightMath.DistanceLightYears(focusPosition, targetPosition):0.0} ly   " +
            $"bearing {FlightMath.BearingDegrees(delta):0}°   path {FlightMath.PathDegrees(delta):+0;-0;0}°";
    }

    DrawHud(camera, field, showUnnamed, showLabels, showGrid, showFilters, showMinimap, measureMode, boost > 1f, selected is not null, filter, focusLine, navLine, targetLine);

    int? activeRow = null;
    if (targetIndex is int activeTarget)
    {
        var row = neighbours.FindIndex(n => n.Index == activeTarget);
        if (row >= 0)
        {
            activeRow = row;
        }
    }

    LocalStarPanel.Draw(neighbours, focusStar.DisplayName, listX, listY, listHover, activeRow);

    if (showFilters)
    {
        FilterPanel.Draw(
            filter,
            field.VisibleCount(showUnnamed, filter),
            field.StarCount,
            filterX,
            filterY,
            mouse);
    }

    if (showMinimap)
    {
        Minimap.Draw(
            stars,
            field,
            camera.Camera,
            focusPosition,
            focusStar.DisplayName,
            mapX,
            mapY,
            showUnnamed,
            filter,
            targetIndex);
    }

    if (measureMode || (measureFirst is not null && measureSecond is not null))
    {
        var first = measureFirst is int firstIndex ? stars.Stars[firstIndex].DisplayName : null;
        var second = measureSecond is int secondIndex ? stars.Stars[secondIndex].DisplayName : null;
        var pair = measureFirst is int pairFirst && measureSecond is int pairSecond
            ? StarMeasurement.Between(stars.Stars, pairFirst, pairSecond)
            : null;

        MeasurementPanel.Draw(measureMode, first, second, pair, measurePanelX, measurePanelY);
    }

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
    }
    else
    {
        TourOverlay.Draw(tour, camera.IsFlying, tourElapsed);
    }
    }

    if (photoMode)
    {
        DrawPhotoOverlay(photoMessageTimer > 0f ? photoMessage : string.Empty, photoHintTimer > 0f);
    }

    if (searchOpen)
    {
        SearchPanel.Draw(searchQuery, searchResults, searchHighlight, mouse, searchPanelX, searchPanelY);
    }

    Raylib.EndDrawing();

    if (photoRequested)
    {
        var fileName = PhotoMode.FileName(DateTime.Now);
        Raylib.TakeScreenshot(fileName);
        photoMessage = PhotoMode.SavedMessage(fileName);
        photoMessageTimer = 3f;
        photoRequested = false;
    }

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
    bool showFilters,
    bool showMinimap,
    bool measuring,
    bool boosting,
    bool hasSelection,
    StarFilter filter,
    string focusLine,
    string navLine,
    string targetLine)
{
    var visible = field.VisibleCount(showUnnamed, filter);
    var panel = new Color(0, 0, 0, 175);

    Raylib.DrawRectangle(12, 12, 560, 204, panel);
    Raylib.DrawText("3D Star Chart", 24, 22, 22, Color.RayWhite);
    Raylib.DrawText($"Stars: {visible} / {field.StarCount}   Named: {field.NamedCount}   Labelled: {field.LabelCandidateCount}", 24, 50, 16, Color.LightGray);
    Raylib.DrawText($"Zoom: {camera.Distance:0.0} pc   (target {camera.DesiredDistance:0.0})", 24, 72, 16, Color.LightGray);
    Raylib.DrawText(focusLine, 24, 94, 15, Color.SkyBlue);
    Raylib.DrawText(navLine, 24, 116, 15, Color.SkyBlue);
    Raylib.DrawText(targetLine, 24, 138, 14, new Color(255, 215, 150, 255));
    Raylib.DrawText($"FPS: {Raylib.GetFPS()}{(boosting ? "   BOOST x5" : string.Empty)}", 24, 160, 14, Color.DarkGray);

    var toggles = $"Unnamed {(showUnnamed ? "ON" : "OFF")}  |  Labels {(showLabels ? "ON" : "OFF")}  |  Grid {(showGrid ? "ON" : "OFF")}";
    var modes = $"Filters {(showFilters ? "ON" : "OFF")}  |  Map {(showMinimap ? "ON" : "OFF")}" +
                (measuring ? "  |  MEASURE" : string.Empty) +
                (hasSelection ? "  |  PINNED" : string.Empty);
    Raylib.DrawText(toggles, 24, 181, 13, Color.SkyBlue);
    Raylib.DrawText(modes, 24, 197, 13, Color.SkyBlue);

    Raylib.DrawRectangle(12, ScreenHeight - 104, 940, 92, panel);
    Raylib.DrawText("Click a star or list row to fly there   |   1-7: fly to a local star   |   R: reset", 24, ScreenHeight - 94, 16, Color.SkyBlue);
    Raylib.DrawText("Wheel or Z/X zoom   |   Left drag orbit   |   Right drag pan   |   Shift boost x5   |   Hover = details", 24, ScreenHeight - 70, 16, Color.LightGray);
    Raylib.DrawText("W/S fly   A/D strafe   Q/E up-down   Arrows pan   T tour   P photo   C measure   ESC quit", 24, ScreenHeight - 46, 16, Color.LightGray);
}

static Vector3 PositionOf(StarCollection stars, int index)
{
    var star = stars.Stars[index];
    return new Vector3((float)star.X, (float)star.Y, (float)star.Z);
}

static int SolIndex(StarCollection stars) =>
    Enumerable.Range(0, stars.Count).First(index => stars.Stars[index].DisplayName == "Sol");

int FindStarIndex(string name)
{
    for (var i = 0; i < stars.Count; i++)
    {
        if (string.Equals(stars.Stars[i].DisplayName, name, StringComparison.OrdinalIgnoreCase))
        {
            return i;
        }
    }

    return -1;
}

void UpdateMeasurement(int picked)
{
    if (measureFirst is null || measureSecond is not null)
    {
        measureFirst = picked;
        measureSecond = null;
    }
    else if (picked == measureFirst)
    {
        measureFirst = null;
    }
    else
    {
        measureSecond = picked;
    }
}

static void DrawMarker(Vector2? position, string label, Color colour)
{
    if (position is not Vector2 point)
    {
        return;
    }

    Raylib.DrawCircleLines((int)point.X, (int)point.Y, 10f, colour);
    Raylib.DrawCircleLines((int)point.X, (int)point.Y, 11f, colour);
    Raylib.DrawText(label, (int)point.X + 13, (int)point.Y - 18, 16, colour);
}

void DrawPhotoOverlay(string message, bool showHint)
{
    if (showHint)
    {
        const string hint = "PHOTO MODE   P exit   F12 save";
        var hintWidth = Raylib.MeasureText(hint, 13);
        Raylib.DrawRectangle(ScreenWidth - hintWidth - 36, ScreenHeight - 40, hintWidth + 24, 28, new Color(0, 0, 0, 150));
        Raylib.DrawText(hint, ScreenWidth - hintWidth - 24, ScreenHeight - 33, 13, new Color(175, 195, 218, 255));
    }

    if (string.IsNullOrEmpty(message))
    {
        return;
    }

    var width = Raylib.MeasureText(message, 15);
    Raylib.DrawRectangle(
        (ScreenWidth - width) / 2 - 16,
        ScreenHeight - 86,
        width + 32,
        34,
        new Color(6, 10, 18, 225));
    Raylib.DrawRectangleLines(
        (ScreenWidth - width) / 2 - 16,
        ScreenHeight - 86,
        width + 32,
        34,
        new Color(70, 110, 160, 255));
    Raylib.DrawText(message, (ScreenWidth - width) / 2, ScreenHeight - 76, 15, new Color(200, 225, 255, 255));
}

void StartTour()
{
    tour = new StarTour(stars.Stars);
    if (tour.IsEmpty)
    {
        tour = null;
        return;
    }

    tour.Reset();
    StartTourStop();
}

void StartTourStop()
{
    if (tour is null || tour.IsEmpty)
    {
        tour = null;
        return;
    }

    var stop = tour.Current;
    camera.FlyTo(PositionOf(stars, stop.StarIndex), stop.ViewDistance, 2.4f);
    targetIndex = stop.StarIndex;
    tourElapsed = 0f;
}

void AdvanceTour(int direction)
{
    if (tour is null)
    {
        return;
    }

    if (direction > 0)
    {
        if (!tour.Next())
        {
            tour = null;
            return;
        }
    }
    else if (!tour.Previous())
    {
        return;
    }

    StartTourStop();
}

void StepDistance(int direction)
{
    var index = Array.FindIndex(
        distancePresets,
        preset => (double.IsPositiveInfinity(preset) && double.IsPositiveInfinity(filter.MaxDistanceLightYears)) ||
                  Math.Abs(preset - filter.MaxDistanceLightYears) < 0.01);

    if (index < 0)
    {
        index = Math.Max(0, Array.FindLastIndex(distancePresets, preset => preset <= filter.MaxDistanceLightYears));
    }

    var next = Math.Clamp(index + direction, 0, distancePresets.Length - 1);
    filter = filter with { MaxDistanceLightYears = distancePresets[next] };
}

void StepMagnitude(int direction)
{
    var index = Array.FindIndex(
        magnitudePresets, preset => Math.Abs(preset - filter.MaxMagnitude) < 0.01);

    if (index < 0)
    {
        index = Math.Max(0, Array.FindLastIndex(magnitudePresets, preset => preset <= filter.MaxMagnitude));
    }

    var next = Math.Clamp(index + direction, 0, magnitudePresets.Length - 1);
    filter = filter with { MaxMagnitude = magnitudePresets[next] };
}

void ApplyFilterAction(FilterAction action)
{
    switch (action.Kind)
    {
        case FilterActionKind.Spectral:
            filter = filter with
            {
                SpectralClass = action.SpectralClass == '\0' ? null : action.SpectralClass,
            };
            break;
        case FilterActionKind.NamedOnly:
            filter = filter with { NamedOnly = !filter.NamedOnly };
            break;
        case FilterActionKind.DistanceDown:
            StepDistance(-1);
            break;
        case FilterActionKind.DistanceUp:
            StepDistance(1);
            break;
        case FilterActionKind.MagnitudeDown:
            StepMagnitude(-1);
            break;
        case FilterActionKind.MagnitudeUp:
            StepMagnitude(1);
            break;
    }
}

void RefreshSearch()
{
    searchResults = StarSearch.Search(stars.Stars, searchQuery, 8).ToList();
    searchHighlight = 0;
}

void UpdateSearchKeyboard()
{
    var changed = false;
    int pressed;
    while ((pressed = Raylib.GetCharPressed()) != 0)
    {
        if (pressed >= 32 && pressed <= 126 && searchQuery.Length < 48)
        {
            searchQuery += (char)pressed;
            changed = true;
        }
    }

    if (Raylib.IsKeyPressed(KeyboardKey.Backspace) && searchQuery.Length > 0)
    {
        searchQuery = searchQuery[..^1];
        changed = true;
    }

    if (changed)
    {
        RefreshSearch();
    }

    if (searchResults.Count > 0)
    {
        if (Raylib.IsKeyPressed(KeyboardKey.Down))
        {
            searchHighlight = (searchHighlight + 1) % searchResults.Count;
        }

        if (Raylib.IsKeyPressed(KeyboardKey.Up))
        {
            searchHighlight = (searchHighlight - 1 + searchResults.Count) % searchResults.Count;
        }
    }

    if (Raylib.IsKeyPressed(KeyboardKey.Enter) || Raylib.IsKeyPressed(KeyboardKey.KpEnter))
    {
        if (searchResults.Count > 0)
        {
            FlyToStar(searchResults[Math.Clamp(searchHighlight, 0, searchResults.Count - 1)].Index);
        }

        searchOpen = false;
    }

    if (Raylib.IsKeyPressed(KeyboardKey.Escape))
    {
        searchOpen = false;
    }
}

void UpdateSearchMouse(Vector2 mouse)
{
    if (!Raylib.IsMouseButtonReleased(MouseButton.Left) || pressMoved)
    {
        return;
    }

    var bounds = SearchPanel.Bounds(searchPanelX, searchPanelY, searchResults.Count);
    if (SearchPanel.HitTest(mouse, searchPanelX, searchPanelY, searchResults.Count) is int row)
    {
        FlyToStar(searchResults[row].Index);
        searchOpen = false;
    }
    else if (!Raylib.CheckCollisionPointRec(mouse, bounds))
    {
        searchOpen = false;
    }
}

void FlyToStar(int index)
{
    var destination = PositionOf(stars, index);
    var distanceLy = FlightMath.DistanceLightYears(camera.Target, destination);
    var duration = Math.Clamp(0.7f + (float)Math.Log10(1 + distanceLy) * 0.9f, 0.8f, 3f);

    camera.FlyTo(destination, 1.2f, duration);
    targetIndex = index;
    selected = index;
}
