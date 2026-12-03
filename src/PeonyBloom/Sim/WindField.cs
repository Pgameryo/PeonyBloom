using System.Numerics;
using PeonyBloom.Config;
using PeonyBloom.Core;
using PeonyBloom.Interaction;

namespace PeonyBloom.Sim;

public sealed class WindField(ulong seed)
{
    const int W = 48, H = 32;
    const float Cell = 2, Unit = 40;
    const float HalfWidth = W * Cell / 2, GustWidth = 14, MaxWind = 12, PuffSeconds = 0.4f;
    Vector2[] _puff = new Vector2[W * H], _next = new Vector2[W * H];
    bool _puffing;
    Rng _rng = Rng.Substream(seed, 9001);
    double _t;
    float _gustX = 1e9f, _gustPower, _untilGust;
    float _a, _b, _c, _drift;
    float _strength, _breeze;
    Vector3 _dir, _right, _up, _centre;

    public void Step(float dt, WindSettings s, Camera cam, bool enabled)
    {
        float travel = Math.Clamp(s.GustSeconds, 0.5f, 60);
        // next gust
        if (_untilGust <= 0)
        {
            if (_t > 0) (_gustX, _gustPower) = (-HalfWidth - 2 * GustWidth, _rng.Range(s.GustStrength.Lo(1.5f), s.GustStrength.Hi(2.5f)));
            _untilGust = MathF.Max(_rng.Range(s.GustInterval.Lo(6), s.GustInterval.Hi(14)), travel);
        }
        _untilGust -= dt;
        _gustX += (2 * HalfWidth + 4 * GustWidth) / travel * dt;

        _t += dt;
        float Phase(double period) => (float)(_t / period % 1 * Math.Tau);
        (_a, _b, _c, _drift) = (Phase(7.3), Phase(3.1), Phase(1.7), Phase(9.7));
        var (sin, cos) = MathF.SinCos(20 * Easing.Deg * MathF.Sin(Phase(23)));
        _dir = new(cos, 0, sin);
        _strength = enabled ? Math.Clamp(s.Strength, 0, 100) : 0;
        _breeze = Math.Clamp(s.BreezeSpeed, 0, 100);
        (_right, _up, _) = cam.Basis;
        _centre = cam.Target;
        if (_puffing) StepPuff(dt);
    }

    public Vector3 Sample(Vector3 p)
    {
        if (_strength == 0) return default;
        float lag = p.X / Unit * MathF.Tau;
        float speed = 1 + 0.35f * MathF.Sin(_a - lag / 7.3f) + 0.2f * MathF.Sin(_b - lag / 3.1f) + 0.12f * MathF.Sin(_c - lag / 1.7f);
        float g = (p.X - _gustX) / GustWidth;
        if (MathF.Abs(g) < 4) speed += _gustPower * MathF.Exp(-0.5f * g * g);
        speed *= _breeze;
        var v = _dir * speed + Noise.Curl(p * 0.25f + new Vector3(-_drift, 0, _drift)) * (0.15f * speed);
        if (_puffing)
        {
            var q = p - _centre;
            var puff = Bilinear(Vector3.Dot(q, _right) / Cell + W / 2, Vector3.Dot(q, _up) / Cell + H / 2);
            v += _right * puff.X + _up * puff.Y;
        }
        v *= _strength;
        float len = v.Length();
        return len > MaxWind ? v * (MaxWind / len) : v;
    }

    public void Splat(Vector3 at, Vector2 velocity, float gain, float dt)
    {
        var target = velocity * (gain / Unit);
        float len = target.Length();
        if (len < 0.05f) return;
        if (len > MaxWind) target *= MaxWind / len;
        _puffing = true;
        var q = at - _centre;
        float cx = Vector3.Dot(q, _right) / Cell + W / 2, cy = Vector3.Dot(q, _up) / Cell + H / 2, pull = 1 - MathF.Exp(-40 * dt);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float d2 = (x - cx) * (x - cx) + (y - cy) * (y - cy);
                if (d2 < 81) _puff[y * W + x] += (target - _puff[y * W + x]) * (MathF.Exp(-d2 / 18) * pull);
            }
    }

    void StepPuff(float dt)
    {
        float keep = MathF.Exp(-dt / PuffSeconds), back = Unit * dt / Cell, max = 0;
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                var v = _puff[y * W + x] * back;
                var blur = (At(x - 1, y) + At(x + 1, y) + At(x, y - 1) + At(x, y + 1)) * 0.25f;
                var n = Vector2.Lerp(Bilinear(x - v.X, y - v.Y), blur, 0.1f) * keep;
                _next[y * W + x] = n;
                max = MathF.Max(max, n.LengthSquared());
            }
        (_puff, _next) = (_next, _puff);
        if (max < 1e-5f) { _puffing = false; Array.Clear(_puff); }
    }

    Vector2 At(int x, int y) => (uint)x < W && (uint)y < H ? _puff[y * W + x] : default;
    Vector2 Bilinear(float x, float y)
    {
        int i = (int)MathF.Floor(x), j = (int)MathF.Floor(y);
        return Vector2.Lerp(Vector2.Lerp(At(i, j), At(i + 1, j), x - i), Vector2.Lerp(At(i, j + 1), At(i + 1, j + 1), x - i), y - j);
    }
}
