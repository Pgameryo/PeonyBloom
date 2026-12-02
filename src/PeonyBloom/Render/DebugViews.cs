using Silk.NET.OpenGL;

namespace PeonyBloom.Render;

public sealed class DebugViews(GL gl)
{
    public static readonly string[] Names = ["lit", "albedo", "normals", "depth", "ids", "final"];
    readonly ShaderProgram _p = new(gl, "fullscreen.vert", "debug.frag");
    public void Render(RenderContext c, AsciiPasses ascii)
    {
        int mode = Array.IndexOf(Names, c.DebugView);
        if (mode < 0 || c.DebugView == "final") return;
        c.Final.Bind();
        _p.Use();
        _p.Set("uMode", mode);
        _p.Texture("uAlbedo", 0, c.GBuffer.Tex[0]);
        _p.Texture("uNormal", 1, c.GBuffer.Tex[1]);
        _p.Texture("uId", 2, c.GBuffer.Tex[2]);
        _p.Texture("uSurface", 3, c.GBuffer.Tex[3]);
        _p.Texture("uLit", 4, c.Lit.Tex[0]);
        c.Fullscreen();
    }
}
