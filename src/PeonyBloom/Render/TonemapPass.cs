using PeonyBloom.Core;
using Silk.NET.OpenGL;

namespace PeonyBloom.Render;

public sealed class TonemapPass(GL gl)
{
    readonly ShaderProgram _p = new(gl, "fullscreen.vert", "tonemap.frag");
    public void Render(RenderContext c, uint glow)
    {
        var r = c.S.Render;
        c.Final.Bind();
        _p.Use();
        _p.Texture("uSource", 0, c.Composed.Tex[0]);
        _p.Texture("uGlow", 1, glow);
        _p.Texture("uLit", 2, c.Lit.Tex[0]);
        _p.Set("uGlowIntensity", glow == 0 ? 0 : r.Bloom.Intensity);
        _p.Set("uExposure", r.Exposure);
        _p.Set("uVignette", r.Vignette);
        _p.Set("uGrain", r.Grain);
        _p.Set("uHaze", Palette.HexToLinear(c.S.Palette.Haze));
        _p.Set("uTime", c.Time);
        c.Fullscreen();
    }
}
