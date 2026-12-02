using System.Numerics;
using PeonyBloom.Config;
using PeonyBloom.Core;
using static PeonyBloom.Core.Easing;

namespace PeonyBloom.Scene;

public sealed class Foliage
{
    struct Leaf { public int Stem, First, Count; public float Along; }

    readonly List<Leaf> _leaves = [];
    readonly List<PartParams> _leaflets = [];
    public Vector3[] Positions { get; }

    public Foliage(Settings s, ulong seed, int flowerCount, Vector4[][] restStems)
    {
        var l = s.Foliage;
        var g = Rng.Substream(seed, 900);
        var mid = new List<Vector3>();
        void Add(int stem, float along, Vector3 at, float az, float len, float tilt, float curl)
        {
            int n = g.Next() < 0.3f ? 2 : 3;
            _leaves.Add(new Leaf { Stem = stem, Along = along, First = _leaflets.Count, Count = n });
            for (int i = 0; i < n; i++)
            {
                float side = i == 0 ? 0 : i == 1 ? 1 : -1, ll = len * (i == 0 ? 1 : g.Range(0.68f, 0.85f));
                _leaflets.Add(new PartParams
                {
                    Azimuth = az + side * g.Range(0.45f, 0.75f), AttachRadius = 0.2f, L = ll, W = ll * g.Range(l.Width) * 0.5f, Seed = g.Range(0, 60),
                    Tilt = tilt + (i == 0 ? 0 : g.Range(0.05f, 0.25f)), Curl = curl * g.Range(0.7f, 1.3f), CupDepth = g.Range(0.2f, 0.45f),
                    Twist = g.Range(-0.5f, 0.5f), RuffleAmp = ll * 0.035f, RuffleFreq = 2, ColorJitter = g.Range(-0.15f, 0.1f),
                    Scale = 1, Fade = 1, TextSlot = -1, Thickness = 0.8f, RingIndex = i,
                    Type = (int)PartType.Leaf, FlowerId = flowerCount, PartId = _leaflets.Count,
                });
            }
            mid.Add(at + new Vector3(MathF.Sin(az) * MathF.Sin(tilt), MathF.Cos(tilt), MathF.Cos(az) * MathF.Sin(tilt)) * len * 0.5f);
        }

        for (int f = 0; f < flowerCount; f++)
        {
            var stem = restStems[f];
            int n = g.Int(l.PerStem[0], l.PerStem[1]);
            for (int i = 0; i < n; i++)
            {
                float up = (i + g.Next()) / n, along = AtHeight(stem, Lerp(l.StemBottom, stem[^1].Y - l.HeadGap, up));
                Add(f, along, OnStem(stem, along), i * 137.508f * Deg + f * 2 + g.Range(-0.3f, 0.3f), g.Range(l.StemLength) * (1 - 0.3f * up), g.Range(35, 60) * Deg, g.Range(30, 70) * Deg);
            }
        }
        foreach (float height in l.BaseHeights)
        {
            int n = g.Int(l.AtBase[0], l.AtBase[1]);
            for (int i = 0; i < n; i++)
            {
                int f = i % flowerCount;
                float along = AtHeight(restStems[f], height + g.Range(-3, 3));
                Add(f, along, OnStem(restStems[f], along), (i + g.Range(-0.3f, 0.3f)) * MathF.Tau / n, g.Range(l.BaseLength), g.Range(35, 70) * Deg, g.Range(15, 60) * Deg);
            }
        }
        Positions = [.. mid];
    }

    static float AtHeight(Vector4[] stem, float y)
    {
        int i = 0;
        while (i < stem.Length - 2 && stem[i + 1].Y < y) i++;
        return (i + Saturate((y - stem[i].Y) / (stem[i + 1].Y - stem[i].Y))) / (stem.Length - 1);
    }

    public static Vector3 OnStem(Vector4[] stem, float along)
    {
        float x = along * (stem.Length - 1);
        int i = Math.Min((int)x, stem.Length - 2);
        return Vector4.Lerp(stem[i], stem[i + 1], x - i).AsVector3();
    }

    public void Emit(SceneFrame frame, Vector4[][] stems, Vector2[] bend)
    {
        for (int i = 0; i < _leaves.Count; i++)
        {
            var leaf = _leaves[i];
            int xf = frame.AddTransform(Matrix4x4.CreateTranslation(OnStem(stems[leaf.Stem], leaf.Along)));
            for (int k = 0; k < leaf.Count; k++)
            {
                var p = _leaflets[leaf.First + k];
                p.TransformIndex = xf;
                p.HingePitch = bend[i].X;
                p.Twist += bend[i].Y;
                p.HingeYaw = bend[i].Y * 0.5f;
                frame.Parts[(int)(k == 0 ? MeshKind.Leaf : MeshKind.Middle)].Add(p);
            }
        }
    }
}
