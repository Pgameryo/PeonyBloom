using System.Runtime.CompilerServices;
using System.Text;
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

    public static string WithName(string json, string name)
    {
        var utf8 = Encoding.UTF8.GetBytes(json);
        var r = new Utf8JsonReader(utf8, new() { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
        string value = JsonSerializer.Serialize(name, Json);
        string? section = null;
        int root = 0, text = -1;
        string Splice(int from, int to, string s) => Encoding.UTF8.GetString(utf8, 0, from) + s + Encoding.UTF8.GetString(utf8, to, utf8.Length - to);
        while (r.Read())
        {
            if (r.TokenType == JsonTokenType.PropertyName && r.CurrentDepth == 1) section = r.GetString();
            else if (r.TokenType == JsonTokenType.StartObject && r.CurrentDepth == 0) root = (int)r.BytesConsumed;
            else if (r.TokenType == JsonTokenType.StartObject && r.CurrentDepth == 1 && section == "text") text = (int)r.BytesConsumed;
            else if (r.TokenType == JsonTokenType.PropertyName && r.CurrentDepth == 2 && section == "text" && r.ValueTextEquals("name"))
            {
                r.Read();
                int from = (int)r.TokenStartIndex;
                r.Skip();
                return Splice(from, (int)r.BytesConsumed, value);
            }
        }
        return text >= 0 ? Splice(text, text, $"\n    \"name\": {value},") : Splice(root, root, $"\n  \"text\": {{ \"name\": {value} }},");
    }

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
