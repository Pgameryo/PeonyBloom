namespace PeonyBloom.Config;

public sealed class SettingsWatcher(string path)
{
    DateTime _seen = File.GetLastWriteTimeUtc(path);
    public Settings Current { get; private set; } = Settings.Load(path);

    public bool Poll()
    {
        var t = File.GetLastWriteTimeUtc(path);
        if (t == _seen) return false;
        _seen = t;
        try { Current = Settings.Load(path); return true; }
        catch (Exception e) when (e is System.Text.Json.JsonException or IOException)
        {
            Console.Error.WriteLine($"settings.json ignored: {e.Message}");
            return false;
        }
    }
}
