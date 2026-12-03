using System.Numerics;
using PeonyBloom.Config;
using PeonyBloom.Core;
using PeonyBloom.Interaction;
using PeonyBloom.Scene;

namespace PeonyBloom.Sim;

public sealed class Simulation
{
    public bool WindEnabled = true, TextEnabled = true;
    public float TimeScale => _cursor.TimeScale;

    readonly Bouquet _bouquet;
    readonly WindField _wind;
    readonly PlantDynamics _plants;
    readonly FallingPetals _falling;
    readonly Motes _motes;
    readonly TextScheduler _text;
    readonly CursorController _cursor = new();
    readonly OrbitCamera _orbit = new();
    Settings _s;
    Vector3 _light = Vector3.One, _gold = Vector3.One, _pink = Vector3.One;
    float _trail;

    public Simulation(Settings s, ulong seed, Bouquet bouquet, MotionState motion)
    {
        _s = s; _bouquet = bouquet;
        _wind = new(seed); _motes = new(seed);
        _plants = new(seed, bouquet, motion); _falling = new(seed, bouquet, motion); _text = new(seed, bouquet, motion);
        ApplySettings(s);
    }

    public void ApplySettings(Settings s)
    {
        if (!(s.Text.Phrases ?? []).SequenceEqual(_s.Text.Phrases ?? [])) _text.Clear();
        _s = s;
        Parse(s.Cursor.LightColor, ref _light);
        Parse(s.Palette.Stamen[^1], ref _gold);
        if (s.Palette.Ramps.TryGetValue(s.Palette.Active, out var ramp)) Parse(ramp[^1], ref _pink);
    }

    static void Parse(string hex, ref Vector3 color)
    {
        try { color = Palette.HexToLinear(hex); }
        catch (Exception e) when (e is FormatException or OverflowException) { Console.Error.WriteLine($"colour '{hex}' ignored"); }
    }

    public void Step(float dt, in InputState input, Camera cam)
    {
        var cs = _s.Cursor;
        var centre = Vector3.Zero;
        foreach (var h in _bouquet.HeadTransforms) centre += h.Translation / _bouquet.HeadTransforms.Length;
        _orbit.Step(dt, input, cam, cs);
        _cursor.Step(dt, input, cam, centre, cs);
        _wind.Step(dt, _s.Wind, cam, WindEnabled);
        if (!input.RightDown)
        {
            _wind.Splat(_cursor.Position, _cursor.Velocity, cs.WindInjection, dt);
            for (_trail = MathF.Min(_trail + _cursor.Velocity.Length() * dt, 30); _trail > 3; _trail -= 3)
                _motes.Spawn(_cursor.Position, 0.8f, default, _light, 0.9f, 0.6f);
        }
        if (_cursor.Clicked) _falling.Click(cam.Eye, _cursor.Position, cs, _plants);
        _plants.Step(dt, _wind, _s.Wind, _cursor, cs);
        _falling.Step(dt, _wind, cs, _motes, _pink);
        _motes.Step(dt, _wind, _s.Wind.Pollen, _gold, _pink);
        _text.Step(dt, _s, TextEnabled, cam, input.Viewport.Y > 0 ? input.Viewport.Y : 1080);
    }

    public void Emit(SceneFrame frame, Camera cam)
    {
        _falling.Emit(frame);
        _motes.Emit(frame);
        frame.Phrases = _s.Text.Phrases ?? [];
        frame.CursorLightPos = _cursor.Position;
        frame.CursorLightRadius = _s.Cursor.LightRadius;
        float boost = _s.Cursor.LightSpeedBoost * MathF.Min(_cursor.Velocity.Length() / 200, 1);
        frame.CursorLightColor = _light * ((_s.Cursor.LightIntensity + boost) * _cursor.Presence);
    }
}
