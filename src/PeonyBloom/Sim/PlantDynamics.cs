using System.Numerics;
using PeonyBloom.Config;
using PeonyBloom.Core;
using PeonyBloom.Interaction;
using PeonyBloom.Scene;
using static PeonyBloom.Core.Easing;

namespace PeonyBloom.Sim;

public sealed class PlantDynamics(ulong seed, Bouquet bouquet, MotionState m)
{
    readonly Vector2[,] _stemV = new Vector2[m.HeadTilt.Length, MotionState.StemSegments];
    readonly Vector2[] _headV = new Vector2[m.HeadTilt.Length], _leafV = new Vector2[m.LeafBend.Length];
    readonly Vector2[][] _petalV = Array.ConvertAll(m.PetalHinge, p => new Vector2[p.Length]);

    public void Step(float dt, WindField wind, WindSettings s, CursorController cursor, CursorSettings cs)
    {
        float gale = 0;
        for (int f = 0; f < m.HeadTilt.Length; f++)
        {
            var head = bouquet.HeadTransforms[f].Translation;
            var w = wind.Sample(head);
            var push = new Vector2(w.X, w.Z);
            gale = MathF.Max(gale, w.Length());
            for (int i = 0; i < MotionState.StemSegments; i++)
                Spring.Step(ref m.StemBend[f, i], ref _stemV[f, i], Spring.Soft(push * s.StemGain, 0.12f),
                    Lerp(s.StemHz.Lo(0.35f), s.StemHz.Hi(0.5f), i / (MotionState.StemSegments - 1f)), s.StemDamping, dt);

            var look = (cursor.Position - head) / 15;
            var turn = new Vector2(-look.Y, look.X);
            turn *= cursor.Presence * Math.Clamp(cs.HeadTurnDegrees, -45, 45) * Deg / MathF.Max(1, turn.Length());
            Spring.Step(ref m.HeadTilt[f], ref _headV[f], turn + Spring.Soft(new Vector2(push.Y, push.X) * s.HeadNod, 0.15f), 0.6f, 0.5f, dt);

            var petals = bouquet.Petals[f];
            for (int i = 0; i < petals.Length; i++)
            {
                ref readonly var p = ref petals[i];
                float depth = p.Part.RingDepth01;
                var v = wind.Sample(p.Position);
                var spine = p.Position - head;
                var side = Vector3.Cross(p.Normal, spine) / MathF.Max(spine.Length(), 0.01f);
                float gain = Lerp(s.PetalGain.Lo(0.07f), s.PetalGain.Hi(0.03f), depth) * p.Area / 40 * Lerp(0.1f, 1, p.Openness);
                var target = new Vector2(-Vector3.Dot(v, p.Normal), 0.5f * Vector3.Dot(v, side)) * gain;
                Spring.Step(ref m.PetalHinge[f][i], ref _petalV[f][i], Spring.Soft(target, 0.35f),
                    Lerp(s.PetalHz.Lo(2), s.PetalHz.Hi(4), depth), s.PetalDamping, dt);
            }
        }

        for (int i = 0; i < _leafV.Length; i++)
        {
            float own = Rng.Substream(seed, 9002, i).Next();
            var v = wind.Sample(bouquet.LeafPositions[i]);
            var target = new Vector2(0.5f * v.X - v.Y, (own < 0.5f ? 1 : -1) * v.X + v.Z) * s.LeafGain;
            Spring.Step(ref m.LeafBend[i], ref _leafV[i], Spring.Soft(target, 0.5f), Lerp(s.LeafHz.Lo(0.9f), s.LeafHz.Hi(1.4f), own), s.LeafDamping, dt);
        }
        m.Flutter += (Saturate(gale * s.Flutter) - m.Flutter) * (1 - MathF.Exp(-3 * dt));
    }

    public void Kick(int flower, int petal, float speed) => _petalV[flower][petal].X += speed;
}
