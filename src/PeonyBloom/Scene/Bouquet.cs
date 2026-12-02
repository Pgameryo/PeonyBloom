using System.Numerics;
using System.Runtime.Intrinsics;
using PeonyBloom.Config;
using static PeonyBloom.Core.Easing;

namespace PeonyBloom.Scene;

public sealed class Bouquet
{
    const int Points = SceneFrame.StemPointCount;
    readonly Settings _s;
    readonly Flower[] _flowers;
    readonly Foliage _foliage;
    readonly Vector4[][] _restStems, _stems;
    readonly Matrix4x4[] _restHeads;
    Vector2[] _leafBend = [];
    float _time;

    public bool Intro { get; set; }
    public int FlowerCount => _flowers.Length;
    public PetalInfo[][] Petals { get; }
    public Matrix4x4[] HeadTransforms { get; }
    public Vector3[] LeafPositions => _foliage.Positions;
    public int LeafCount => LeafPositions.Length;

    public Bouquet(Settings s, ulong seed)
    {
        _s = s;
        var presets = s.Flower.Presets;
        _flowers = [.. presets.Select((_, f) => PeonyBuilder.Build(s, seed, f))];
        Petals = Array.ConvertAll(_flowers, f => f.Petals);
        HeadTransforms = new Matrix4x4[presets.Length];
        _restHeads = Array.ConvertAll(presets, p => Matrix4x4.CreateRotationX(p.TiltDegrees * Deg) * Matrix4x4.CreateRotationY(p.YawDegrees * Deg));
        _restStems = [.. presets.Select((p, f) => RestStem(p, _restHeads[f]))];
        _stems = Array.ConvertAll(_restStems, r => (Vector4[])r.Clone());
        _foliage = new(s, seed, presets.Length, _restStems);
    }

    static Vector4[] RestStem(FlowerPreset p, Matrix4x4 head)
    {
        var d = new Vector3(p.Head[0], p.Head[1], p.Head[2]);
        var a = new Vector3(d.X * 0.12f, -46, d.Z * 0.3f - 2);
        var b = a + new Vector3(0, 40, 0);
        var c = d - Vector3.TransformNormal(Vector3.UnitY, head) * 15;
        return [.. Enumerable.Range(0, Points).Select(i =>
        {
            float t = i / (float)(Points - 1), k = 1 - t;
            return new Vector4(k * k * k * a + 3 * k * k * t * b + 3 * k * t * t * c + t * t * t * d, Lerp(0.5f, 0.36f, t));
        })];
    }

    static Matrix4x4 Lean(Vector2 b)
    {
        float a = b.Length();
        return a < 1e-6f ? Matrix4x4.Identity : Matrix4x4.CreateFromAxisAngle(new Vector3(b.Y, 0, -b.X) / a, a);
    }

    public void Update(float time, MotionState m)
    {
        _time = time;
        _leafBend = m.LeafBend;
        var bloom = _s.Bloom;
        for (int f = 0; f < _flowers.Length; f++)
        {
            var rest = _restStems[f];
            var stem = _stems[f];
            Vector2 bend = default;
            for (int i = 1; i < Points; i++)
            {
                bend += m.StemBend[f, i - 1];
                var seg = Vector3.TransformNormal((rest[i] - rest[i - 1]).AsVector3(), Lean(bend));
                stem[i] = new Vector4(stem[i - 1].AsVector3() + seg, rest[i].W);
            }
            var head = HeadTransforms[f] = Matrix4x4.CreateRotationX(m.HeadTilt[f].X) * _restHeads[f]
                * Matrix4x4.CreateRotationY(m.HeadTilt[f].Y) * Lean(bend) * Matrix4x4.CreateTranslation(stem[^1].AsVector3());

            float c = Timeline.CycleTime(bloom, time, _s.Flower.Presets[f].PhaseOffset, Intro);
            float size = 1 + 0.015f * MathF.Sin(c / bloom.CycleSeconds * MathF.Tau * 10);
            if (Intro) size *= Timeline.Intro(time).Swell;

            var fl = _flowers[f];
            for (int i = 0; i < fl.Petals.Length; i++)
            {
                ref var info = ref fl.Petals[i];
                ref var p = ref info.Part;
                ref var pose = ref fl.Poses[i];
                float o = info.Openness = Timeline.Openness(bloom, c, pose.Delay, pose.Dur, pose.CloseDelay);
                pose.Apply(ref p, fl.Shapes[i], o, size);
                p.Scale *= m.Presence[f][i];
                p.HingePitch = m.PetalHinge[f][i].X;
                p.HingeYaw = m.PetalHinge[f][i].Y;
                p.TextSlot = m.TextSlot[f][i];
                p.TextAlpha = m.TextAlpha[f][i];
                p.FlutterAmp = m.Flutter * o;

                var (sinA, cosA) = MathF.SinCos(p.Azimuth + p.HingeYaw);
                var (sin0, cos0) = MathF.SinCos(p.Tilt + p.HingePitch);
                var (sin1, cos1) = MathF.SinCos(p.Tilt + p.HingePitch + p.Curl * 0.6f);
                float k = MathF.Abs(p.Curl) < 1e-3f ? 1e-3f : p.Curl, len = p.L * p.Scale;
                float outward = p.AttachRadius + (cos0 - cos1) / k * len, up = p.AttachHeight + (sin1 - sin0) / k * len;
                info.Position = Vector3.Transform(new Vector3(sinA * outward, up, cosA * outward), head);
                info.Normal = Vector3.TransformNormal(new Vector3(-sinA * cos1, sin1, -cosA * cos1), head);
                info.Area = len * p.W * p.Scale * 1.5f;
            }
            for (int i = 0; i < fl.Extras.Length; i++)
            {
                ref var pose = ref fl.ExtraPoses[i];
                pose.Apply(ref fl.Extras[i], fl.ExtraShapes[i], Timeline.Openness(bloom, c, pose.Delay, pose.Dur, pose.CloseDelay), size);
            }
        }
    }

    public void Emit(SceneFrame frame)
    {
        for (int f = 0; f < _flowers.Length; f++)
        {
            int xf = frame.AddTransform(HeadTransforms[f]);
            foreach (ref var p in Petals[f].AsSpan())
            {
                if (p.Part.Scale <= 0.01f) continue;
                var part = p.Part;
                part.TransformIndex = xf;
                frame.Parts[(int)p.Mesh].Add(part);
            }
            foreach (var e in _flowers[f].Extras)
                if (e.Scale > 0.01f) frame.Parts[(int)(e.Type == (int)PartType.Sepal ? MeshKind.Middle : MeshKind.Centre)].Add(e with { TransformIndex = xf });
            frame.StemPoints.AddRange(_stems[f]);
            frame.Parts[(int)MeshKind.Stem].Add(new PartParams
            { Type = (int)PartType.Stem, StemIndex = f, FlowerId = f, PartId = 4000, Scale = 1, Fade = 1, Thickness = 1, TextSlot = -1, TransformIndex = xf });
        }
        _foliage.Emit(frame, _stems, _leafBend);
        if (Intro && _time < Timeline.IntroSeconds) EmitIntro(frame);
    }

    void EmitIntro(SceneFrame frame)
    {
        var (rise, swell) = Timeline.Intro(_time);
        rise = Lerp(0.42f, 1, rise);
        for (int f = 0; f < _stems.Length; f++)
        {
            var stem = _stems[f];
            if (swell < 1) frame.Parts[(int)MeshKind.Middle].Add(new PartParams
            {
                Type = (int)PartType.TestSphere, FlowerId = f, PartId = 4001, L = 0.7f * (1 - swell), Scale = 1, Fade = 1, TextSlot = -1, Emissive = 1,
                ColorBias = 0.9f, TransformIndex = frame.AddTransform(Matrix4x4.CreateTranslation(Foliage.OnStem(stem, rise))),
            });
            for (int i = 0; i < 14; i++)
            {
                float t = rise - i * 0.012f;
                if (t < 0.42f) continue;
                frame.Motes.Add(new Mote
                {
                    Position = Foliage.OnStem(stem, t), Brightness = (1 - i / 14f) * (1 - swell) * 2,
                    Color = new(1, 0.72f, 0.82f), Glyph = i < 4 ? '*' : i < 9 ? '+' : '.',
                });
            }
        }
    }
}
