using System.Numerics;
using PeonyBloom.Config;
using static PeonyBloom.Core.Easing;

namespace PeonyBloom.Interaction;

public sealed class OrbitCamera
{
    Vector2 _mouse;
    Vector3 _goal = new(0, 0, 1);
    float _idle;
    bool _seen;

    public void Step(float dt, in InputState i, Camera cam, CursorSettings s)
    {
        if (!i.HasMouse && i.Wheel == 0) return;
        var d = _seen ? i.Mouse - _mouse : default;
        _mouse = i.Mouse; _seen = true;
        bool busy = d != default || i.LeftDown || i.RightDown || i.Wheel != 0;
        _idle = busy ? 0 : _idle + dt;

        if (i.RightDown && i.Viewport.Y > 0) _goal += new Vector3(-d.X, d.Y, 0) * (2.4f / i.Viewport.Y);
        _goal.Z *= MathF.Exp(-0.12f * Math.Clamp(i.Wheel, -10, 10));
        float yaw = MathF.Abs(s.OrbitYawDegrees) * Deg;
        var lo = new Vector3(-yaw, s.OrbitPitchDegrees.Lo(-10) * Deg - cam.Pitch, MathF.Max(s.Zoom.Lo(0.5f), 0.2f));
        var hi = new Vector3(yaw, s.OrbitPitchDegrees.Hi(35) * Deg - cam.Pitch, MathF.Max(s.Zoom.Hi(1.6f), 0.2f));
        _goal = Vector3.Min(Vector3.Max(_goal, lo), hi);

        float home = Smoothstep(0, 2, _idle - s.OrbitIdleSeconds);
        if (home > 0) _goal = Vector3.Lerp(_goal, new(0, 0, 1), 1 - MathF.Exp(-home * dt));
        var now = Vector3.Lerp(new(cam.OrbitYaw, cam.OrbitPitch, cam.Zoom), _goal, 1 - MathF.Exp(-12 * dt));
        (cam.OrbitYaw, cam.OrbitPitch, cam.Zoom) = (now.X, now.Y, now.Z);
    }
}
