#version 430 core
#include "viewpos.glsl"
in vec2 vTex;
out float oAo;
uniform sampler2D uNormal, uAo;
void main() {
    ivec2 px = ivec2(gl_FragCoord.xy), size = textureSize(uNormal, 0), hs = textureSize(uAo, 0);
    vec4 n = texelFetch(uNormal, px, 0);
    oAo = 1.0;
    if (n.w <= 0.0) return;
    vec3 P = viewPos(vTex, n.w);
    vec2 sum = vec2(0);
    for (int y = -1; y <= 2; y++)
        for (int x = -1; x <= 2; x++) {
            ivec2 h = clamp(px / 2 + ivec2(x, y), ivec2(0), hs - 1), q = min(h * 2, size - 1);
            float d = texelFetch(uNormal, q, 0).w;
            if (d <= 0.0) continue;
            float off = dot(viewPos((vec2(q) + 0.5) / vec2(size), d) - P, n.xyz);
            float w = exp(-off * off * 60.0) + 1e-4;
            sum += vec2(texelFetch(uAo, h, 0).r, 1.0) * w;
        }
    oAo = sum.y > 0.0 ? sum.x / sum.y : 1.0;
}
