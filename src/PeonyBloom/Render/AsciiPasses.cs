using Silk.NET.OpenGL;

namespace PeonyBloom.Render;

public sealed class AsciiPasses(GL gl)
{
    public void Render(RenderContext c) =>
        gl.CopyImageSubData(c.Lit.Tex[0], CopyImageSubDataTarget.Texture2D, 0, 0, 0, 0,
            c.Composed.Tex[0], CopyImageSubDataTarget.Texture2D, 0, 0, 0, 0, (uint)c.Width, (uint)c.Height, 1);
}
