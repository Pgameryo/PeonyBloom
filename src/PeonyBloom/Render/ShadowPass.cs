using System.Numerics;
using PeonyBloom.Config;
using Silk.NET.OpenGL;

namespace PeonyBloom.Render;

public sealed unsafe class ShadowPass(GL gl, GBufferPass geometry)
{
    const int Size = 2048;
    readonly RenderTarget _map = new(gl, true);
    readonly ShaderProgram _p = new(gl, "gbuffer.vert", "shadow.frag");

    public void Render(RenderContext c)
    {
        Vector3 lo = new(0, -12, 0), hi = lo;
        foreach (var f in c.S.Flower.Presets)
        {
            var head = new Vector3(f.Head[0], f.Head[1], f.Head[2]);
            lo = Vector3.Min(lo, head - new Vector3(f.Radius * 1.2f));
            hi = Vector3.Max(hi, head + new Vector3(f.Radius * 1.2f));
        }
        var centre = (lo + hi) / 2;
        float r = (hi - lo).Length() / 2;
        var toKey = LightSettings.Direction(c.S.Render.Light.KeyDirection);
        var up = MathF.Abs(toKey.Y) > 0.99f ? Vector3.UnitZ : Vector3.UnitY;
        var view = Matrix4x4.CreateLookAt(centre + toKey * 2 * r, centre, up);
        var proj = Matrix4x4.CreateOrthographic(2 * r, 2 * r, 0, 4 * r);
        c.LightViewProj = view * proj;

        _map.Size(Size, Size).Bind();
        c.ShadowMap = _map.Depth;
        gl.Enable(EnableCap.DepthTest);
        gl.DepthFunc(DepthFunction.Less);
        gl.Disable(EnableCap.CullFace);
        gl.Disable(EnableCap.Blend);
        float one = 1;
        gl.ClearBuffer(BufferKind.Depth, 0, &one);
        gl.Enable(EnableCap.PolygonOffsetFill);
        gl.PolygonOffset(2, 4);
        _p.Use();
        _p.Set("uView", view);
        _p.Set("uProj", proj);
        geometry.DrawGeometry(c, _p);
        gl.Disable(EnableCap.PolygonOffsetFill);
    }
}
