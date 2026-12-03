using System.Numerics;
using PeonyBloom.Config;
using PeonyBloom.Interaction;
using PeonyBloom.Sim;

namespace PeonyBloom.Scene;

public sealed class World
{
    public const float Dt = 1f / 120f;
    readonly bool _test;
    double _time;
    public float Time { get => (float)_time; set => _time = value; }
    public Bouquet Bouquet { get; }
    public MotionState Motion { get; }
    public Simulation Sim { get; }

    public World(Settings s, ulong seed, bool testScene)
    {
        _test = testScene;
        Bouquet = new(s, seed);
        Motion = new([.. Bouquet.Petals.Select(p => p.Length)], Bouquet.LeafCount);
        Sim = new(s, seed, Bouquet, Motion);
        Bouquet.Update(0, Motion);
    }

    public void Step(in InputState input, Camera cam, float timeScale = 1)
    {
        _time += (double)Dt * timeScale * Sim.TimeScale;
        Sim.Step(Dt, input, cam);
        Bouquet.Update(Time, Motion);
    }

    public void Emit(SceneFrame frame, Camera cam)
    {
        frame.Clear();
        if (_test) { EmitTest(frame); return; }
        Bouquet.Emit(frame);
        Sim.Emit(frame, cam);
    }

    void EmitTest(SceneFrame frame)
    {
        var spin = Matrix4x4.CreateFromYawPitchRoll(Time * 0.5f, Time * 0.3f, 0);
        PartParams P(PartType t, int id, Matrix4x4 m) => new()
        { Type = (int)t, PartId = id, L = 9, Scale = 1, Fade = 1, ColorBias = 0.3f, ColorSpan = 0.6f, Thickness = 1, TextSlot = -1, TransformIndex = frame.AddTransform(m) };
        frame.Parts[(int)MeshKind.Guard].Add(P(PartType.TestSphere, 1, spin * Matrix4x4.CreateTranslation(-14, 24, 0)));
        Matrix4x4[] faces = [Matrix4x4.Identity, Matrix4x4.CreateRotationY(MathF.PI / 2), Matrix4x4.CreateRotationY(MathF.PI),
            Matrix4x4.CreateRotationY(-MathF.PI / 2), Matrix4x4.CreateRotationX(MathF.PI / 2), Matrix4x4.CreateRotationX(-MathF.PI / 2)];
        for (int i = 0; i < 6; i++)
            frame.Parts[(int)MeshKind.Centre].Add(P(PartType.TestQuad, 2 + i, faces[i] * spin * Matrix4x4.CreateTranslation(14, 24, 0)));
    }
}
