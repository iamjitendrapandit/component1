using System.Numerics;
using Raylib_cs;

namespace StarChart.Rendering;

/// <summary>
/// A cloud of dust particles that surrounds the camera. The particles are static in world space;
/// as the camera moves they stream past and wrap around, which gives a sense of speed and scale.
/// The wrapping and layout are pure maths so they can be tested without a window.
/// </summary>
public sealed class DustField
{
    /// <summary>Number of dust motes drawn around the camera.</summary>
    public const int ParticleCount = 700;

    private readonly Vector3[] _positions;
    private readonly float[] _phase;
    private readonly Random _random;
    private float _radius = 4f;

    public DustField(int seed = 20261210)
    {
        _random = new Random(seed);
        _positions = new Vector3[ParticleCount];
        _phase = new float[ParticleCount];

        for (var i = 0; i < ParticleCount; i++)
        {
            _positions[i] = RandomInBox(Vector3.Zero, _radius);
            _phase[i] = (float)_random.NextDouble() * MathF.Tau;
        }
    }

    /// <summary>Number of dust motes.</summary>
    public int Count => _positions.Length;

    /// <summary>Half-size of the cube of dust around the camera, in parsecs.</summary>
    public float Radius => _radius;

    /// <summary>World position of one dust mote, in parsecs.</summary>
    public Vector3 PositionOf(int index) => _positions[index];

    /// <summary>
    /// Re-centres the dust cloud on the camera and wraps any mote that has fallen outside the
    /// cube. Call once per frame with a radius that scales with the current zoom.
    /// </summary>
    public void Update(Vector3 cameraPosition, float radius)
    {
        _radius = MathF.Max(0.05f, radius);

        for (var i = 0; i < _positions.Length; i++)
        {
            var delta = _positions[i] - cameraPosition;
            delta.X = Wrap(delta.X, _radius);
            delta.Y = Wrap(delta.Y, _radius);
            delta.Z = Wrap(delta.Z, _radius);
            _positions[i] = cameraPosition + delta;
        }
    }

    /// <summary>
    /// Draws the motes as short streaks opposite the direction of travel, so they read as motion
    /// rather than dots. Dust fades out when the camera is still.
    /// </summary>
    public void Draw(Camera3D camera, Vector3 velocity, float time)
    {
        if (_positions.Length == 0)
        {
            return;
        }

        var speed = velocity.Length();
        var trail = velocity * 0.09f;
        var maxTrail = _radius * 0.5f;
        if (trail.Length() > maxTrail)
        {
            trail = Vector3.Normalize(trail) * maxTrail;
        }

        var motion = Math.Clamp(speed / MathF.Max(0.001f, _radius * 0.5f), 0f, 1f);
        if (motion <= 0.001f)
        {
            return;
        }

        Rlgl.DisableDepthMask();
        Rlgl.SetTexture(0);
        Rlgl.SetBlendMode(BlendMode.Additive);
        Rlgl.Begin((int)DrawMode.Lines);

        for (var i = 0; i < _positions.Length; i++)
        {
            var start = _positions[i];
            var distance = Vector3.Distance(start, camera.Position);
            if (distance > _radius * 1.75f)
            {
                continue;
            }

            var fade = 1f - distance / (_radius * 1.75f);
            var shimmer = 0.7f + 0.3f * MathF.Sin(time * 1.7f + _phase[i]);
            var alpha = (byte)Math.Clamp(185f * fade * shimmer * motion, 0f, 255f);

            Rlgl.Color4ub(180, 205, 235, alpha);
            Rlgl.Vertex3f(start.X, start.Y, start.Z);
            Rlgl.Vertex3f(start.X - trail.X, start.Y - trail.Y, start.Z - trail.Z);
        }

        Rlgl.End();
        Rlgl.SetBlendMode(BlendMode.Alpha);
        Rlgl.EnableDepthMask();
    }

    private Vector3 RandomInBox(Vector3 centre, float half) => centre + new Vector3(
        ((float)_random.NextDouble() * 2f - 1f) * half,
        ((float)_random.NextDouble() * 2f - 1f) * half,
        ((float)_random.NextDouble() * 2f - 1f) * half);

    /// <summary>Wraps a coordinate into [−half, half], preserving the offset from the camera.</summary>
    public static float Wrap(float value, float half)
    {
        if (half <= 0f)
        {
            return 0f;
        }

        var span = half * 2f;
        var wrapped = (value + half) % span;
        if (wrapped < 0f)
        {
            wrapped += span;
        }

        return wrapped - half;
    }
}
