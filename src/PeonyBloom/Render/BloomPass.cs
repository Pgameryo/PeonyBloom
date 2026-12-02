using Silk.NET.OpenGL;

namespace PeonyBloom.Render;

public sealed class BloomPass(GL gl)
{
    readonly ShaderProgram _down = new(gl, "fullscreen.vert", "bloom_down.frag"), _up = new(gl, "fullscreen.vert", "bloom_up.frag");
    readonly List<RenderTarget> _levels = [];

    public uint Render(RenderContext c)
    {
        var s = c.S.Render.Bloom;
        if (!c.Glow || s.Intensity <= 0) return 0;
        int n = Math.Clamp(s.Levels, 1, 8);
        while (_levels.Count < n) _levels.Add(new(gl, false, SizedInternalFormat.Rgba16f));

        gl.Disable(EnableCap.Blend);
        _down.Use();
        uint src = c.Composed.Tex[0];
        for (int i = 0; i < n; i++)
        {
            _levels[i].Size(Math.Max(1, c.Width >> i + 1), Math.Max(1, c.Height >> i + 1)).Bind();
            _down.Texture("uSource", 0, src);
            _down.Set("uThreshold", i == 0 ? s.Threshold : 0f);
            c.Fullscreen();
            src = _levels[i].Tex[0];
        }

        gl.Enable(EnableCap.Blend);
        gl.BlendFunc(BlendingFactor.One, BlendingFactor.One);
        _up.Use();
        _up.Set("uSpread", s.Spread);
        for (int i = n - 1; i > 0; i--)
        {
            _levels[i - 1].Bind();
            _up.Texture("uSource", 0, _levels[i].Tex[0]);
            c.Fullscreen();
        }
        gl.Disable(EnableCap.Blend);
        return _levels[0].Tex[0];
    }
}
