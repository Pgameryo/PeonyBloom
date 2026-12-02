using System.Numerics;
using System.Runtime.InteropServices;

namespace PeonyBloom.Scene;

public enum PartType { Petal, Petaloid, Stamen, Sepal, Leaf, Stem, TestSphere, TestQuad }

public enum MeshKind { Guard, Middle, Centre, Leaf, Stem }

[StructLayout(LayoutKind.Sequential)]
public struct PartParams
{
    public float Azimuth, AttachRadius, AttachHeight, Seed;
    public float L, W, Tilt, Curl;
    public float Twist, CupDepth, RuffleAmp, RuffleFreq;
    public float EdgeRuffle, CrinkleAmp, FringeAmp, FringeTeeth;
    public float NotchDepth, HingePitch, HingeYaw, FlutterPhase;
    public float FlutterAmp, Scale, Thickness, Emissive;
    public float ColorBias, ColorSpan, ColorJitter, RingDepth01;
    public float TextAlpha, Fade, Extra0, Extra1;
    public int Type, RingIndex, FlowerId, PartId;
    public int TransformIndex, TextSlot, StemIndex, Flags;
}

[StructLayout(LayoutKind.Sequential)]
public struct Mote
{
    public Vector3 Position;
    public float Brightness;
    public Vector3 Color;
    public float Glyph;
}

public sealed class SceneFrame
{
    public const int StemPointCount = 5;
    public readonly List<PartParams>[] Parts = [.. Enum.GetValues<MeshKind>().Select(_ => new List<PartParams>())];
    public readonly List<Matrix4x4> Transforms = [];
    public readonly List<Vector4> StemPoints = [];
    public readonly List<Mote> Motes = [];
    public string[] Phrases = [];
    public Vector3 CursorLightPos;
    public Vector3 CursorLightColor;
    public float CursorLightRadius = 18;

    public void Clear()
    {
        foreach (var p in Parts) p.Clear();
        Transforms.Clear(); StemPoints.Clear(); Motes.Clear();
        CursorLightColor = default;
    }
    public int AddTransform(Matrix4x4 m) { Transforms.Add(m); return Transforms.Count - 1; }
}
