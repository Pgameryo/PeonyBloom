using System.Numerics;
using System.Runtime.InteropServices;
using PeonyBloom.Core;
using PeonyBloom.Scene;
using Silk.NET.OpenGL;

namespace PeonyBloom.Render;

public sealed unsafe class GBufferPass
{
    public static readonly (int U, int V)[] MeshSizes = [(24, 20), (20, 14), (12, 12), (28, 18), (32, 8)];
    readonly GL _gl;
    readonly ShaderProgram _prog;
    readonly (uint vao, uint count)[] _meshes;
    readonly uint[] _ssbo = new uint[3];
    readonly List<PartParams> _all = [];

    public GBufferPass(GL gl)
    {
        _gl = gl;
        _prog = new(gl, "gbuffer.vert", "gbuffer.frag");
        _meshes = Array.ConvertAll(MeshSizes, s => Grid(s.U, s.V));
        for (int i = 0; i < 3; i++) _ssbo[i] = gl.GenBuffer();
    }

    (uint, uint) Grid(int nu, int nv)
    {
        var verts = new List<Vector2>();
        var idx = new List<ushort>();
        for (int i = 0; i <= nu; i++)
            for (int j = 0; j <= nv; j++)
            {
                verts.Add(new(i / (float)nu, j * 2f / nv - 1));
                if (i == nu || j == nv) continue;
                int a = i * (nv + 1) + j, b = a + nv + 1;
                idx.AddRange([(ushort)a, (ushort)b, (ushort)(a + 1), (ushort)(a + 1), (ushort)b, (ushort)(b + 1)]);
            }
        uint vao = _gl.GenVertexArray();
        _gl.BindVertexArray(vao);
        _gl.BindBuffer(BufferTargetARB.ArrayBuffer, _gl.GenBuffer());
        _gl.BufferData<Vector2>(BufferTargetARB.ArrayBuffer, CollectionsMarshal.AsSpan(verts), BufferUsageARB.StaticDraw);
        _gl.BindBuffer(BufferTargetARB.ElementArrayBuffer, _gl.GenBuffer());
        _gl.BufferData<ushort>(BufferTargetARB.ElementArrayBuffer, CollectionsMarshal.AsSpan(idx), BufferUsageARB.StaticDraw);
        _gl.EnableVertexAttribArray(0);
        _gl.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, 8, null);
        return (vao, (uint)idx.Count);
    }

    void Upload<T>(int binding, ReadOnlySpan<T> data) where T : unmanaged
    {
        _gl.BindBuffer(BufferTargetARB.ShaderStorageBuffer, _ssbo[binding]);
        if (data.IsEmpty) _gl.BufferData(BufferTargetARB.ShaderStorageBuffer, 256, null, BufferUsageARB.StreamDraw);
        else _gl.BufferData(BufferTargetARB.ShaderStorageBuffer, data, BufferUsageARB.StreamDraw);
        _gl.BindBufferBase(BufferTargetARB.ShaderStorageBuffer, (uint)binding, _ssbo[binding]);
    }

    public void Upload(RenderContext c)
    {
        _all.Clear();
        foreach (var l in c.Frame.Parts) _all.AddRange(l);
        Upload<PartParams>(0, CollectionsMarshal.AsSpan(_all));
        Upload<Matrix4x4>(1, CollectionsMarshal.AsSpan(c.Frame.Transforms));
        Upload<Vector4>(2, CollectionsMarshal.AsSpan(c.Frame.StemPoints));
    }

    public void DrawGeometry(RenderContext c, ShaderProgram p)
    {
        p.Set("uTime", c.Time);
        int at = 0;
        for (int i = 0; i < _meshes.Length; i++)
        {
            int n = c.Frame.Parts[i].Count;
            if (n > 0)
            {
                p.Set("uBase", at);
                _gl.BindVertexArray(_meshes[i].vao);
                _gl.DrawElementsInstanced(PrimitiveType.Triangles, _meshes[i].count, DrawElementsType.UnsignedShort, null, (uint)n);
            }
            at += n;
        }
    }

    public void Render(RenderContext c)
    {
        c.GBuffer.Bind();
        _gl.Enable(EnableCap.DepthTest);
        _gl.Disable(EnableCap.Blend);
        _gl.Disable(EnableCap.CullFace);
        _gl.DepthFunc(DepthFunction.Less);
        float one = 1;
        _gl.ClearBuffer(BufferKind.Depth, 0, &one);
        uint* zero = stackalloc uint[4];
        for (int i = 0; i < 4; i++)
            if (i == 2) _gl.ClearBuffer(BufferKind.Color, i, zero); else _gl.ClearBuffer(BufferKind.Color, i, (float*)zero);

        var pal = c.S.Palette;
        _prog.Use();
        _prog.Set("uView", c.Cam.View);
        _prog.Set("uProj", c.Cam.Proj);
        _prog.Set("uPetalRamp", Palette.Ramp(pal.Ramps[pal.Active]));
        _prog.Set("uStamenRamp", Palette.Ramp(pal.Stamen));
        _prog.Set("uLeafRamp", Palette.Ramp(pal.Leaf));
        _prog.Set("uStemRamp", Palette.Ramp(pal.Stem));
        DrawGeometry(c, _prog);
    }
}
