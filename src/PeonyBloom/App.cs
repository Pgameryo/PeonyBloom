using System.Numerics;
using PeonyBloom.Config;
using PeonyBloom.Interaction;
using PeonyBloom.Render;
using PeonyBloom.Scene;
using Silk.NET.Input;
using Silk.NET.Maths;
using Silk.NET.OpenGL;
using Silk.NET.Windowing;

namespace PeonyBloom;

public sealed class App(Options o)
{
    readonly SettingsWatcher _settings = new(Path.Combine(Settings.ContentRoot, "settings.json"));
    readonly Camera _cam = new();
    IWindow _win = null!;
    GL _gl = null!;
    Renderer _r = null!;
    World _world = null!;
    InputState _input;
    double _acc, _poll;
    float _timeScale = 1;
    bool _paused;

    public void Run()
    {
        var s = _settings.Current;
        bool vertical = o.Vertical || s.Window.Vertical;
        var (w, h) = o.Size ?? (vertical ? (1080, 1920) : (s.Window.Width, s.Window.Height));
        bool offline = o.Times.Count > 0;
        _win = Window.Create(WindowOptions.Default with
        {
            Title = "PeonyBloom",
            Size = offline ? new Vector2D<int>(64, 64) : new(w, h),
            API = new GraphicsAPI(ContextAPI.OpenGL, ContextProfile.Core, ContextFlags.ForwardCompatible, new APIVersion(4, 3)),
            VSync = !o.NoVsync && !offline && s.Window.Vsync,
            IsVisible = !offline && !o.Hidden,
        });
        if (offline) { _win.Initialize(); Setup(); Offline(w, h); _win.Reset(); return; }
        _win.Load += () => { Setup(); Bind(); };
        _win.Render += Frame;
        _win.Run();
    }

    void Setup()
    {
        _gl = GL.GetApi(_win);
        _r = new(_gl);
        _r.Ctx.Cam = _cam;
        _r.Ctx.DebugView = o.DebugView ?? _settings.Current.Debug.StartDebugView;
        _r.Ctx.S = _settings.Current;
        _world = new(_settings.Current, o.Seed, o.TestScene);
    }

    void Offline(int w, int h)
    {
        long step = 0;
        for (int i = 0; i < o.Times.Count; i++)
        {
            for (long end = (long)MathF.Round(o.Times[i] / World.Dt); step < end; step++) _world.Step(default, _cam);
            Draw(w, h);
            string path = o.Sequence ? Path.Combine(o.Out ?? "captures/seq", $"{i:D4}.png") : o.Out ?? $"captures/t{o.Times[i]}.png";
            Capture.Png(_r.Ctx, path);
            Console.WriteLine(path);
        }
    }

    void Draw(int w, int h)
    {
        _world.Emit(_r.Ctx.Frame, _cam);
        _r.Ctx.Time = _world.Time;
        _r.Render(w, h);
    }

    void Bind()
    {
        var input = _win.CreateInput();
        foreach (var k in input.Keyboards) k.KeyDown += (_, key, _) => OnKey(key);
        foreach (var m in input.Mice)
        {
            m.MouseMove += (_, p) => { _input.Mouse = p; _input.HasMouse = true; };
            m.MouseDown += (_, b) => { if (b == MouseButton.Left) { _input.LeftDown = _input.LeftClicked = true; } if (b == MouseButton.Right) _input.RightDown = true; };
            m.MouseUp += (_, b) => { if (b == MouseButton.Left) _input.LeftDown = false; if (b == MouseButton.Right) _input.RightDown = false; };
            m.Scroll += (_, d) => _input.Wheel += d.Y;
        }
    }

    void OnKey(Key key)
    {
        switch (key)
        {
            case Key.Escape: _win.Close(); break;
            case Key.P: _paused = !_paused; break;
            case Key.D: _r.Ctx.DebugView = DebugViews.Names[(Array.IndexOf(DebugViews.Names, _r.Ctx.DebugView) + 1) % DebugViews.Names.Length]; break;
        }
    }

    void Frame(double dt)
    {
        if ((_poll += dt) > 0.5)
        {
            _poll = 0;
            ShaderProgram.PollReload();
            if (_settings.Poll()) _r.Ctx.S = _settings.Current;
        }
        var size = _win.FramebufferSize;
        if (size.X == 0 || size.Y == 0) return;
        _input.Viewport = new(size.X, size.Y);
        _acc = Math.Min(_acc + dt, 0.1);
        for (; _acc >= World.Dt; _acc -= World.Dt)
        {
            _world.Step(_input, _cam, _paused ? 0 : _timeScale);
            _input.LeftClicked = false; _input.Wheel = 0;
        }
        Draw(size.X, size.Y);
        _gl.BindFramebuffer(FramebufferTarget.ReadFramebuffer, _r.Ctx.Final.Fbo);
        _gl.BindFramebuffer(FramebufferTarget.DrawFramebuffer, 0);
        _gl.BlitFramebuffer(0, 0, size.X, size.Y, 0, 0, size.X, size.Y, ClearBufferMask.ColorBufferBit, BlitFramebufferFilter.Nearest);
    }
}
