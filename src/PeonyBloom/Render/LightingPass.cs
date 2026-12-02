using System.Numerics;
using PeonyBloom.Config;
using PeonyBloom.Core;
using Silk.NET.OpenGL;

namespace PeonyBloom.Render;

public sealed class LightingPass(GL gl)
{
    readonly ShaderProgram _p = new(gl, "fullscreen.vert", "lighting.frag");
    readonly ShaderProgram _ssao = new(gl, "fullscreen.vert", "ssao.frag"), _blur = new(gl, "fullscreen.vert", "ssao_blur.frag");
    readonly RenderTarget _half = new(gl, false, SizedInternalFormat.R8), _ao = new(gl, false, SizedInternalFormat.R8);

    public void Render(RenderContext c)
    {
        gl.Disable(EnableCap.Blend);
        var r = c.S.Render;
        var l = r.Light;
        var unproject = new Vector2(1 / c.Cam.Proj.M11, 1 / c.Cam.Proj.M22);

        _half.Size((c.Width + 1) / 2, (c.Height + 1) / 2).Bind();
        _ssao.Use();
        _ssao.Texture("uNormal", 0, c.GBuffer.Tex[1]);
        _ssao.Set("uUnproject", unproject);
        _ssao.Set("uRadius", l.AoRadius);
        c.Fullscreen();
        _ao.Size(c.Width, c.Height).Bind();
        _blur.Use();
        _blur.Texture("uNormal", 0, c.GBuffer.Tex[1]);
        _blur.Texture("uAo", 1, _half.Tex[0]);
        _blur.Set("uUnproject", unproject);
        c.Fullscreen();
        c.AoTex = _ao.Tex[0];

        var view = c.Cam.View;
        Matrix4x4.Invert(view, out var toWorld);
        var ramp = c.S.Palette.Ramps[c.S.Palette.Active];
        c.Lit.Bind();
        _p.Use();
        _p.Texture("uAlbedo", 0, c.GBuffer.Tex[0]);
        _p.Texture("uNormal", 1, c.GBuffer.Tex[1]);
        _p.Texture("uId", 2, c.GBuffer.Tex[2]);
        _p.Texture("uSurface", 3, c.GBuffer.Tex[3]);
        _p.Texture("uAo", 4, c.AoTex);
        _p.Texture("uShadow", 5, c.ShadowMap);
        _p.Set("uUnproject", unproject);
        _p.Set("uToLight", toWorld * c.LightViewProj);
        _p.Set("uShadowOn", r.Shadow ? 1 : 0);
        _p.Set("uAoOn", r.Ao ? 1 : 0);
        _p.Set("uKeyDir", Vector3.TransformNormal(LightSettings.Direction(l.KeyDirection), view));
        _p.Set("uKey", Palette.HexToLinear(l.KeyColor) * l.Key);
        _p.Set("uFillDir", Vector3.TransformNormal(LightSettings.Direction(l.FillDirection), view));
        _p.Set("uFill", Palette.HexToLinear(l.FillColor) * l.Fill);
        _p.Set("uAmbient", l.Ambient);
        _p.Set("uTranslucency", l.Translucency);
        _p.Set("uRim", l.Rim);
        _p.Set("uEdge", l.EdgeHighlight);
        _p.Set("uEmissive", l.Emissive);
        _p.Set("uGloss", l.LeafGloss);
        _p.Set("uAoStrength", l.AoStrength);
        _p.Set("uNormalOffset", l.ShadowNormalOffset);
        _p.Set("uShadowStrength", l.ShadowStrength);
        _p.Set("uPale", Palette.HexToLinear(ramp[4]));
        _p.Set("uPalest", Palette.HexToLinear(ramp[5]));
        _p.Set("uCursorPos", Vector3.Transform(c.Frame.CursorLightPos, view));
        _p.Set("uCursorColor", c.Frame.CursorLightColor);
        _p.Set("uCursorRadius", c.Frame.CursorLightRadius);
        c.Fullscreen();
    }
}
