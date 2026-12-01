namespace PeonyBloom.Core;

public static class Easing
{
    public static float Saturate(float x) => Math.Clamp(x, 0f, 1f);
    public static float Lerp(float a, float b, float t) => a + (b - a) * t;
    public static float Smoothstep(float a, float b, float x)
    {
        float t = Saturate((x - a) / (b - a));
        return t * t * (3 - 2 * t);
    }
    public static float InOutCubic(float t) => t < 0.5f ? 4 * t * t * t : 1 - MathF.Pow(-2 * t + 2, 3) / 2;
    public static float OutCubic(float t) => 1 - MathF.Pow(1 - t, 3);
    public const float Deg = MathF.PI / 180f;
}
