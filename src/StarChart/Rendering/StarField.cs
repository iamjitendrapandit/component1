using System.Numerics;
using Raylib_cs;
using StarChart.Models;

namespace StarChart.Rendering;

/// <summary>
/// Draws a <see cref="StarCollection"/> as a 3D point cloud, with optional labels and filtering.
/// Positions and colours are precomputed once so drawing stays cheap.
/// </summary>
public sealed class StarField
{
    private const double BrightestMagnitude = -1.5;
    private const double FaintestMagnitude = 8.0;
    private const int MaxLabels = 45;

    private readonly StarCollection _stars;
    private readonly Vector3[] _positions;
    private readonly Color[] _colours;
    private readonly float[] _sizes;
    private readonly bool[] _hasProperName;
    private readonly int[] _labelCandidates;

    public StarField(StarCollection stars)
    {
        _stars = stars;
        var count = stars.Count;

        _positions = new Vector3[count];
        _colours = new Color[count];
        _sizes = new float[count];
        _hasProperName = new bool[count];

        for (var i = 0; i < count; i++)
        {
            var star = stars.Stars[i];
            _positions[i] = new Vector3((float)star.X, (float)star.Y, (float)star.Z);
            _colours[i] = SpectralColours.FromSpectralType(star.SpectralType, star.ColourIndex);
            _sizes[i] = SizeForMagnitude(star.ApparentMagnitude);
            _hasProperName[i] = star.HasProperName;
        }

        _labelCandidates = Enumerable.Range(0, count)
            .Where(i => _hasProperName[i])
            .OrderBy(i => stars.Stars[i].ApparentMagnitude)
            .ToArray();
    }

    /// <summary>Total number of stars in the field.</summary>
    public int StarCount => _positions.Length;

    /// <summary>Number of stars that carry a proper name and can be labelled.</summary>
    public int NamedCount => _labelCandidates.Length;

    /// <summary>World position of a star, in parsecs.</summary>
    public Vector3 PositionOf(int index) => _positions[index];

    /// <summary>Draw size of a star, in parsecs.</summary>
    public float SizeOf(int index) => _sizes[index];

    /// <summary>Display colour of a star.</summary>
    public Color ColourOf(int index) => _colours[index];

    /// <summary>Number of stars that would be drawn with the given filter.</summary>
    public int VisibleCount(bool includeUnnamed)
    {
        if (includeUnnamed)
        {
            return StarCount;
        }

        return _hasProperName.Count(named => named);
    }

    /// <summary>
    /// Maps apparent magnitude to a draw size in parsecs. Brighter stars are larger; the mapping is
    /// deliberately exaggerated because a linear one is invisible at this scale.
    /// </summary>
    public static float SizeForMagnitude(double magnitude)
    {
        var range = FaintestMagnitude - BrightestMagnitude;
        var brightness = (float)Math.Clamp((FaintestMagnitude - magnitude) / range, 0, 1);
        return 0.12f + 0.55f * brightness * brightness;
    }

    /// <summary>Draws the star field in 3D, then its labels in screen space.</summary>
    public void Draw(Camera3D camera, bool includeUnnamed, bool drawLabels)
    {
        Raylib.BeginMode3D(camera);

        // The Sun, for orientation.
        Raylib.DrawSphere(Vector3.Zero, 0.35f, new Color(255, 220, 140, 255));

        for (var i = 0; i < _positions.Length; i++)
        {
            if (!includeUnnamed && !_hasProperName[i])
            {
                continue;
            }

            var size = _sizes[i];
            Raylib.DrawCube(_positions[i], size, size, size, _colours[i]);
        }

        Raylib.EndMode3D();

        if (drawLabels)
        {
            DrawLabels(camera);
        }
    }

    /// <summary>
    /// Chooses which labels to show: the brightest named stars that project inside the viewport,
    /// capped at <see cref="MaxLabels"/> to keep the chart readable.
    /// </summary>
    public IReadOnlyList<(int Index, Vector2 ScreenPosition)> SelectLabels(
        Camera3D camera, int screenWidth, int screenHeight)
    {
        var result = new List<(int, Vector2)>();
        var occupied = new List<(float X, float Y, float Width, float Height)>();
        var view = Matrix4x4.CreateLookAt(camera.Position, camera.Target, camera.Up);
        var aspect = (float)screenWidth / MathF.Max(1, screenHeight);
        var projection = Matrix4x4.CreatePerspectiveFieldOfView(
            camera.FovY * MathF.PI / 180f, aspect, 0.05f, 5000f);
        var viewProjection = view * projection;

        foreach (var index in _labelCandidates)
        {
            if (result.Count >= MaxLabels)
            {
                break;
            }

            var clip = Vector4.Transform(new Vector4(_positions[index], 1f), viewProjection);
            if (clip.W <= 0.0001f)
            {
                continue;
            }

            var ndc = new Vector3(clip.X / clip.W, clip.Y / clip.W, clip.Z / clip.W);

            var x = (ndc.X * 0.5f + 0.5f) * screenWidth;
            var y = (1f - (ndc.Y * 0.5f + 0.5f)) * screenHeight;

            if (x < 0 || x > screenWidth || y < 0 || y > screenHeight)
            {
                continue;
            }

            // Skip a label if its box would overlap one already placed, so the centre of the
            // chart stays readable instead of turning into a wall of text.
            var width = _stars.Stars[index].DisplayName.Length * 7f + 12f;
            var box = (X: x + 4f, Y: y - 8f, Width: width, Height: 16f);
            if (occupied.Any(other => Overlaps(other, box)))
            {
                continue;
            }

            occupied.Add(box);
            result.Add((index, new Vector2(x, y)));
        }

        return result;
    }

    private static bool Overlaps(
        (float X, float Y, float Width, float Height) a,
        (float X, float Y, float Width, float Height) b) =>
        a.X < b.X + b.Width && b.X < a.X + a.Width &&
        a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;

    private void DrawLabels(Camera3D camera)
    {
        var width = Raylib.GetScreenWidth();
        var height = Raylib.GetScreenHeight();

        foreach (var (index, screen) in SelectLabels(camera, width, height))
        {
            var star = _stars.Stars[index];
            var label = star.HasProperName
                ? star.DisplayName
                : $"{star.DisplayName} ({star.DistanceLightYears:0.#} ly)";
            var colour = Lighten(_colours[index]);
            Raylib.DrawText(label, (int)screen.X + 4, (int)screen.Y - 6, 14, colour);
        }
    }

    private static Color Lighten(Color colour) => new(
        (byte)Math.Min(255, colour.R + 70),
        (byte)Math.Min(255, colour.G + 70),
        (byte)Math.Min(255, colour.B + 70),
        (byte)255);
}
