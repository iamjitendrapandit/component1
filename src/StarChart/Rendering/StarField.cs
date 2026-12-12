using System.Numerics;
using Raylib_cs;
using StarChart.Models;

namespace StarChart.Rendering;

/// <summary>
/// Draws a <see cref="StarCollection"/> as glowing round stars with a soft coloured aura and a
/// subtle per-star twinkle. Positions, colours and sizes are precomputed; the glow sprite is shared.
/// </summary>
public sealed class StarField : IDisposable
{
    private const double BrightestMagnitude = -1.5;
    private const double FaintestMagnitude = 8.0;
    private const int MaxLabels = 45;
    private const float GlowScale = 2.6f;
    private const int SpriteSize = 128;
    private const int ChunkSize = 1500;

    private readonly StarCollection _stars;
    private readonly Vector3[] _positions;
    private readonly Color[] _colours;
    private readonly float[] _sizes;
    private readonly float[] _alpha;
    private readonly float[] _twinklePhase;
    private readonly float[] _twinkleSpeed;
    private readonly float[] _twinkleAmplitude;
    private readonly bool[] _hasProperName;
    private readonly int[] _labelCandidates;

    private Texture2D _glow;
    private bool _glowReady;

    public StarField(StarCollection stars)
    {
        _stars = stars;
        var count = stars.Count;

        _positions = new Vector3[count];
        _colours = new Color[count];
        _sizes = new float[count];
        _alpha = new float[count];
        _twinklePhase = new float[count];
        _twinkleSpeed = new float[count];
        _twinkleAmplitude = new float[count];
        _hasProperName = new bool[count];

        for (var i = 0; i < count; i++)
        {
            var star = stars.Stars[i];
            var brightness = Brightness(star.ApparentMagnitude);

            _positions[i] = new Vector3((float)star.X, (float)star.Y, (float)star.Z);
            _colours[i] = SpectralColours.FromSpectralType(star.SpectralType, star.ColourIndex);
            _sizes[i] = SizeForMagnitude(star.ApparentMagnitude);
            _alpha[i] = 0.55f + 0.45f * brightness;
            _hasProperName[i] = star.HasProperName;

            // Deterministic pseudo-random values so the twinkle is stable between frames.
            var seed = star.Id * 0.6180339887f % 1f;
            _twinklePhase[i] = seed * MathF.Tau;
            _twinkleSpeed[i] = 0.7f + star.Id % 5 * 0.13f;
            _twinkleAmplitude[i] = 0.05f + 0.10f * (1f - brightness);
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

    /// <summary>Draw size of a star, in parsecs, before the glow scale is applied.</summary>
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
    /// Normalised brightness for an apparent magnitude, where 1 is the brightest star in the
    /// catalogue and 0 is the faintest.
    /// </summary>
    public static float Brightness(double magnitude) =>
        (float)Math.Clamp((FaintestMagnitude - magnitude) / (FaintestMagnitude - BrightestMagnitude), 0, 1);

    /// <summary>
    /// Maps apparent magnitude to a draw size in parsecs. Brighter stars are larger; the mapping is
    /// deliberately exaggerated because a linear one is invisible at this scale.
    /// </summary>
    public static float SizeForMagnitude(double magnitude)
    {
        var brightness = Brightness(magnitude);
        return 0.12f + 0.55f * brightness * brightness;
    }

    /// <summary>
    /// The twinkle multiplier for a star at a given time. Stays within ±15% so the chart pulses
    /// gently instead of flashing.
    /// </summary>
    public float TwinkleFactor(int index, float time)
    {
        var wave = MathF.Sin(time * _twinkleSpeed[index] + _twinklePhase[index]);
        return Math.Clamp(1f + _twinkleAmplitude[index] * wave, 0.8f, 1.2f);
    }

    /// <summary>Draws the star field in 3D, then its labels in screen space.</summary>
    public void Draw(Camera3D camera, bool includeUnnamed, bool drawLabels, float time)
    {
        EnsureGlowTexture();

        Raylib.BeginMode3D(camera);

        var forward = Vector3.Normalize(camera.Target - camera.Position);
        var right = Vector3.Cross(forward, camera.Up);
        right = right.LengthSquared() < 1e-6f ? Vector3.UnitX : Vector3.Normalize(right);
        var up = Vector3.Normalize(Vector3.Cross(right, forward));

        Rlgl.SetBlendMode(BlendMode.Additive);
        Rlgl.SetTexture(_glow.Id);

        // The Sun: a golden aura with a hot white core.
        DrawGlow(Vector3.Zero, right, up, 2.2f, new Color(255, 200, 120, 210), 1f);
        DrawGlow(Vector3.Zero, right, up, 0.75f, new Color(255, 245, 220, 255), 1f);

        DrawStars(right, up, includeUnnamed, time);

        Rlgl.SetTexture(0);
        Rlgl.SetBlendMode(BlendMode.Alpha);

        Raylib.EndMode3D();

        if (drawLabels)
        {
            DrawLabels(camera);
        }
    }

    private void DrawStars(Vector3 right, Vector3 up, bool includeUnnamed, float time)
    {
        var texture = _glow;

        for (var start = 0; start < _positions.Length; start += ChunkSize)
        {
            var end = Math.Min(start + ChunkSize, _positions.Length);

            Rlgl.SetTexture(texture.Id);
            Rlgl.Begin((int)DrawMode.Quads);

            for (var i = start; i < end; i++)
            {
                if (!includeUnnamed && !_hasProperName[i])
                {
                    continue;
                }

                var twinkle = TwinkleFactor(i, time);
                var colour = _colours[i];
                var alpha = (byte)Math.Clamp(_alpha[i] * (0.75f + 0.25f * twinkle) * 255f, 0, 255);
                colour.A = alpha;

                DrawGlow(_positions[i], right, up, _sizes[i] * GlowScale * twinkle, colour, 1f);
            }

            Rlgl.End();
        }
    }

    /// <summary>Emits one camera-facing textured quad with the given colour.</summary>
    private static void DrawGlow(Vector3 centre, Vector3 right, Vector3 up, float size, Color colour, float alphaScale)
    {
        var r = right * size;
        var u = up * size;
        var a = (byte)Math.Clamp(colour.A * alphaScale, 0, 255);

        Rlgl.Color4ub(colour.R, colour.G, colour.B, a);

        Rlgl.TexCoord2f(0f, 1f);
        Rlgl.Vertex3f(centre.X - r.X - u.X, centre.Y - r.Y - u.Y, centre.Z - r.Z - u.Z);

        Rlgl.TexCoord2f(1f, 1f);
        Rlgl.Vertex3f(centre.X + r.X - u.X, centre.Y + r.Y - u.Y, centre.Z + r.Z - u.Z);

        Rlgl.TexCoord2f(1f, 0f);
        Rlgl.Vertex3f(centre.X + r.X + u.X, centre.Y + r.Y + u.Y, centre.Z + r.Z + u.Z);

        Rlgl.TexCoord2f(0f, 0f);
        Rlgl.Vertex3f(centre.X - r.X + u.X, centre.Y - r.Y + u.Y, centre.Z - r.Z + u.Z);
    }

    /// <summary>
    /// Chooses which labels to show: the brightest named stars that project inside the viewport,
    /// capped at <see cref="MaxLabels"/> and skipping boxes that would overlap.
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

    /// <summary>Releases the GPU texture.</summary>
    public void Dispose()
    {
        if (_glowReady)
        {
            Raylib.UnloadTexture(_glow);
            _glowReady = false;
        }
    }

    private void EnsureGlowTexture()
    {
        if (_glowReady)
        {
            return;
        }

        var image = Raylib.GenImageColor(SpriteSize, SpriteSize, new Color(255, 255, 255, 0));
        var centre = (SpriteSize - 1) * 0.5f;

        for (var y = 0; y < SpriteSize; y++)
        {
            for (var x = 0; x < SpriteSize; x++)
            {
                var dx = (x - centre) / centre;
                var dy = (y - centre) / centre;
                var radius = MathF.Sqrt(dx * dx + dy * dy);
                if (radius > 1f)
                {
                    continue;
                }

                // Bright core, smooth quadratic halo, and a faint outer bloom.
                var core = radius < 0.16f ? 1f : 0f;
                var halo = MathF.Pow(1f - radius, 2.6f);
                var bloom = MathF.Pow(1f - radius, 6f) * 0.55f;
                var alpha = Math.Clamp(MathF.Max(core, MathF.Max(halo, bloom)), 0f, 1f);

                Raylib.ImageDrawPixel(ref image, x, y, new Color((byte)255, (byte)255, (byte)255, (byte)(alpha * 255)));
            }
        }

        _glow = Raylib.LoadTextureFromImage(image);
        Raylib.SetTextureFilter(_glow, TextureFilter.Bilinear);
        Raylib.UnloadImage(image);
        _glowReady = true;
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
