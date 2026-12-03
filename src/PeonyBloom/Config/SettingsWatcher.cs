using PeonyBloom.Core;
using PeonyBloom.Scene;

namespace PeonyBloom.Config;

public sealed class SettingsWatcher
{
    readonly string _path;
    DateTime _seen;
    public Settings Current { get; private set; } = new();

    public SettingsWatcher(string path) { _path = path; Poll(); }

    public bool Poll()
    {
        var t = File.GetLastWriteTimeUtc(_path);
        if (t == _seen) return false;
        try
        {
            var s = Settings.Load(_path);
            Check(s);
            Current = s;
            _seen = t;
            return true;
        }
        catch (IOException) { return false; }
        catch (Exception e)
        {
            _seen = t;
            Console.Error.WriteLine($"settings.json ignored: {e.Message}");
            return false;
        }
    }

    public void SaveName(string name)
    {
        Current.Text.Name = name;
        try
        {
            File.WriteAllText(_path, Settings.WithName(File.Exists(_path) ? File.ReadAllText(_path) : "{}", name));
            _seen = File.GetLastWriteTimeUtc(_path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            Console.Error.WriteLine($"name not saved: {e.Message}");
        }
    }

    public static void Check(Settings s)
    {
        var p = s.Palette;
        if (!p.Ramps.TryGetValue(p.Active, out var ramp)) throw new FormatException($"palette.active '{p.Active}' is not in palette.ramps");
        foreach (var (name, colours, n) in new[] { (p.Active, ramp, 6), ("stamen", p.Stamen, 3), ("leaf", p.Leaf, 3), ("stem", p.Stem, 2) })
            if (Palette.Ramp(colours).Length != n) throw new FormatException($"palette '{name}' needs {n} colours");
        foreach (var hex in new[] { p.Haze, s.Render.Light.KeyColor, s.Render.Light.FillColor, s.Cursor.LightColor }) Palette.HexToLinear(hex);
        LightSettings.Direction(s.Render.Light.KeyDirection);
        LightSettings.Direction(s.Render.Light.FillDirection);
        _ = new World(s, 1, false);
    }
}
