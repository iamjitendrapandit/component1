using System.Numerics;
using Raylib_cs;

namespace StarChart.Rendering;

/// <summary>
/// A turntable camera that orbits a target point, with smooth zoom, pan and free movement.
/// All state is plain maths so the controller can be unit tested without a window.
/// </summary>
public sealed class OrbitCamera
{
    public const float MinPitch = -1.5533f; // -89°
    public const float MaxPitch = 1.5533f;  // +89°
    public const float DefaultDistance = 70f;

    private const float DefaultYaw = 0.785f;   // 45°
    private const float DefaultPitch = 0.35f;
    private const float ZoomSmoothing = 16f;
    private const float ZoomStep = 0.15f;

    /// <summary>Point the camera looks at, in parsecs.</summary>
    public Vector3 Target { get; private set; } = Vector3.Zero;

    /// <summary>Rotation around the vertical axis, in radians.</summary>
    public float Yaw { get; private set; } = DefaultYaw;

    /// <summary>Elevation above the horizontal plane, in radians, clamped to ±89°.</summary>
    public float Pitch { get; private set; } = DefaultPitch;

    /// <summary>Current distance from <see cref="Target"/>, in parsecs, smoothed towards <see cref="DesiredDistance"/>.</summary>
    public float Distance { get; private set; } = DefaultDistance;

    /// <summary>Distance the camera is zooming towards.</summary>
    public float DesiredDistance { get; private set; } = DefaultDistance;

    /// <summary>Closest allowed zoom distance.</summary>
    public float MinDistance { get; set; } = 0.5f;

    /// <summary>Furthest allowed zoom distance.</summary>
    public float MaxDistance { get; set; } = 400f;

    /// <summary>Vertical field of view in degrees.</summary>
    public float FovY { get; set; } = 60f;

    /// <summary>When true, zoom glides towards its target instead of snapping.</summary>
    public bool SmoothZoom { get; set; } = true;

    /// <summary>True while an animated flight is in progress.</summary>
    public bool IsFlying => _flying;

    private Vector3 _flightFromTarget;
    private Vector3 _flightToTarget;
    private float _flightFromDistance;
    private float _flightToDistance;
    private float _flightElapsed;
    private float _flightDuration;
    private bool _flying;

    /// <summary>Camera position derived from target, yaw, pitch and distance.</summary>
    public Vector3 Position
    {
        get
        {
            var horizontal = MathF.Cos(Pitch) * Distance;
            return Target + new Vector3(
                MathF.Sin(Yaw) * horizontal,
                MathF.Sin(Pitch) * Distance,
                MathF.Cos(Yaw) * horizontal);
        }
    }

    /// <summary>Unit vector from the camera towards the target.</summary>
    public Vector3 Forward => Vector3.Normalize(Target - Position);

    /// <summary>Unit vector pointing to the camera's right.</summary>
    public Vector3 Right
    {
        get
        {
            var right = Vector3.Cross(Forward, Vector3.UnitY);
            return right.LengthSquared() < 1e-6f ? Vector3.UnitX : Vector3.Normalize(right);
        }
    }

    /// <summary>Raylib camera for the current state.</summary>
    public Camera3D Camera => new()
    {
        Position = Position,
        Target = Target,
        Up = Vector3.UnitY,
        FovY = FovY,
        Projection = 0, // CAMERA_PERSPECTIVE
    };

    /// <summary>Rotates the camera. Deltas are in radians.</summary>
    public void Orbit(float deltaYaw, float deltaPitch)
    {
        Yaw += deltaYaw;
        Pitch = Math.Clamp(Pitch + deltaPitch, MinPitch, MaxPitch);
    }

    /// <summary>Zooms in or out. Positive <paramref name="amount"/> zooms in, negative zooms out.</summary>
    public void Zoom(float amount)
    {
        DesiredDistance = Math.Clamp(
            DesiredDistance * MathF.Exp(-amount * ZoomStep),
            MinDistance,
            MaxDistance);

        if (!SmoothZoom)
        {
            Distance = DesiredDistance;
        }
    }

    /// <summary>Advances zoom smoothing and any flight animation. Call once per frame.</summary>
    public void Update(float deltaTime)
    {
        var dt = MathF.Max(0f, deltaTime);
        StepZoom(dt);
        StepFlight(dt);
    }

    private void StepZoom(float deltaTime)
    {
        if (!SmoothZoom)
        {
            Distance = DesiredDistance;
            return;
        }

        var t = 1f - MathF.Exp(-ZoomSmoothing * deltaTime);
        Distance += (DesiredDistance - Distance) * t;
    }

    private void StepFlight(float deltaTime)
    {
        if (!_flying)
        {
            return;
        }

        _flightElapsed += deltaTime;
        var t = Math.Clamp(_flightElapsed / _flightDuration, 0f, 1f);
        var eased = SmoothStep(t);

        Target = Vector3.Lerp(_flightFromTarget, _flightToTarget, eased);
        Distance = DesiredDistance = _flightFromDistance + (_flightToDistance - _flightFromDistance) * eased;

        if (t >= 1f)
        {
            Target = _flightToTarget;
            Distance = DesiredDistance = _flightToDistance;
            _flying = false;
        }
    }

    /// <summary>Smoothstep easing: slow at both ends, fastest in the middle. Input is clamped to 0–1.</summary>
    public static float SmoothStep(float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    /// <summary>
    /// Starts an animated flight to a point, ending at the given orbit distance. The duration is in
    /// seconds; manual input cancels the flight with <see cref="CancelFlight"/>.
    /// </summary>
    public void FlyTo(Vector3 point, float distance, float duration = 1.2f)
    {
        _flightFromTarget = Target;
        _flightToTarget = point;
        _flightFromDistance = Distance;
        _flightToDistance = Math.Clamp(distance, MinDistance, MaxDistance);
        _flightElapsed = 0f;
        _flightDuration = MathF.Max(0.05f, duration);
        _flying = true;
    }

    /// <summary>Stops an animated flight where it is, leaving the camera at its current position.</summary>
    public void CancelFlight()
    {
        _flying = false;
        DesiredDistance = Distance;
    }

    /// <summary>
    /// Moves the target along the camera's own axes. <paramref name="forward"/> follows the view
    /// direction (including pitch, so it flies where you look), <paramref name="right"/> strafes and
    /// <paramref name="up"/> rises vertically. Distances are in parsecs.
    /// </summary>
    public void Move(float forward, float right, float up) =>
        Target += Forward * forward + Right * right + Vector3.UnitY * up;

    /// <summary>
    /// Moves the target within the camera's horizontal plane — used for dragging the sky.
    /// Distances are in parsecs.
    /// </summary>
    public void Pan(float forward, float right)
    {
        var flatForward = new Vector3(Forward.X, 0, Forward.Z);
        if (flatForward.LengthSquared() < 1e-6f)
        {
            flatForward = new Vector3(0, 0, -1);
        }

        flatForward = Vector3.Normalize(flatForward);
        var flatRight = new Vector3(Right.X, 0, Right.Z);
        if (flatRight.LengthSquared() < 1e-6f)
        {
            flatRight = Vector3.UnitX;
        }

        flatRight = Vector3.Normalize(flatRight);
        Target += flatForward * forward + flatRight * right;
    }

    /// <summary>Raises or lowers the target, for vertical navigation.</summary>
    public void Lift(float amount) => Target += Vector3.UnitY * amount;

    /// <summary>Jumps straight to a zoom distance, clamped, cancelling any smoothed zoom.</summary>
    public void SetDistance(float distance) =>
        Distance = DesiredDistance = Math.Clamp(distance, MinDistance, MaxDistance);

    /// <summary>Restores the default view.</summary>
    public void Reset()
    {
        _flying = false;
        Target = Vector3.Zero;
        Yaw = DefaultYaw;
        Pitch = DefaultPitch;
        Distance = DefaultDistance;
        DesiredDistance = DefaultDistance;
    }

    /// <summary>Moves the camera until the given point is centred, keeping the current orientation.</summary>
    public void LookAt(Vector3 point) => Target = point;
}
