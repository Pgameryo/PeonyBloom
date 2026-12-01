namespace PeonyBloom.Config;

public sealed partial class RenderSettings
{
    public int CellWidth { get; set; } = 6;
    public int CellHeight { get; set; } = 11;
    public string Font { get; set; } = "JetBrains Mono";
    public string ExcludedGlyphs { get; set; } = "`~";
    public float DirContrast { get; set; } = 2.2f;
    public float GlobalContrast { get; set; } = 1.6f;
    public float EdgeVoteThreshold { get; set; } = 0.30f;
    public float DepthThreshold { get; set; } = 0.01f;
    public string EdgeStyle { get; set; } = "ink";
    public float CellBacking { get; set; } = 0.06f;
}
