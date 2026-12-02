#version 430 core
#include "common.glsl"
#include "viewpos.glsl"
in vec2 vTex;
out float oAo;
uniform sampler2D uNormal;
uniform float uRadius;
const int N = 14;
void main() {
    ivec2 size = textureSize(uNormal, 0), hp = ivec2(gl_FragCoord.xy), px = min(hp * 2, size - 1);
    vec4 n = texelFetch(uNormal, px, 0);
    oAo = 1.0;
    if (n.w <= 0.0) return;
    vec3 P = viewPos((vec2(px) + 0.5) / vec2(size), n.w);
    float rpx = uRadius / (n.w * uUnproject.y) * 0.5 * float(size.y);
    float pattern = float(((hp.x ^ hp.y) & 3) * 4 + (hp.y & 3)) / 16.0;
    float r2 = uRadius * uRadius, sum = 0.0;
    for (int i = 0; i < N; i++) {
        float a = float(i) * 2.39996 + pattern * 2.0 * PI;
        ivec2 q = px + ivec2(vec2(cos(a), sin(a)) * rpx * (float(i) + 0.5 + pattern * 0.5) / float(N));
        if (any(lessThan(q, ivec2(0))) || any(greaterThanEqual(q, size))) continue;
        float d = texelFetch(uNormal, q, 0).w;
        if (d <= 0.0) continue;
        vec3 v = viewPos((vec2(q) + 0.5) / vec2(size), d) - P;
        float f = max(1.0 - dot(v, v) / r2, 0.0);
        sum += f * max(dot(v, n.xyz) - 0.02 - 0.15 * length(v), 0.0) / (dot(v, v) + 0.05);
    }
    oAo = max(0.0, 1.0 - sum * uRadius * 4.0 / float(N));
}
