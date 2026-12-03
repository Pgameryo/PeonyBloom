using System.Numerics;
using PeonyBloom.Config;
using PeonyBloom.Interaction;
using PeonyBloom.Scene;
using Silk.NET.OpenGL;

namespace PeonyBloom.Render;

public sealed class RenderContext(GL gl)
{
    public readonly GL Gl = gl;
    public Settings S = new();
    public Camera Cam = new();
    public SceneFrame Frame = new();
    public int Width, Height;
    public float Time;
    public bool Edges = true, Glow = true;
    public string DebugView = "final";

    public readonly RenderTarget GBuffer = new(gl, true, SizedInternalFormat.Rgba16f, SizedInternalFormat.Rgba16f, SizedInternalFormat.RG32ui, SizedInternalFormat.Rgba16f);
    public readonly RenderTarget Lit = new(gl, false, SizedInternalFormat.Rgba16f);
    public readonly RenderTarget Composed = new(gl, false, SizedInternalFormat.Rgba16f);
    public readonly RenderTarget Final = new(gl, false, SizedInternalFormat.Rgba8);
    public uint ShadowMap, AoTex;
    public Matrix4x4 LightViewProj = Matrix4x4.Identity;

    readonly uint _vao = gl.GenVertexArray();
    public void Fullscreen()
    {
        Gl.Disable(EnableCap.DepthTest);
        Gl.BindVertexArray(_vao);
        Gl.DrawArrays(PrimitiveType.Triangles, 0, 3);
    }
}

public sealed class Renderer
{
    public readonly RenderContext Ctx;
    readonly GBufferPass _gbuffer;
    readonly ShadowPass _shadow;
    readonly LightingPass _lighting;
    readonly AsciiPasses _ascii;
    readonly BloomPass _bloom;
    readonly TonemapPass _tonemap;
    readonly DebugViews _debug;

    public Renderer(GL gl)
    {
        Ctx = new(gl);
        _gbuffer = new(gl); _shadow = new(gl, _gbuffer); _lighting = new(gl);
        _ascii = new(gl); _bloom = new(gl); _tonemap = new(gl); _debug = new(gl);
    }

    public void Render(int w, int h)
    {
        (Ctx.Width, Ctx.Height) = (w, h);
        Ctx.Cam.Aspect = w / (float)h;
        Ctx.GBuffer.Size(w, h); Ctx.Lit.Size(w, h); Ctx.Composed.Size(w, h); Ctx.Final.Size(w, h);
        // pass order matters
        _gbuffer.Upload(Ctx);
        _shadow.Render(Ctx);
        _gbuffer.Render(Ctx);
        _lighting.Render(Ctx);
        _ascii.Render(Ctx);
        uint glow = _bloom.Render(Ctx);
        _tonemap.Render(Ctx, glow);
        _debug.Render(Ctx, _ascii);
    }
}
