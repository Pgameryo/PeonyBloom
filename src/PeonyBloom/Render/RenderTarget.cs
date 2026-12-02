using Silk.NET.OpenGL;

namespace PeonyBloom.Render;

public sealed class RenderTarget(GL gl, bool depth, params SizedInternalFormat[] formats) : IDisposable
{
    public uint Fbo { get; private set; }
    public uint[] Tex { get; } = new uint[formats.Length];
    public uint Depth { get; private set; }
    public int Width { get; private set; }
    public int Height { get; private set; }

    public RenderTarget Size(int w, int h)
    {
        if (w == Width && h == Height) return this;
        Dispose();
        (Width, Height) = (w, h);
        Fbo = gl.GenFramebuffer();
        gl.BindFramebuffer(FramebufferTarget.Framebuffer, Fbo);
        for (int i = 0; i < formats.Length; i++)
        {
            bool integer = formats[i].ToString().EndsWith("ui", StringComparison.OrdinalIgnoreCase);
            Tex[i] = Create(formats[i], integer ? GLEnum.Nearest : GLEnum.Linear);
            gl.FramebufferTexture2D(FramebufferTarget.Framebuffer, FramebufferAttachment.ColorAttachment0 + i, TextureTarget.Texture2D, Tex[i], 0);
        }
        if (depth)
        {
            Depth = Create(SizedInternalFormat.DepthComponent32f, GLEnum.Nearest);
            gl.FramebufferTexture2D(FramebufferTarget.Framebuffer, FramebufferAttachment.DepthAttachment, TextureTarget.Texture2D, Depth, 0);
        }
        gl.DrawBuffers((uint)formats.Length, [.. Enumerable.Range(0, formats.Length).Select(i => GLEnum.ColorAttachment0 + i)]);
        var status = gl.CheckFramebufferStatus(FramebufferTarget.Framebuffer);
        if (status != GLEnum.FramebufferComplete) throw new InvalidOperationException($"framebuffer {status}");
        return this;
    }

    uint Create(SizedInternalFormat f, GLEnum filter)
    {
        uint t = gl.GenTexture();
        gl.BindTexture(TextureTarget.Texture2D, t);
        gl.TexStorage2D(TextureTarget.Texture2D, 1, f, (uint)Width, (uint)Height);
        gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)filter);
        gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)filter);
        gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)GLEnum.ClampToEdge);
        gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)GLEnum.ClampToEdge);
        return t;
    }

    public void Bind()
    {
        gl.BindFramebuffer(FramebufferTarget.Framebuffer, Fbo);
        gl.Viewport(0, 0, (uint)Width, (uint)Height);
    }

    public void Dispose()
    {
        if (Fbo == 0) return;
        gl.DeleteFramebuffer(Fbo);
        foreach (uint t in Tex) gl.DeleteTexture(t);
        if (Depth != 0) gl.DeleteTexture(Depth);
        Fbo = Depth = 0; Width = Height = 0;
    }
}
