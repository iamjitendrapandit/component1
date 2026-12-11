using System.Numerics;
using Raylib_cs;
using StarChart.Models;
using StarChart.Navigation;

namespace StarChart.Rendering;

/// <summary>
/// A top-down local map drawn in the corner of the screen. Shows stars within a fixed radius of the
/// current focus, the camera's horizontal position and a wedge for where the camera is looking.
/// </summary>
public static class Minimap
{
    public const int Size = 224;
    public const float RangeLightYears = 25f;

    private const int Padding = 12;
    private static readonly Color Background = new(4, 6, 12, 220);
    private static readonly Color Border = new(70, 96, 140, 255);
    private static readonly Color Grid = new(35, 52, 78, 180);
    private static readonly Color TitleColour = new(140, 200, 255, 255);
    private static readonly Color HintColour = new(115, 132, 158, 255);
    private static readonly Color FocusColour = new(120, 210, 255, 255);
    private static readonly Color CameraColour = new(255, 210, 130, 255);
    private static readonly Color TargetColour = new(255, 150, 110, 255);

    public static Rectangle Bounds(int x, int y) => new(x, y, Size, Size);

    public static void Draw(
        StarCollection stars,
        StarField field,
        Camera3D camera,
        Vector3 focus,
        string focusName,
        int x,
        int y,
        bool includeUnnamed,
        StarFilter? filter,
        int? targetIndex)
    {
        var centre = new Vector2(x + Size / 2f, y + Size / 2f);
        var radius = Size / 2f - 3f;

        Raylib.DrawCircleV(centre, radius, Background);
        Raylib.DrawCircleLines((int)centre.X, (int)centre.Y, radius, Border);
        Raylib.DrawCircleLines((int)centre.X, (int)centre.Y, radius * 0.5f, Grid);

        var scale = StarMap.ScaleFor(radius, RangeLightYears);
        var drawn = 0;

        for (var i = 0; i < stars.Count; i++)
        {
            var star = stars.Stars[i];
            if (!includeUnnamed && !star.HasProperName)
            {
                continue;
            }

            if (filter is not null && !filter.Matches(star))
            {
                continue;
            }

            var world = new Vector3((float)star.X, (float)star.Y, (float)star.Z);
            if (StarMap.HorizontalDistanceLightYears(world, focus) > RangeLightYears)
            {
                continue;
            }

            var point = centre + StarMap.ProjectLightYears(world, focus, scale);
            var brightness = StarField.Brightness(star.ApparentMagnitude);
            var dot = 0.8f + 1.8f * brightness;
            var colour = field.ColourOf(i);
            colour.A = (byte)(110 + 125 * brightness);
            Raylib.DrawCircleV(point, dot, colour);
            drawn++;

            if (targetIndex == i)
            {
                Raylib.DrawCircleLines((int)point.X, (int)point.Y, 6f, TargetColour);
            }
        }

        // Focus marker.
        Raylib.DrawCircleLines((int)centre.X, (int)centre.Y, 5f, FocusColour);
        Raylib.DrawCircleV(centre, 1.6f, FocusColour);

        // Camera marker and viewing wedge. The camera can fly outside the mapped radius, so clamp
        // it to the rim rather than lose it.
        var cameraWorld = camera.Position;
        var raw = StarMap.ProjectLightYears(cameraWorld, focus, scale);
        var cameraPoint = centre + StarMap.ClampToCircle(raw, radius - 6f);
        var heading = StarMap.Heading(camera.Target - camera.Position);
        var side = new Vector2(-heading.Y, heading.X);
        Raylib.DrawTriangle(
            cameraPoint,
            cameraPoint + heading * 13f + side * 5f,
            cameraPoint + heading * 13f - side * 5f,
            CameraColour);
        Raylib.DrawCircleV(cameraPoint, 2f, CameraColour);

        Raylib.DrawText("LOCAL MAP", x + Padding, y + Padding, 12, TitleColour);
        Raylib.DrawText($"{RangeLightYears:0} ly", x + Padding, y + Size - 22, 11, HintColour);
        var count = $"{drawn} stars";
        Raylib.DrawText(count, x + Size - Raylib.MeasureText(count, 11) - Padding, y + Size - 22, 11, HintColour);

        var label = focusName.Length > 18 ? focusName[..18] : focusName;
        var labelWidth = Raylib.MeasureText(label, 12);
        Raylib.DrawText(label, (int)(centre.X - labelWidth / 2f), (int)(centre.Y + 10), 12, FocusColour);
    }
}
