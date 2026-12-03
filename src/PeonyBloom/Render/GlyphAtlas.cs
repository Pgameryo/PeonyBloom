using System.Numerics;
using System.Runtime.InteropServices;
using PeonyBloom.Config;
using Silk.NET.OpenGL;
using SkiaSharp;

namespace PeonyBloom.Render;

public record struct GlyphQuad(float X, float Y, float Depth, float Glyph, Vector4 Color);

public sealed unsafe class GlyphAtlas(GL gl)
{
    public const int First = 32, Count = 95;
    const int MeasureScale = 8;

    public static readonly Vector3[] Circles = [.. Enumerable.Range(0, 6).Select(i =>
        new Vector3(i % 2 == 0 ? 0.26f : 0.74f, (i / 2 * 2 + 1) / 6f + (i % 2 == 0 ? 0.035f : -0.035f), 0.185f))];

    public uint Texture { get; private set; }
    public int CellW { get; private set; }
    public int CellH { get; private set; }
    public Vector3[] Shapes { get; private set; } = [];
    (string, int, int, int) _key;

    readonly ShaderProgram _quads = new(gl, "ascii_glyph.vert", "ascii_glyph.frag");
    readonly uint _vao = gl.GenVertexArray(), _buffer = gl.GenBuffer();

    public bool Ensure(string family, int weight, int cellW, int cellH)
    {
        if (_key == (family, weight, cellW, cellH)) return false;
        _key = (family, weight, cellW, cellH);
        (CellW, CellH) = (cellW, cellH);
        using var face = Resolve(family, weight);
        Shapes = MemoryMarshal.Cast<float, Vector3>(LoadShapes(face, cellW, cellH)).ToArray();

        gl.DeleteTexture(Texture);
        Texture = gl.GenTexture();
        gl.BindTexture(TextureTarget.Texture2D, Texture);
        gl.PixelStore(PixelStoreParameter.UnpackAlignment, 1);
        fixed (byte* p = Rasterize(face, cellW, cellH))
            gl.TexImage2D(TextureTarget.Texture2D, 0, InternalFormat.R8, (uint)(cellW * Count), (uint)cellH, 0, PixelFormat.Red, PixelType.UnsignedByte, p);
        gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)GLEnum.Linear);
        gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)GLEnum.Linear);
        return true;
    }

    public static SKTypeface Resolve(string family, int weight)
    {
        var dir = Path.Combine(Settings.ContentRoot, "Assets", "Fonts");
        if (Directory.Exists(dir) && Directory.GetFiles(dir, "*.ttf").Order().FirstOrDefault() is { } file && SKTypeface.FromFile(file) is { } bundled)
            return bundled;
        static string Key(string s) => s.Replace(" ", "").ToUpperInvariant();
        var match = SKFontManager.Default.FontFamilies.Where(f => Key(f).StartsWith(Key(family))).OrderBy(f => f.Length).ThenBy(f => f).FirstOrDefault();
        return SKTypeface.FromFamilyName(match ?? "Consolas", weight, (int)SKFontStyleWidth.Normal, SKFontStyleSlant.Upright);
    }

    public static byte[] Rasterize(SKTypeface face, int cellW, int cellH)
    {
        using var font = new SKFont(face, 100) { Edging = SKFontEdging.Antialias, Hinting = SKFontHinting.None, Subpixel = true };
        font.Size = Math.Min(100 * cellW / font.MeasureText("M"), cellH);
        float baseline = (cellH + font.Metrics.CapHeight - 0.2f * font.Size) / 2;
        using var surface = SKSurface.Create(new SKImageInfo(cellW * Count, cellH, SKColorType.Rgba8888, SKAlphaType.Premul));
        using var paint = new SKPaint { Color = SKColors.White, IsAntialias = true };
        surface.Canvas.Clear(SKColors.Transparent);
        for (int i = 0; i < Count; i++)
        {
            surface.Canvas.Save();
            surface.Canvas.ClipRect(SKRect.Create(i * cellW, 0, cellW, cellH));
            surface.Canvas.DrawText(((char)(First + i)).ToString(), (i + 0.5f) * cellW, baseline, SKTextAlign.Center, font, paint);
            surface.Canvas.Restore();
        }
        using var pixels = surface.PeekPixels();
        var px = pixels.GetPixelSpan();
        var a = new byte[cellW * Count * cellH];
        for (int i = 0; i < a.Length; i++) a[i] = px[i * 4 + 3];
        return a;
    }

    public static float[] ShapeVectors(ReadOnlySpan<byte> strip, int cellW, int cellH)
    {
        var v = new float[Count * 6];
        for (int d = 0; d < 6; d++)
        {
            var (cx, cy, r) = (Circles[d].X * cellW, Circles[d].Y * cellH, Circles[d].Z * cellH);
            float max = 0;
            for (int g = 0; g < Count; g++)
            {
                float sum = 0; int n = 0;
                for (int y = 0; y < cellH; y++)
                    for (int x = 0; x < cellW; x++)
                        if (Vector2.DistanceSquared(new(x + 0.5f, y + 0.5f), new(cx, cy)) <= r * r) { sum += strip[y * cellW * Count + g * cellW + x]; n++; }
                max = Math.Max(max, v[g * 6 + d] = sum / Math.Max(n, 1));
            }
            if (max > 0) for (int g = 0; g < Count; g++) v[g * 6 + d] /= max;
        }
        return v;
    }

    // slow, so cached on disk
    static float[] LoadShapes(SKTypeface face, int cellW, int cellH)
    {
        var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PeonyBloom",
            $"glyphcache-{string.Concat(face.FamilyName.Split(Path.GetInvalidFileNameChars()))}-{face.FontWeight}-{cellW}x{cellH}.bin");
        try
        {
            if (File.Exists(path) && File.ReadAllBytes(path) is var b && b.Length == Count * 6 * sizeof(float))
                return MemoryMarshal.Cast<byte, float>(b).ToArray();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        var v = ShapeVectors(Rasterize(face, cellW * MeasureScale, cellH * MeasureScale), cellW * MeasureScale, cellH * MeasureScale);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, MemoryMarshal.AsBytes(v.AsSpan()).ToArray());
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        return v;
    }

    public void Draw(RenderContext c, ReadOnlySpan<GlyphQuad> quads, int part = -1)
    {
        if (quads.IsEmpty) return;
        gl.BindBuffer(BufferTargetARB.ShaderStorageBuffer, _buffer);
        gl.BufferData(BufferTargetARB.ShaderStorageBuffer, quads, BufferUsageARB.StreamDraw);
        gl.BindBufferBase(BufferTargetARB.ShaderStorageBuffer, 7, _buffer);
        _quads.Use();
        _quads.Texture("uAtlas", 0, Texture);
        _quads.Texture("uId", 1, c.GBuffer.Tex[2]);
        _quads.Texture("uNormal", 2, c.GBuffer.Tex[1]);
        _quads.Set("uViewProj", c.Cam.View * c.Cam.Proj);
        _quads.Set("uSize", new Vector2(c.Width, c.Height));
        _quads.Set("uCell", new Vector2(CellW, CellH));
        _quads.Set("uTime", c.Time);
        _quads.Set("uPart", part);
        _quads.Set("uCount", quads.Length);
        gl.Disable(EnableCap.DepthTest);
        gl.Enable(EnableCap.Blend);
        gl.BlendFunc(BlendingFactor.One, BlendingFactor.OneMinusSrcAlpha);
        gl.BindVertexArray(_vao);
        gl.DrawArraysInstanced(PrimitiveType.TriangleStrip, 0, 4, (uint)quads.Length);
        gl.Disable(EnableCap.Blend);
    }
}
