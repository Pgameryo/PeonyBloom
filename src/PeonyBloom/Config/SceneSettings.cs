namespace PeonyBloom.Config;

public sealed class PaletteSettings
{
    public string Active { get; set; } = "pink";
    public Dictionary<string, string[]> Ramps { get; set; } = new()
    {
        ["pink"] = ["#34001B", "#620137", "#963461", "#BA688A", "#DE9EB6", "#F3D1DD"],
        ["reference-blue"] = ["#061440", "#0D2C76", "#3258AA", "#6584CA", "#9CB3E8", "#D2DBF8"],
        ["white"] = ["#2B2220", "#5C4C48", "#93827D", "#BDAFAA", "#E0D6D2", "#FBF6F3"],
    };
    public string[] Stamen { get; set; } = ["#8F7426", "#B19A3F", "#D9C665"];
    public string[] Leaf { get; set; } = ["#052004", "#194517", "#477F44"];
    public string[] Stem { get; set; } = ["#6DA941", "#A5E643"];
    public string Haze { get; set; } = "#0B0508";
}

public sealed class FlowerPreset
{
    public string Name { get; set; } = "";
    public float[] Head { get; set; } = [0, 30, 0];
    public float Radius { get; set; } = 9;
    public float TiltDegrees { get; set; } = 45;
    public float YawDegrees { get; set; }
    public float PhaseOffset { get; set; }
    public float RampBias { get; set; }
    public float RampSpan { get; set; } = 0.8f;
    public bool PaleCentre { get; set; }
    public float Frill { get; set; } = 1;
    public float FrillLength { get; set; } = 1;
    public float FrillWidth { get; set; } = 1;
    public float FrillSpread { get; set; } = 1;
    public int Layers { get; set; } = 5;
}

public sealed class RingSettings
{
    public string Name { get; set; } = "";
    public int[] Count { get; set; } = [6, 6];
    public float[] Length { get; set; } = [1, 1];
    public float[] Width { get; set; } = [0.5f, 0.5f];
    public float[] TiltDegrees { get; set; } = [45, 45];
    public float CurlDegrees { get; set; } = -40;
    public float Cup { get; set; } = 0.5f;
    public float Ruffle { get; set; } = 0.05f;
    public float Roll { get; set; }
    public float Crinkle { get; set; }
    public float Fringe { get; set; }
}

public sealed class FlowerSettings
{
    public FlowerPreset[] Presets { get; set; } =
    [
        new() { Name = "Deep", Head = [-11.5f, 20, 6], Radius = 11.2f, TiltDegrees = 50, YawDegrees = -12, PhaseOffset = 0.00f, RampBias = -0.04f, RampSpan = 0.5f, Frill = 0.55f, FrillLength = 0.9f },
        new() { Name = "Classic", Head = [-1, 32, -8], Radius = 11.2f, TiltDegrees = 55, PhaseOffset = 0.36f, RampBias = 0.10f, RampSpan = 0.85f },
        new() { Name = "Blush", Head = [15, 21, 3], Radius = 11.2f, TiltDegrees = 52, YawDegrees = 16, PhaseOffset = 0.68f, RampBias = 0.2f, RampSpan = 0.65f, PaleCentre = true, Frill = 1.7f, FrillLength = 1.25f, FrillWidth = 0.78f, FrillSpread = 1.45f, Layers = 2 },
    ];
    public RingSettings[] Rings { get; set; } =
    [
        new() { Name = "guard", Count = [6, 7], Length = [0.98f, 1.08f], Width = [0.9f, 1.0f], TiltDegrees = [99, 107], CurlDegrees = -38, Cup = 0.4f, Ruffle = 0.055f, Roll = 0.15f },
        new() { Name = "outerMiddle", Count = [8, 9], Length = [0.88f, 0.94f], Width = [0.76f, 0.84f], TiltDegrees = [84, 91], CurlDegrees = -62, Cup = 0.7f, Ruffle = 0.04f, Roll = 0.1f },
        new() { Name = "middle", Count = [9, 10], Length = [0.78f, 0.84f], Width = [0.62f, 0.7f], TiltDegrees = [76, 83], CurlDegrees = -70, Cup = 0.75f, Ruffle = 0.035f, Roll = 0.08f },
        new() { Name = "innerMiddle", Count = [9, 10], Length = [0.66f, 0.72f], Width = [0.5f, 0.58f], TiltDegrees = [68, 76], CurlDegrees = -70, Cup = 0.75f, Ruffle = 0.03f, Roll = 0.08f },
        new() { Name = "inner", Count = [10, 12], Length = [0.56f, 0.64f], Width = [0.36f, 0.44f], TiltDegrees = [60, 70], CurlDegrees = -60, Cup = 0.7f, Ruffle = 0.022f, Roll = 0.08f, Crinkle = 0.02f, Fringe = 0.04f },
        new() { Name = "petaloid", Count = [40, 46], Length = [0.4f, 0.5f], Width = [0.26f, 0.34f], CurlDegrees = -25, Cup = 0.6f, Ruffle = 0.02f, Roll = 0.1f, Crinkle = 0.01f, Fringe = 0.03f },
    ];
    public float BudRadius { get; set; } = 0.36f;
    public float BudWrapDegrees { get; set; } = 198;
    public float DomeRadius { get; set; } = 0.22f;
    public float DomeDegrees { get; set; } = 62;
    public int Sepals { get; set; } = 5;
    public int[] Stamens { get; set; } = [26, 34];
    public float[] StamenLength { get; set; } = [0.28f, 0.36f];
}

public sealed class FoliageSettings
{
    public int[] PerStem { get; set; } = [5, 6];
    public float StemBottom { get; set; } = -4;
    public float HeadGap { get; set; } = 10;
    public float[] StemLength { get; set; } = [15, 20];
    public int[] AtBase { get; set; } = [10, 11];
    public float[] BaseHeights { get; set; } = [-7, -30];
    public float[] BaseLength { get; set; } = [22, 32];
    public float[] Width { get; set; } = [0.34f, 0.46f];
}

public sealed class BloomSettings
{
    public float CycleSeconds { get; set; } = 42;
    public float BudSeconds { get; set; } = 4;
    public float OpeningSeconds { get; set; } = 16;
    public float FullSeconds { get; set; } = 13;
    public string LoopMode { get; set; } = "staggered";
    public bool Intro { get; set; } = true;
}
