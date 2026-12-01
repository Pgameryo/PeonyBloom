using System.Numerics;

namespace PeonyBloom.Config;

public sealed partial class RenderSettings
{
    public bool Ao { get; set; } = true;
    public bool Shadow { get; set; } = true;
    public LightSettings Light { get; set; } = new();
    public GlowSettings Bloom { get; set; } = new();
    public float Exposure { get; set; } = 1.0f;
    public float Vignette { get; set; } = 0.15f;
    public float Grain { get; set; } = 0.02f;
}

public sealed class LightSettings
{
    public float[] KeyDirection { get; set; } = [-0.45f, 0.8f, 0.4f];
    public string KeyColor { get; set; } = "#FFF6EC";
    public float Key { get; set; } = 1.4f;
    public float[] FillDirection { get; set; } = [0.8f, 0.15f, 0.5f];
    public string FillColor { get; set; } = "#E3DCFF";
    public float Fill { get; set; } = 0.18f;
    public float Ambient { get; set; } = 0.10f;
    public float Translucency { get; set; } = 0.6f;
    public float Rim { get; set; } = 0.35f;
    public float EdgeHighlight { get; set; } = 1.0f;
    public float Emissive { get; set; } = 2.5f;
    public float LeafGloss { get; set; } = 0.18f;
    public float AoStrength { get; set; } = 0.9f;
    public float AoRadius { get; set; } = 2.5f;
    public float ShadowStrength { get; set; } = 0.9f;
    public float ShadowNormalOffset { get; set; } = 0.12f;

    public static Vector3 Direction(float[] d) => Vector3.Normalize(new(d[0], d[1], d[2]));
}

public sealed class GlowSettings
{
    public float Threshold { get; set; } = 0.85f;
    public float Intensity { get; set; } = 0.55f;
    public int Levels { get; set; } = 6;
    public float Spread { get; set; } = 0.7f;
}
