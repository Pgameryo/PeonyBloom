namespace PeonyBloom.Config;

public sealed partial class RenderSettings
{
    public int CellWidth { get; set; } = 6;
    public int CellHeight { get; set; } = 11;
    public string Font { get; set; } = "JetBrains Mono";
    public int FontWeight { get; set; } = 600;
    public string ExcludedGlyphs { get; set; } = "`~1iIl![]{}()2zZ";
    public string EdgeGlyphs { get; set; } = @"|/-\_";
    public float DirContrast { get; set; } = 1.6f;
    public float GlobalContrast { get; set; } = 1.3f;
    public float DensityGamma { get; set; } = 0.4f;
    public float MinDensity { get; set; } = 0.3f;
    public float GlyphVariety { get; set; } = 0.12f;
    public float Hysteresis { get; set; } = 0.8f;
    public float EdgeVoteThreshold { get; set; } = 0.6f;
    public float EdgeMaxDensity { get; set; } = 0.15f;
    public float EdgeBrightness { get; set; } = 1.3f;
    public float DepthThreshold { get; set; } = 0.01f;
    public float NormalThreshold { get; set; } = 0.35f;
    public string EdgeStyle { get; set; } = "ink";
    public float InkStrength { get; set; } = 0.35f;
    public float CellBacking { get; set; } = 0.3f;
    public float GlyphBrightness { get; set; } = 1.6f;
    public float ShadowLift { get; set; } = 0.3f;
    public float GlyphSaturation { get; set; } = 0.75f;
    public float Haze { get; set; } = 1.0f;
}
