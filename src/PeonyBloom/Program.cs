using System.Globalization;
using PeonyBloom;

var o = new Options();
for (int i = 0; i < args.Length; i++)
{
    string Next() => i + 1 < args.Length ? args[++i] : throw new ArgumentException($"{args[i]} needs a value");
    static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    switch (args[i])
    {
        case "--seed": o.Seed = ulong.Parse(Next()); break;
        case "--size": var d = Next().Split('x'); o.Size = (int.Parse(d[0]), int.Parse(d[1])); break;
        case "--vertical": o.Vertical = true; break;
        case "--snapshot": o.Times = [F(Next())]; break;
        case "--frames": var r = Next().Split(':'); if (F(r[2]) <= 0) throw new ArgumentException("--frames step must be above 0"); for (float t = F(r[0]); t <= F(r[1]) + 1e-4f; t += F(r[2])) o.Times.Add(t); o.Sequence = true; break;
        case "--out": o.Out = Next(); break;
        case "--debug-view": o.DebugView = Next(); if (!PeonyBloom.Render.DebugViews.Names.Contains(o.DebugView)) throw new ArgumentException($"debug views: {string.Join(' ', PeonyBloom.Render.DebugViews.Names)}"); break;
        case "--debug-views": o.DebugView = "ids"; break;
        case "--no-vsync": o.NoVsync = true; break;
        case "--hidden": o.Hidden = true; break;
        case "--test-scene": o.TestScene = true; break;
        case "--write-settings": new PeonyBloom.Config.Settings().Save(Path.Combine(PeonyBloom.Config.Settings.ContentRoot, "settings.json")); return 0;
        default: Console.Error.WriteLine($"unknown option {args[i]}"); return 2;
    }
}
new App(o).Run();
return 0;

public sealed class Options
{
    public ulong Seed = 42;
    public (int W, int H)? Size;
    public bool Vertical, NoVsync, Hidden, TestScene, Sequence;
    public List<float> Times = [];
    public string? Out, DebugView;
}
