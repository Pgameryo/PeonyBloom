using Silk.NET.OpenGL;

namespace PeonyBloom.Render;

public sealed class DebugViews(GL gl)
{
    public static readonly string[] Names = ["lit", "albedo", "normals", "depth", "ids", "ao", "shadow", "edgemask", "edgedirs", "shape", "fill", "edges", "final"];
    readonly ShaderProgram _p = new(gl, "fullscreen.vert", "debug.frag");
    readonly uint _plain = gl.GenSampler();

    public void Render(RenderContext c, AsciiPasses ascii)
    {
        int mode = Array.IndexOf(Names, c.DebugView);
        if (mode < 0 || c.DebugView is "fill" or "edges" or "final") return;
        c.Final.Bind();
        _p.Use();
        _p.Set("uMode", mode);
        _p.Texture("uAlbedo", 0, c.GBuffer.Tex[0]);
        _p.Texture("uNormal", 1, c.GBuffer.Tex[1]);
        _p.Texture("uId", 2, c.GBuffer.Tex[2]);
        _p.Texture("uLit", 3, c.Lit.Tex[0]);
        _p.Texture("uAo", 4, c.AoTex);
        _p.Texture("uShadow", 5, c.ShadowMap);
        _p.Texture("uEdges", 6, ascii.EdgeMap.Tex[0]);
        _p.Texture("uShape", 7, ascii.ShapeTex);
        gl.SamplerParameter(_plain, SamplerParameterI.MinFilter, (int)GLEnum.Nearest);
        gl.BindSampler(5, _plain);
        c.Fullscreen();
        gl.BindSampler(5, 0);
    }
}
