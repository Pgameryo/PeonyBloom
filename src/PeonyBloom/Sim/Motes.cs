using System.Numerics;
using PeonyBloom.Core;
using PeonyBloom.Scene;

namespace PeonyBloom.Sim;

public sealed class Motes(ulong seed)
{
    struct Grain { public Vector3 Pos, Vel, Color; public float Age, Life, Brightness; public char Glyph; public bool Pollen; }
    readonly List<Grain> _all = [];
    Rng _rng = Rng.Substream(seed, 9003);
    int _pollen;
    bool _started;

    public void Spawn(Vector3 at, float spread, Vector3 vel, Vector3 color, float brightness, float life) => _all.Add(new()
    {
        Pos = at + new Vector3(_rng.Range(-1, 1), _rng.Range(-1, 1), _rng.Range(-1, 1)) * spread,
        Vel = vel, Color = color, Brightness = brightness, Life = life, Glyph = _rng.Next() < 0.3f ? '*' : '.',
    });

    public void Step(float dt, WindField wind, int pollen, Vector3 gold, Vector3 pink)
    {
        for (pollen = Math.Clamp(pollen, 0, 1000); _pollen < pollen; _pollen++)
        {
            float life = _rng.Range(8, 14);
            _all.Add(new()
            {
                Pos = new(_rng.Range(-45, 45), _rng.Range(-2, 50), _rng.Range(-15, 22)), Color = _rng.Next() < 0.6f ? gold : pink,
                Brightness = _rng.Range(0.12f, 0.35f), Life = life, Age = _started ? 0 : life * _rng.Next(), Glyph = '.', Pollen = true,
            });
        }
        _started = true;
        for (int i = _all.Count - 1; i >= 0; i--)
        {
            var g = _all[i];
            g.Age += dt;
            if (g.Age >= g.Life)
            {
                if (g.Pollen) _pollen--;
                _all.RemoveAt(i);
                continue;
            }
            var air = wind.Sample(g.Pos) * 4 + Noise.Curl(g.Pos * 0.12f) * 2;
            g.Vel = (g.Vel + air * (3 * dt)) / (1 + 3 * dt);
            g.Pos += g.Vel * dt;
            _all[i] = g;
        }
    }

    public void Emit(SceneFrame frame)
    {
        foreach (var g in _all)
        {
            float t = g.Age / g.Life;
            frame.Motes.Add(new() { Position = g.Pos, Color = g.Color, Glyph = g.Glyph, Brightness = g.Brightness * (g.Pollen ? MathF.Sin(t * MathF.PI) : 1 - t) });
        }
    }
}
