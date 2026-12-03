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
    bool _now;

    public void Clear()
    {
        foreach (var x in _shown) Hide(x);
        _shown.Clear();
    }

    void Hide(Shown x) { m.TextSlot[x.F][x.I] = -1; m.TextAlpha[x.F][x.I] = 0; }

    public void Step(float dt, Settings s, bool enabled, Camera cam)
    {
        enabled &= s.Text.Enabled;
        for (int k = _shown.Count - 1; k >= 0; k--)
        {
            var x = _shown[k];
            x.Age += dt;
            if (!enabled || bouquet.Petals[x.F][x.I].Openness < s.Text.RequireOpenness || Readability(s, x.F, bouquet.Petals[x.F][x.I], cam) == 0)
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
        if (enabled && _shown.Count < s.Text.MaxConcurrent) Roll(s, cam);
    }

    public void ShowNow()
    {
        Clear();
        _now = true;
        _untilRoll = 0;
    }

    void Roll(Settings s, Camera cam)
    {
        var phrases = s.Text.Shown;
        var fits = Enumerable.Range(0, Math.Min(phrases.Length, MaxPhrases)).Where(k => phrases[k] is { Length: > 0 }).ToArray();
        if (fits.Length == 0 || (!_now && _rng.Next() >= s.Text.Chance)) return;
        var best = new List<(float Score, int F, int I)>();
        for (int f = 0; f < bouquet.Petals.Length; f++)
            for (int i = 0; i < bouquet.Petals[f].Length && !_shown.Exists(x => x.F == f); i++)
            {
                ref readonly var p = ref bouquet.Petals[f][i];
                if (p.Part.Type != (int)PartType.Petal || p.Openness < s.Text.RequireOpenness || m.Presence[f][i] < 1
                    || m.TextSlot[f][i] >= 0 || (!_now && _rest[f][i] > 0) || p.RingIndex >= s.Flower.Rings.Length
                    || !(s.Text.EligibleRings ?? []).Contains(s.Flower.Rings[p.RingIndex].Name, StringComparer.OrdinalIgnoreCase)) continue;
                float score = Readability(s, f, p, cam);
                if (score > 0) best.Add((score, f, i));
            }
        if (best.Count == 0) return;
        best.Sort((a, b) => b.Score.CompareTo(a.Score));
        var (_, pf, pi) = best[_now ? 0 : _rng.Int(0, Math.Min(best.Count, 4) - 1)];
        m.TextSlot[pf][pi] = fits[_rng.Int(0, fits.Length - 1)];
        _shown.Add(new() { F = pf, I = pi, Life = _now ? s.Text.MaxShowSeconds : _rng.Range(s.Text.MinShowSeconds, s.Text.MaxShowSeconds) });
        _now = false;
    }

    float Readability(Settings s, int f, in PetalInfo p, Camera cam)
    {
        var toEye = cam.Eye - p.Position;
        float distance = toEye.Length();
        toEye /= distance;
        float az = p.Part.Azimuth;
        var across = Vector3.TransformNormal(new(MathF.Cos(az), 0, -MathF.Sin(az)), bouquet.HeadTransforms[f]);
        float facing = MathF.Abs(Vector3.Dot(p.Normal, toEye)), level = MathF.Abs(Vector3.Dot(across, cam.Basis.Right));
        if (facing < 0.5f || level < 0.8f) return 0;
        for (int g = 0; g < bouquet.Petals.Length; g++)
        {
            if (g == f || bouquet.Petals[g].Length == 0) continue;
            var to = bouquet.HeadTransforms[g].Translation - p.Position;
            float nearer = Vector3.Dot(to, toEye), radius = s.Flower.Presets[g].Radius * Lerp(0.4f, 1.3f, bouquet.Petals[g][0].Openness);
            if (nearer > 0 && (to - nearer * toEye).Length() < radius) return 0;
        }
        float lower = -Vector3.Dot(Vector3.Normalize(p.Position - bouquet.HeadTransforms[f].Translation), cam.Basis.Up);
        return lower < 0.2f ? 0 : facing * level * p.Part.W * (1 + lower);
    }
}
