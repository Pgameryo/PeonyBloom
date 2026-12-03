using System.Numerics;

namespace PeonyBloom.Sim;

public static class Spring
{
    public static void Step(ref Vector2 x, ref Vector2 v, Vector2 target, float hz, float damping, float dt)
    {
        float w = MathF.Tau * Math.Clamp(hz, 0.05f, 12);
        v = (v + (target - x) * (w * w * dt)) / (1 + 2 * Math.Clamp(damping, 0.05f, 5) * w * dt);
        x += v * dt;
    }

    public static Vector2 Soft(Vector2 x, float max) => x / (1 + x.Length() / max);
}
