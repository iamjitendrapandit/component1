using System.Numerics;
using Raylib_cs;
using StarChart.Models;
using StarChart.Navigation;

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
    private readonly double[] _magnitudes;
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
        _magnitudes = new double[count];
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
            _magnitudes[i] = star.ApparentMagnitude;
            _hasProperName[i] = star.HasProperName;

            // Deterministic pseudo-random values so the twinkle is stable between frames.
            var seed = star.Id * 0.6180339887f % 1f;
            _twinklePhase[i] = seed * MathF.Tau;
            _twinkleSpeed[i] = 0.7f + star.Id % 5 * 0.13f;
            _twinkleAmplitude[i] = 0.05f + 0.10f * (1f - brightness);
        }

        // Label proper-named stars first, then stars that only carry a Bayer or Flamsteed
        // designation, so the chart shows real astronomical names rather than catalogue numbers.
        _labelCandidates = Enumerable.Range(0, count)
            .Where(i => _hasProperName[i] || HasDesignation(stars.Stars[i]))
            .OrderBy(i => _hasProperName[i] ? 0 : 1)
            .ThenBy(i => stars.Stars[i].ApparentMagnitude)
            .ToArray();
    }

    /// <summary>Total number of stars in the field.</summary>
    public int StarCount => _positions.Length;

    /// <summary>Number of stars that carry a proper name.</summary>
    public int NamedCount => _hasProperName.Count(named => named);

    /// <summary>Number of stars that can be labelled: proper names plus Bayer/Flamsteed designations.</summary>
    public int LabelCandidateCount => _labelCandidates.Length;

    private static bool HasDesignation(Star star) =>
        !string.IsNullOrWhiteSpace(star.Bayer) || !string.IsNullOrWhiteSpace(star.Flamsteed);

    /// <summary>World position of a star, in parsecs.</summary>
    public Vector3 PositionOf(int index) => _positions[index];

    /// <summary>Draw size of a star, in parsecs, before the glow scale is applied.</summary>
    public float SizeOf(int index) => _sizes[index];

    /// <summary>Display colour of a star.</summary>
    public Color ColourOf(int index) => _colours[index];

    /// <summary>Number of stars that would be drawn with the name and display filters.</summary>
    public int VisibleCount(bool includeUnnamed, StarFilter? filter = null)
    {
        if (filter is null)
        {
            return includeUnnamed ? StarCount : _hasProperName.Count(named => named);
        }

        var count = 0;
        for (var i = 0; i < _positions.Length; i++)
        {
            if (Passes(i, includeUnnamed, filter))
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>True when a star passes both the name toggle and the active display filter.</summary>
    private bool Passes(int index, bool includeUnnamed, StarFilter? filter)
    {
        if (!includeUnnamed && !_hasProperName[index])
        {
            return false;
        }

        return filter is null || filter.Matches(_stars.Stars[index]);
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
    public void Draw(
        Camera3D camera,
        bool includeUnnamed,
        bool drawLabels,
        float time,
        StarFilter? filter = null)
    {
        EnsureGlowTexture();

        Raylib.BeginMode3D(camera);

        var forward = Vector3.Normalize(camera.Target - camera.Position);
        var right = Vector3.Cross(forward, camera.Up);
        right = right.LengthSquared() < 1e-6f ? Vector3.UnitX : Vector3.Normalize(right);
        var up = Vector3.Normalize(Vector3.Cross(right, forward));

        // Transparent glow pixels must not write depth, otherwise each sprite leaves a dark
        // rectangular hole that hides the stars behind it when zoomed in.
        Rlgl.SetBlendMode(BlendMode.Additive);
        Rlgl.DisableDepthMask();
        Rlgl.SetTexture(_glow.Id);

        // The Sun: a golden aura with a hot white core. Keep it a constant apparent size, like a
        // very bright star, instead of a fixed parsec radius that swallows the screen when close.
        var sunSize = Math.Clamp(Vector3.Distance(camera.Position, camera.Target) * 0.032f, 0.02f, 2.4f);
        DrawGlow(Vector3.Zero, right, up, sunSize, new Color(255, 200, 120, 210), 1f);
        DrawGlow(Vector3.Zero, right, up, sunSize * 0.34f, new Color(255, 245, 220, 255), 1f);

        DrawStars(camera, right, up, includeUnnamed, time, filter);

        Rlgl.SetTexture(0);
        Rlgl.EnableDepthMask();
        Rlgl.SetBlendMode(BlendMode.Alpha);

        Raylib.EndMode3D();

        if (drawLabels)
        {
            DrawLabels(camera, includeUnnamed, filter);
        }
    }

    private void DrawStars(
        Camera3D camera,
        Vector3 right,
        Vector3 up,
        bool includeUnnamed,
        float time,
        StarFilter? filter)
    {
        var texture = _glow;

        for (var start = 0; start < _positions.Length; start += ChunkSize)
        {
            var end = Math.Min(start + ChunkSize, _positions.Length);

            Rlgl.SetTexture(texture.Id);
            Rlgl.Begin((int)DrawMode.Quads);

            for (var i = start; i < end; i++)
            {
                if (!Passes(i, includeUnnamed, filter))
                {
                    continue;
                }

                var twinkle = TwinkleFactor(i, time);
                var colour = _colours[i];
                var alpha = (byte)Math.Clamp(_alpha[i] * (0.75f + 0.25f * twinkle) * 255f, 0, 255);
                colour.A = alpha;

                // Cap the on-screen size: without this, a close pass through a dense region stacks
                // dozens of large halos into one screen-filling white blob.
                var distance = Vector3.Distance(_positions[i], camera.Position);
                var half = MathF.Min(_sizes[i] * GlowScale * twinkle, MathF.Max(distance * 0.03f, 0.0004f));

                DrawGlow(_positions[i], right, up, half, colour, 1f);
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
        Camera3D camera,
        int screenWidth,
        int screenHeight,
        bool includeUnnamed = true,
        StarFilter? filter = null)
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

            if (!Passes(index, includeUnnamed, filter))
            {
                continue;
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

    /// <summary>
    /// Projects a star to screen coordinates. Returns <c>null</c> when the star is behind the camera
    /// or outside the viewport.
    /// </summary>
    public Vector2? Project(Camera3D camera, int index, int screenWidth, int screenHeight)
    {
        var viewProjection = BuildViewProjection(camera, screenWidth, screenHeight);
        return ProjectWith(_positions[index], viewProjection, screenWidth, screenHeight);
    }

    /// <summary>
    /// Finds the star closest to the mouse cursor, within <paramref name="radiusPixels"/>.
    /// Returns <c>null</c> when nothing is under the cursor.
    /// </summary>
    public int? Pick(
        Camera3D camera,
        Vector2 mouse,
        int screenWidth,
        int screenHeight,
        bool includeUnnamed,
        float radiusPixels = 16f,
        StarFilter? filter = null)
    {
        var viewProjection = BuildViewProjection(camera, screenWidth, screenHeight);

        int? best = null;
        var bestDistance = radiusPixels;
        var bestMagnitude = double.MaxValue;

        for (var i = 0; i < _positions.Length; i++)
        {
            if (!Passes(i, includeUnnamed, filter))
            {
                continue;
            }

            var projected = ProjectWith(_positions[i], viewProjection, screenWidth, screenHeight);
            if (projected is null)
            {
                continue;
            }

            var distance = Vector2.Distance(projected.Value, mouse);
            if (distance > radiusPixels)
            {
                continue;
            }

            // Prefer the closest to the cursor; on a tie prefer the brighter star.
            if (distance < bestDistance - 0.5f ||
                (MathF.Abs(distance - bestDistance) <= 0.5f && _magnitudes[i] < bestMagnitude))
            {
                bestDistance = distance;
                bestMagnitude = _magnitudes[i];
                best = i;
            }
        }

        return best;
    }

    private static Matrix4x4 BuildViewProjection(Camera3D camera, int screenWidth, int screenHeight)
    {
        var view = Matrix4x4.CreateLookAt(camera.Position, camera.Target, camera.Up);
        var aspect = (float)screenWidth / MathF.Max(1, screenHeight);
        var projection = Matrix4x4.CreatePerspectiveFieldOfView(
            camera.FovY * MathF.PI / 180f, aspect, 0.05f, 5000f);
        return view * projection;
    }

    private static Vector2? ProjectWith(
        Vector3 world, Matrix4x4 viewProjection, int screenWidth, int screenHeight)
    {
        var clip = Vector4.Transform(new Vector4(world, 1f), viewProjection);
        if (clip.W <= 0.0001f)
        {
            return null;
        }

        var ndcX = clip.X / clip.W;
        var ndcY = clip.Y / clip.W;
        var x = (ndcX * 0.5f + 0.5f) * screenWidth;
        var y = (1f - (ndcY * 0.5f + 0.5f)) * screenHeight;

        if (x < 0 || x > screenWidth || y < 0 || y > screenHeight)
        {
            return null;
        }

        return new Vector2(x, y);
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

    private void DrawLabels(Camera3D camera, bool includeUnnamed, StarFilter? filter = null)
    {
        var width = Raylib.GetScreenWidth();
        var height = Raylib.GetScreenHeight();

        foreach (var (index, screen) in SelectLabels(camera, width, height, includeUnnamed, filter))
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
