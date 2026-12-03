using System.Numerics;
using PeonyBloom.Config;
using PeonyBloom.Core;
using PeonyBloom.Interaction;
using PeonyBloom.Scene;
using static PeonyBloom.Core.Easing;

namespace PeonyBloom.Sim;

public sealed class TextScheduler(ulong seed, Bouquet bouquet, MotionState m)
{
    const float FadeSeconds = 0.6f;
    const int MaxPhrases = 254;
    struct Shown { public int F, I; public float Age, Life; }
    readonly List<Shown> _shown = [];
    readonly float[][] _rest = Array.ConvertAll(m.TextAlpha, a => new float[a.Length]);
    Rng _rng = Rng.Substream(seed, 9005);
    float _untilRoll = 1;

    public void Clear()
    {
        foreach (var x in _shown) Hide(x);
        _shown.Clear();
    }

    void Hide(Shown x) { m.TextSlot[x.F][x.I] = -1; m.TextAlpha[x.F][x.I] = 0; }

    public void Step(float dt, Settings s, bool enabled, Camera cam, float viewportHeight)
    {
        enabled &= s.Text.Enabled;
        for (int k = _shown.Count - 1; k >= 0; k--)
        {
            var x = _shown[k];
            x.Age += dt;
            if (!enabled || bouquet.Petals[x.F][x.I].Openness < s.Text.RequireOpenness)
                x.Life = MathF.Min(x.Life, x.Age + FadeSeconds * m.TextAlpha[x.F][x.I]);
            if (x.Age >= x.Life || m.Presence[x.F][x.I] < 1)
            {
                Hide(x);
                _rest[x.F][x.I] = s.Text.CooldownSeconds;
                _shown.RemoveAt(k);
                continue;
            }
            m.TextAlpha[x.F][x.I] = Saturate(MathF.Min(x.Age, x.Life - x.Age) / FadeSeconds);
            _shown[k] = x;
        }
        if ((_untilRoll -= dt) > 0) return;
        _untilRoll += 1;
        foreach (var r in _rest) for (int i = 0; i < r.Length; i++) r[i] -= 1;
        if (enabled && _shown.Count < s.Text.MaxConcurrent) Roll(s, cam, viewportHeight);
    }

    void Roll(Settings s, Camera cam, float viewportHeight)
    {
        var phrases = s.Text.Phrases ?? [];
        var eligible = new List<(int F, int I, List<int> Fits)>();
        for (int f = 0; f < bouquet.Petals.Length; f++)
            for (int i = 0; i < bouquet.Petals[f].Length; i++)
            {
                ref readonly var p = ref bouquet.Petals[f][i];
                if (p.Part.Type != (int)PartType.Petal || p.Openness < s.Text.RequireOpenness || m.Presence[f][i] < 1
                    || m.TextSlot[f][i] >= 0 || _rest[f][i] > 0 || p.RingIndex >= s.Flower.Rings.Length
                    || !(s.Text.EligibleRings ?? []).Contains(s.Flower.Rings[p.RingIndex].Name, StringComparer.OrdinalIgnoreCase)) continue;
                float room = Characters(p, bouquet.HeadTransforms[f].Translation, s.Render, cam, viewportHeight);
                if (room < 5) continue;
                var fits = Enumerable.Range(0, Math.Min(phrases.Length, MaxPhrases)).Where(k => phrases[k] is { Length: > 0 } t && t.Length + 2 <= room).ToList();
                if (fits.Count > 0) eligible.Add((f, i, fits));
            }
        foreach (var (f, i, fits) in eligible)
        {
            if (_rng.Next() >= s.Text.Chance / eligible.Count) continue;
            m.TextSlot[f][i] = fits[_rng.Int(0, fits.Count - 1)];
            _shown.Add(new() { F = f, I = i, Life = _rng.Range(s.Text.MinShowSeconds, s.Text.MaxShowSeconds) });
            if (_shown.Count >= s.Text.MaxConcurrent) return;
        }
    }

    static float Characters(in PetalInfo p, Vector3 head, RenderSettings r, Camera cam, float viewportHeight)
    {
        var toEye = cam.Eye - p.Position;
        float distance = toEye.Length(), pixelsPerCm = viewportHeight / (2 * MathF.Tan(cam.FovY / 2) * distance);
        if (MathF.Abs(Vector3.Dot(p.Normal, toEye)) < 0.4f * distance || 0.7f * p.Part.W * pixelsPerCm < r.CellHeight) return 0;
        var (right, up, _) = cam.Basis;
        var spine = Vector3.Normalize(p.Position - head) * (p.Part.L * p.Part.Scale * pixelsPerCm);
        return MathF.Max(MathF.Abs(Vector3.Dot(spine, right)) / Math.Max(r.CellWidth, 1), MathF.Abs(Vector3.Dot(spine, up)) / Math.Max(r.CellHeight, 1));
    }
}
