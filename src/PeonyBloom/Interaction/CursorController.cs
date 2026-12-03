using System.Numerics;
using PeonyBloom.Config;
using static PeonyBloom.Core.Easing;

namespace PeonyBloom.Interaction;

public sealed class CursorController
{
    const float HoldDelay = 0.25f;
    public Vector3 Position { get; private set; }
    public Vector2 Velocity { get; private set; }
    public float Presence { get; private set; }
    public float TimeScale { get; private set; } = 1;
    public bool Clicked { get; private set; }
    Vector2 _smooth, _raw;
    bool _seen, _pressed;
    float _idle, _held;

    public void Step(float dt, in InputState i, Camera cam, Vector3 centre, CursorSettings s)
    {
        Clicked = false;
        Velocity = default;
        if (!i.HasMouse || i.Viewport.X <= 0 || i.Viewport.Y <= 0) return;
        if (!_seen) { _smooth = _raw = i.Mouse; _seen = true; }
        _idle = i.Mouse != _raw ? 0 : _idle + dt;
        _raw = i.Mouse;
        var d = (_raw - _smooth) * (1 - MathF.Exp(-dt / 0.03f));
        _smooth += d;

        var (right, up, forward) = cam.Basis;
        float depth = MathF.Max(Vector3.Dot(centre - cam.Eye, forward) - s.LightOffset, cam.Near);
        float cmPerPixel = 2 * depth * MathF.Tan(cam.FovY / 2) / i.Viewport.Y;
        var p = (_smooth - i.Viewport / 2) * cmPerPixel;
        Position = cam.Eye + forward * depth + right * p.X - up * p.Y;
        Velocity = new Vector2(d.X, -d.Y) * (cmPerPixel / dt);
        Presence = Saturate(Presence + (_idle < s.IdleSeconds ? dt / 0.3f : -dt / 0.8f));

        if (i.LeftClicked) { _pressed = true; _held = 0; }
        if (i.LeftDown) _held += dt;
        else if (_pressed) { Clicked = _held < HoldDelay; _pressed = false; }
        float goal = i.LeftDown && _held >= HoldDelay ? Math.Clamp(s.HoldTimeScale, 1, 4) : 1;
        TimeScale += Math.Clamp(goal - TimeScale, -6 * dt, 2.5f * dt);
    }
}
