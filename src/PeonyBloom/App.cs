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
    Hud _hud = null!;
    double _frameTime = 1 / 60.0;
    InputState _input;
    readonly Recorder _recorder = new();
    double _acc, _poll;
    float _timeScale = 1;
    bool _paused, _vertical;
    string? _typing;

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
        if (offline) { _win.Initialize(); Setup(); if (vertical) _cam.FrameVertical(); Offline(w, h); _win.Reset(); return; }
        _win.Load += () => { Setup(); Bind(); _world.Bouquet.Intro = _settings.Current.Bloom.Intro; if (vertical) SetVertical(true); if (s.Window.Fullscreen) ToggleFullscreen(); };
        _win.Render += Frame;
        _win.Closing += _recorder.Stop;
        _win.Run();
    }

    void Setup()
    {
        _gl = GL.GetApi(_win);
        _r = new(_gl);
        _hud = new(_gl);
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
        var r = _r.Ctx.S.Render;
        if (_typing != null)
            _hud.Draw(_r.Ctx, [$"Name: {_typing}_", "Enter saves, Esc cancels. Leave it empty for random words."]);
        else if (_r.Ctx.S.Debug.ShowHud)
            _hud.Draw(_r.Ctx, [$"{1 / _frameTime:F0} fps  {_frameTime * 1000:F1} ms", $"{w / r.CellWidth} x {h / r.CellHeight} cells  speed x{_timeScale}", _r.Ctx.DebugView]);
    }

    void Bind()
    {
        var input = _win.CreateInput();
        foreach (var k in input.Keyboards) { k.KeyDown += (_, key, _) => OnKey(key); k.KeyChar += (_, c) => OnChar(c); }
        foreach (var m in input.Mice)
        {
            m.MouseMove += (_, p) => { _input.Mouse = p; _input.HasMouse = true; };
            m.MouseDown += (_, b) => { if (b == MouseButton.Left) { _input.LeftDown = _input.LeftClicked = true; } if (b == MouseButton.Right) _input.RightDown = true; };
            m.MouseUp += (_, b) => { if (b == MouseButton.Left) _input.LeftDown = false; if (b == MouseButton.Right) _input.RightDown = false; };
            m.Scroll += (_, d) => _input.Wheel += d.Y;
        }
    }

    void OnChar(char c)
    {
        if (_typing == null) { if (c is 'n' or 'N') _typing = ""; }
        else if (c is >= ' ' and <= '~' && _typing.Length < 16) _typing += c;
    }

    void OnKey(Key key)
    {
        if (_typing != null)
        {
            if (key == Key.Backspace && _typing.Length > 0) _typing = _typing[..^1];
            else if (key == Key.Escape) _typing = null;
            else if (key is Key.Enter or Key.KeypadEnter)
            {
                _settings.SaveName(_typing.Trim());
                _typing = null;
                _world.Sim.ShowText();
            }
            return;
        }
        // hotkeys
        switch (key)
        {
            case Key.Escape: _win.Close(); break;
            case Key.P: _paused = !_paused; break;
            case Key.Space: _world.Time = 0; _world.Bouquet.Intro = _r.Ctx.S.Bloom.Intro; break;
            case Key.LeftBracket: _timeScale = MathF.Max(_timeScale / 2, 0.125f); break;
            case Key.RightBracket: _timeScale = MathF.Min(_timeScale * 2, 8); break;
            case Key.Equal or Key.KeypadAdd: ResizeCells(-1); break;
            case Key.Minus or Key.KeypadSubtract: ResizeCells(1); break;
            case Key.Number1: SetPalette("pink"); break;
            case Key.Number2: SetPalette("reference-blue"); break;
            case Key.Number3: SetPalette("white"); break;
            case Key.E: _r.Ctx.Edges = !_r.Ctx.Edges; break;
            case Key.G: _r.Ctx.Glow = !_r.Ctx.Glow; break;
            case Key.T: _world.Sim.TextEnabled = !_world.Sim.TextEnabled; break;
            case Key.W: _world.Sim.WindEnabled = !_world.Sim.WindEnabled; break;
            case Key.H: _r.Ctx.S.Debug.ShowHud = !_r.Ctx.S.Debug.ShowHud; break;
            case Key.F or Key.F11: ToggleFullscreen(); break;
            case Key.V: SetVertical(!_vertical); break;
            case Key.S: Capture.Png(_r.Ctx, CapturePath("png")); break;
            case Key.R: _recorder.Toggle(_r.Ctx, CapturePath("mp4")); break;
            case Key.D: _r.Ctx.DebugView = DebugViews.Names[(Array.IndexOf(DebugViews.Names, _r.Ctx.DebugView) + 1) % DebugViews.Names.Length]; break;
        }
    }

    void Reload()
    {
        var old = _world;
        _r.Ctx.S = _settings.Current;
        _world = new(_settings.Current, o.Seed, o.TestScene) { Time = old.Time };
        _world.Bouquet.Intro = old.Bouquet.Intro;
        (_world.Sim.WindEnabled, _world.Sim.TextEnabled) = (old.Sim.WindEnabled, old.Sim.TextEnabled);
    }

    void SetVertical(bool on)
    {
        _vertical = on;
        var d = new Camera();
        (_cam.Target, _cam.Distance) = (d.Target, d.Distance);
        if (on) _cam.FrameVertical();
        if (_win.WindowState == WindowState.Fullscreen) return;
        var s = _settings.Current.Window;
        var size = on ? new Vector2D<int>(1080, 1920) : new(s.Width, s.Height);
        float fit = Math.Min(1, (_win.Monitor?.Bounds.Size.Y ?? size.Y) * 0.9f / size.Y);
        _win.Size = new((int)(size.X * fit), (int)(size.Y * fit));
    }

    void ToggleFullscreen() => _win.WindowState = _win.WindowState == WindowState.Fullscreen ? WindowState.Normal : WindowState.Fullscreen;

    void SetPalette(string name)
    {
        if (!_r.Ctx.S.Palette.Ramps.ContainsKey(name)) return;
        _r.Ctx.S.Palette.Active = name;
        _world.Sim.ApplySettings(_r.Ctx.S);
    }

    void ResizeCells(int by)
    {
        var r = _r.Ctx.S.Render;
        r.CellWidth = Math.Clamp(r.CellWidth + by, 4, 16);
        r.CellHeight = (int)MathF.Round(r.CellWidth * 11 / 6f);
    }

    static string CapturePath(string ext) => Path.Combine("captures", $"{DateTime.Now:yyyyMMdd-HHmmss}.{ext}");

    void Frame(double dt)
    {
        if ((_poll += dt) > 0.5)
        {
            _poll = 0;
            ShaderProgram.PollReload();
            if (_settings.Poll()) Reload();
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
        _frameTime += (dt - _frameTime) * 0.05;
        Draw(size.X, size.Y);
        _recorder.Frame(_r.Ctx, dt);
        _gl.BindFramebuffer(FramebufferTarget.ReadFramebuffer, _r.Ctx.Final.Fbo);
        _gl.BindFramebuffer(FramebufferTarget.DrawFramebuffer, 0);
        _gl.BlitFramebuffer(0, 0, size.X, size.Y, 0, 0, size.X, size.Y, ClearBufferMask.ColorBufferBit, BlitFramebufferFilter.Nearest);
    }
}
