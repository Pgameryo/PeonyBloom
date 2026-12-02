using Silk.NET.OpenGL;
using SkiaSharp;

namespace PeonyBloom.Render;

public static unsafe class Capture
{
    public static byte[] Pixels(RenderContext c)
    {
        int row = c.Width * 4;
        var up = new byte[row * c.Height];
        c.Gl.BindFramebuffer(FramebufferTarget.Framebuffer, c.Final.Fbo);
        c.Gl.PixelStore(PixelStoreParameter.PackAlignment, 1);
        fixed (byte* p = up) c.Gl.ReadPixels(0, 0, (uint)c.Width, (uint)c.Height, PixelFormat.Rgba, PixelType.UnsignedByte, p);
        var down = new byte[up.Length];
        for (int y = 0; y < c.Height; y++) System.Buffer.BlockCopy(up, (c.Height - 1 - y) * row, down, y * row, row);
        return down;
    }

    public static void Png(RenderContext c, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        using var img = SKImage.FromPixelCopy(new SKImageInfo(c.Width, c.Height, SKColorType.Rgba8888, SKAlphaType.Opaque), Pixels(c));
        using var data = img.Encode(SKEncodedImageFormat.Png, 100);
        using var f = File.Create(path);
        data.SaveTo(f);
    }
}
