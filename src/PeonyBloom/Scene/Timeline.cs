using PeonyBloom.Config;
using static PeonyBloom.Core.Easing;

namespace PeonyBloom.Scene;

public static class Timeline
{
    public const float IntroSeconds = 3;

    public static float CycleTime(BloomSettings b, float time, float phaseOffset, bool intro = false)
    {
        float shift = b.LoopMode == "together" ? 0 : phaseOffset;
        if (intro && time < b.CycleSeconds)
        {
            shift -= MathF.Round(shift);
            return Math.Max(0, time + shift * b.CycleSeconds * Smoothstep(0, 14, time)) % b.CycleSeconds;
        }
        float c = (time / b.CycleSeconds + shift) % 1f;
        return (c < 0 ? c + 1 : c) * b.CycleSeconds;
    }

    public static float Openness(BloomSettings b, float cycleTime, float delay, float dur, float closeDelay)
    {
        float open = Smoothstep(delay, delay + dur, (cycleTime - b.BudSeconds) / b.OpeningSeconds);
        float closeStart = b.BudSeconds + b.OpeningSeconds + b.FullSeconds;
        float x = Saturate(((cycleTime - closeStart) / (b.CycleSeconds - closeStart) - closeDelay) / (1 - 0.4f));
        x = MathF.Pow(x, 1.4f);
        return open * (1 - Saturate(x * x * x * (x * (x * 6 - 15) + 10)));
    }

    public static (float Rise, float Swell) Intro(float time) =>
        (Smoothstep(0, 0.65f, time / IntroSeconds), Smoothstep(0.6f, 1, time / IntroSeconds));
}
