using Raylib_cs;

const int ScreenWidth = 1280;
const int ScreenHeight = 720;

Raylib.InitWindow(ScreenWidth, ScreenHeight, "Star Chart — ASE Component 1");
Raylib.SetTargetFPS(60);

while (!Raylib.WindowShouldClose())
{
    Raylib.BeginDrawing();
    Raylib.ClearBackground(Color.Black);
    Raylib.DrawText("Star Chart setup OK — press ESC to exit", 24, 24, 20, Color.RayWhite);
    Raylib.EndDrawing();
}

Raylib.CloseWindow();
