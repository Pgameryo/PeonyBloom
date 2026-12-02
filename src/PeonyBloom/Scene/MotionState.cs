using System.Numerics;

namespace PeonyBloom.Scene;

public sealed class MotionState
{
    public const int StemSegments = SceneFrame.StemPointCount - 1;
    public readonly Vector2[,] StemBend;
    public readonly Vector2[] HeadTilt;
    public readonly Vector2[][] PetalHinge;
    public readonly float[][] Presence;
    public readonly int[][] TextSlot;
    public readonly float[][] TextAlpha;
    public readonly Vector2[] LeafBend;
    public float Flutter;

    public MotionState(int[] petalCounts, int leafCount)
    {
        int n = petalCounts.Length;
        StemBend = new Vector2[n, StemSegments];
        HeadTilt = new Vector2[n];
        PetalHinge = Array.ConvertAll(petalCounts, c => new Vector2[c]);
        Presence = Array.ConvertAll(petalCounts, c => Enumerable.Repeat(1f, c).ToArray());
        TextSlot = Array.ConvertAll(petalCounts, c => Enumerable.Repeat(-1, c).ToArray());
        TextAlpha = Array.ConvertAll(petalCounts, c => new float[c]);
        LeafBend = new Vector2[leafCount];
    }
}

public struct PetalInfo
{
    public Vector3 Position;
    public Vector3 Normal;
    public float Openness;
    public float Area;
    public int RingIndex;
    public MeshKind Mesh;
    public PartParams Part;
}
