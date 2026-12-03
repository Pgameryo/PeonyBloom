using System.Runtime.CompilerServices;
using System.Text.Json;

namespace PeonyBloom.Config;

public sealed class Settings
{
    public WindowSettings Window { get; set; } = new();
    public RenderSettings Render { get; set; } = new();
    public PaletteSettings Palette { get; set; } = new();
    public BloomSettings Bloom { get; set; } = new();
    public FlowerSettings Flower { get; set; } = new();
    public FoliageSettings Foliage { get; set; } = new();
    public WindSettings Wind { get; set; } = new();
    public CursorSettings Cursor { get; set; } = new();
    public TextSettings Text { get; set; } = new();
    public DebugSettings Debug { get; set; } = new();

    static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        RespectNullableAnnotations = true,
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static Settings Load(string path) =>
        File.Exists(path) ? JsonSerializer.Deserialize<Settings>(File.ReadAllText(path), Json) ?? new() : new();
    public void Save(string path) => File.WriteAllText(path, JsonSerializer.Serialize(this, Json));

    public static string ContentRoot { get; } = FindRoot();
    static string FindRoot([CallerFilePath] string here = "")
    {
#if DEBUG
        var src = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, ".."));
        if (Directory.Exists(Path.Combine(src, "Shaders"))) return src;
#endif
        return AppContext.BaseDirectory;
    }
}

public sealed class WindowSettings
{
    public int Width { get; set; } = 1920;
    public int Height { get; set; } = 1080;
    public bool Vsync { get; set; } = true;
    public bool Fullscreen { get; set; }
    public bool Vertical { get; set; }
}

public sealed class DebugSettings
{
    public bool ShowHud { get; set; }
    public string StartDebugView { get; set; } = "final";
}
