using System.Numerics;
using System.Runtime.InteropServices;
using Silk.NET.OpenGL;

namespace PeonyBloom.Render;

public sealed class Hud(GL gl)
{
    readonly GlyphAtlas _atlas = new(gl);
    readonly List<GlyphQuad> _quads = [];

    public void Draw(RenderContext c, string[] lines)
    {
        _atlas.Ensure(c.S.Render.Font, 400, 9, 18);
        _quads.Clear();
        for (int row = 0; row < lines.Length; row++)
            for (int i = 0; i < lines[row].Length; i++)
                _quads.Add(new((i + 1) * 9, c.Height - (row + 1) * 18 - 9, -1, lines[row][i], new Vector4(0.95f, 0.82f, 0.87f, 0.6f)));
        c.Final.Bind();
        _atlas.Draw(c, CollectionsMarshal.AsSpan(_quads));
    }
}
