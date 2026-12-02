using System.ComponentModel;
using System.Diagnostics;

namespace PeonyBloom.Render;

public sealed class Recorder
{
    const double Fps = 60;
    Process? _ffmpeg;
    (int W, int H) _size;
    double _due;
    public bool Active => _ffmpeg != null;

    public void Toggle(RenderContext c, string path)
    {
        if (Active) { Stop(); return; }
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        _size = (c.Width, c.Height);
        _due = 0;
        try
        {
            _ffmpeg = Process.Start(new ProcessStartInfo("ffmpeg",
                $"-y -loglevel error -f rawvideo -pix_fmt rgba -s {c.Width}x{c.Height} -r {Fps} -i - " +
                $"-vf crop=trunc(iw/2)*2:trunc(ih/2)*2 -c:v libx264 -preset veryfast -crf 18 -pix_fmt yuv420p \"{path}\"")
            { RedirectStandardInput = true, UseShellExecute = false });
            Console.WriteLine($"recording {path}");
        }
        catch (Win32Exception) { Console.Error.WriteLine("Recording needs ffmpeg on PATH."); }
    }

    public void Frame(RenderContext c, double dt)
    {
        if (_ffmpeg == null) return;
        if (_size != (c.Width, c.Height)) { Stop(); return; }
        _due += dt * Fps;
        if (_due < 1) return;
        var px = Capture.Pixels(c);
        try { for (; _due >= 1; _due--) _ffmpeg.StandardInput.BaseStream.Write(px); }
        catch (IOException) { Console.Error.WriteLine("ffmpeg stopped, recording ended."); Stop(); }
    }

    public void Stop()
    {
        if (_ffmpeg == null) return;
        try { _ffmpeg.StandardInput.Close(); } catch (IOException) { }
        _ffmpeg.WaitForExit();
        _ffmpeg.Dispose();
        _ffmpeg = null;
        Console.WriteLine("recording stopped");
    }
}
