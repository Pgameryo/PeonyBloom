using System.Numerics;
using PeonyBloom.Config;
using PeonyBloom.Core;
using PeonyBloom.Scene;
using static PeonyBloom.Core.Easing;

namespace PeonyBloom.Sim;

public sealed class FallingPetals(ulong seed, Bouquet bouquet, MotionState m)
{
    const int FlowerId = 64;
    struct Fall
    {
        public PartParams Part; public MeshKind Mesh; public Matrix4x4 Head;
        public Vector3 Start, Pos, Vel, Spin; public Quaternion Rot; public float Age, Life;
    }
    readonly List<Fall> _all = [];
    Rng _rng = Rng.Substream(seed, 9004);
    int _nextId;

    public void Click(Vector3 eye, Vector3 cursor, CursorSettings s, PlantDynamics plants)
    {
        var ray = Vector3.Normalize(cursor - eye);
        var near = new List<(float Score, int F, int I)>();
        for (int f = 0; f < bouquet.Petals.Length; f++)
            for (int i = 0; i < bouquet.Petals[f].Length; i++)
            {
                ref readonly var p = ref bouquet.Petals[f][i];
                float d = Vector3.Cross(p.Position - eye, ray).Length();
                if (d >= s.ClickRadius) continue;
                plants.Kick(f, i, 1.2f * p.Openness * (1 - d / s.ClickRadius));
                if (p.Part.Type == (int)PartType.Petal && p.RingIndex < 3 && p.Openness > 0.4f && m.Presence[f][i] >= 1)
                    near.Add((Vector3.Distance(p.Position, cursor) + 3 * p.RingIndex, f, i));
            }
        near.Sort();
        int lo = Math.Clamp(s.PetalsPerClick.Lo(1), 0, 100), hi = Math.Clamp(s.PetalsPerClick.Hi(3), lo, 100);
        foreach (var (_, f, i) in near.Take(_rng.Int(lo, hi))) Detach(f, i, s);
    }

    void Detach(int f, int i, CursorSettings s)
    {
        ref readonly var p = ref bouquet.Petals[f][i];
        var part = p.Part;
        (part.FlowerId, part.PartId, part.TextSlot, part.TextAlpha) = (FlowerId, _nextId++ & 4095, -1, 0);
        var head = bouquet.HeadTransforms[f];
        _all.Add(new()
        {
            Part = part, Mesh = p.Mesh, Head = head, Start = p.Position, Pos = p.Position, Rot = Quaternion.Identity,
            Vel = Vector3.Normalize(p.Position - head.Translation + new Vector3(0, 0.01f, 0)) * _rng.Range(14, 24) + new Vector3(0, 8, 0),
            Spin = new(_rng.Range(-1.6f, 1.6f), _rng.Range(-1.2f, 1.2f), _rng.Range(-1.6f, 1.6f)),
            Life = MathF.Max(_rng.Range(s.FallSeconds.Lo(5), s.FallSeconds.Hi(7)), 0.5f),
        });
        m.Presence[f][i] = 0;
    }

    public void Step(float dt, WindField wind, CursorSettings s, Motes motes, Vector3 dust)
    {
        for (int f = 0; f < m.Presence.Length; f++)
            for (int i = 0; i < m.Presence[f].Length; i++)
            {
                ref float p = ref m.Presence[f][i];
                if (p < 1 && (p > 0 || bouquet.Petals[f][i].Openness < 0.1f)) p = MathF.Min(1, p + dt / MathF.Max(s.RegrowSeconds, 0.1f));
            }

        for (int i = _all.Count - 1; i >= 0; i--)
        {
            var x = _all[i];
            x.Age += dt;
            if (x.Age >= x.Life) { _all.RemoveAt(i); continue; }
            var air = wind.Sample(x.Pos) * 8 + Noise.Curl(x.Pos * 0.2f + new Vector3(x.Part.Seed)) * 7 - Vector3.UnitY * s.FallSpeed;
            x.Vel = (x.Vel + air * (3 * dt)) / (1 + 3 * dt);
            x.Pos += x.Vel * dt;
            x.Rot = Quaternion.Normalize(x.Rot + new Quaternion(x.Spin * (0.5f * dt), 0) * x.Rot);
            x.Part.Fade = 1 - Smoothstep(0.4f, 1, x.Age / x.Life);
            if (x.Part.Fade < 1 && _rng.Next() < 14 * dt) motes.Spawn(x.Pos, x.Part.L * 0.35f, x.Vel, dust, 0.6f, _rng.Range(0.8f, 1.8f));
            _all[i] = x;
        }
    }

    public void Emit(SceneFrame frame)
    {
        foreach (var x in _all)
        {
            var part = x.Part;
            part.TransformIndex = frame.AddTransform(x.Head * Matrix4x4.CreateTranslation(-x.Start)
                * Matrix4x4.CreateFromQuaternion(x.Rot) * Matrix4x4.CreateTranslation(x.Pos));
            frame.Parts[(int)x.Mesh].Add(part);
        }
    }
}
