using System.Numerics;
using System.Runtime.InteropServices;
using PeonyBloom.Core;
using Silk.NET.OpenGL;

namespace PeonyBloom.Render;

public sealed class AsciiPasses(GL gl)
{
    readonly ShaderProgram _edgeProg = new(gl, "fullscreen.vert", "edges.frag");
    readonly ShaderProgram _select = new(gl, "fullscreen.vert", "ascii_select.frag");
    readonly ShaderProgram _compose = new(gl, "fullscreen.vert", "ascii_compose.frag");
    readonly GlyphAtlas _atlas = new(gl);
    readonly GlyphAtlas _letters = new(gl);
    readonly List<GlyphQuad> _quads = [];
    RenderTarget _cells = Cells(gl), _previous = Cells(gl);

    public readonly RenderTarget EdgeMap = new(gl, false, SizedInternalFormat.Rgba16f);
    public uint ShapeTex => _cells.Tex[1];

    static RenderTarget Cells(GL gl) => new(gl, false, SizedInternalFormat.Rgba16f, SizedInternalFormat.Rgba16f);

    public void Render(RenderContext c)
    {
        var r = c.S.Render;
        int cw = Math.Clamp(r.CellWidth, 3, 32), ch = Math.Clamp(r.CellHeight, 4, 32);
        int cols = (c.Width + cw - 1) / cw, rows = (c.Height + ch - 1) / ch;
        bool reset = _atlas.Ensure(r.Font, r.FontWeight, cw, ch) || cols != _cells.Width || rows != _cells.Height;
        (_cells, _previous) = (_previous, _cells);
        _cells.Size(cols, rows); _previous.Size(cols, rows);
        gl.Disable(EnableCap.Blend);
        if (reset) { _previous.Bind(); gl.ClearColor(0, 0, 0, 0); gl.Clear(ClearBufferMask.ColorBufferBit); }

        EdgeMap.Size(c.Width, c.Height).Bind();
        _edgeProg.Use();
        _edgeProg.Texture("uNormal", 0, c.GBuffer.Tex[1]);
        _edgeProg.Texture("uId", 1, c.GBuffer.Tex[2]);
        _edgeProg.Set("uDepthThreshold", r.DepthThreshold);
        _edgeProg.Set("uNormalThreshold", r.NormalThreshold);
        c.Fullscreen();

        bool edges = c.Edges && c.DebugView != "fill";
        var shapes = (Vector3[])_atlas.Shapes.Clone();
        foreach (char x in r.ExcludedGlyphs + (edges ? r.EdgeGlyphs : ""))
            if (x is > ' ' and <= '~') shapes[(x - GlyphAtlas.First) * 2] = new(1e3f);
        _cells.Bind();
        _select.Use();
        _select.Texture("uLit", 0, c.Lit.Tex[0]);
        _select.Texture("uAlbedo", 1, c.GBuffer.Tex[0]);
        _select.Texture("uNormal", 2, c.GBuffer.Tex[1]);
        _select.Texture("uId", 3, c.GBuffer.Tex[2]);
        _select.Texture("uEdges", 4, EdgeMap.Tex[0]);
        _select.Texture("uPrevious", 5, _previous.Tex[0]);
        _select.Set("uShapes", shapes);
        _select.Set("uCircles", GlyphAtlas.Circles);
        _select.Set("uCell", new Vector2(cw, ch));
        _select.Set("uDirContrast", r.DirContrast);
        _select.Set("uGlobalContrast", r.GlobalContrast);
        _select.Set("uDensityGamma", r.DensityGamma);
        _select.Set("uMinDensity", r.MinDensity);
        _select.Set("uVariety", r.GlyphVariety);
        _select.Set("uHysteresis", r.Hysteresis);
        _select.Set("uEdgeVote", edges ? r.EdgeVoteThreshold : 2f);
        _select.Set("uEdgeMaxDensity", r.EdgeMaxDensity);
        _select.Set("uEdgeBrightness", r.EdgeBrightness);
        _select.Set("uInk", r.EdgeStyle == "ink" ? r.InkStrength : 0f);
        _select.Set("uShadowLift", r.ShadowLift);
        _select.Set("uSaturation", r.GlyphSaturation);
        c.Fullscreen();

        c.Composed.Bind();
        _compose.Use();
        _compose.Texture("uCells", 0, _cells.Tex[0]);
        _compose.Texture("uAtlas", 1, _atlas.Texture);
        _compose.Texture("uId", 2, c.GBuffer.Tex[2]);
        _compose.Texture("uLit", 3, c.Lit.Tex[0]);
        _compose.Set("uCell", new Vector2(cw, ch));
        _compose.Set("uSize", new Vector2(c.Width, c.Height));
        _compose.Set("uBacking", r.CellBacking);
        _compose.Set("uBrightness", r.GlyphBrightness);
        _compose.Set("uHaze", Palette.HexToLinear(c.S.Palette.Haze) * r.Haze);
        _compose.Set("uEdgesOnly", c.DebugView == "edges" ? 1 : 0);
        c.Fullscreen();
        if (c.DebugView == "edges") return;

        Text(c);
        _quads.Clear();
        var viewProj = c.Cam.View * c.Cam.Proj;
        foreach (var m in c.Frame.Motes)
        {
            var p = Vector4.Transform(new Vector4(m.Position, 1), viewProj);
            if (p.W <= 0) continue;
            float x = (p.X / p.W * 0.5f + 0.5f) * c.Width, y = (p.Y / p.W * 0.5f + 0.5f) * c.Height;
            _quads.Add(new(MathF.Floor(x / cw) * cw, MathF.Floor(y / ch) * ch, p.W, m.Glyph, new(m.Color * m.Brightness, 0)));
        }
        _atlas.Draw(c, CollectionsMarshal.AsSpan(_quads));
    }

    void Text(RenderContext c)
    {
        _letters.Ensure(c.S.Render.Font, 700, 36, 66);
        int index = 0;
        var color = new Vector4(Palette.HexToLinear(c.S.Palette.Ramps[c.S.Palette.Active][^1]) * 1.3f, 1);
        foreach (var list in c.Frame.Parts)
            foreach (var p in list)
            {
                int part = index++;
                if (p.TextSlot < 0 || p.TextSlot >= c.Frame.Phrases.Length || p.TextAlpha <= 0) continue;
                _quads.Clear();
                foreach (char x in c.Frame.Phrases[p.TextSlot]) _quads.Add(new(0, 0, 0, x, color));
                _letters.Draw(c, CollectionsMarshal.AsSpan(_quads), part);
            }
    }
}
