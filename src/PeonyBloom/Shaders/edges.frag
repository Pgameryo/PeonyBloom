#version 430 core
#include "common.glsl"
out vec4 oEdge;
uniform sampler2D uNormal;
uniform usampler2D uId;
uniform float uDepthThreshold, uNormalThreshold;

void main() {
    ivec2 px = ivec2(gl_FragCoord.xy), last = textureSize(uId, 0) - 1;
    uint id = texelFetch(uId, px, 0).x;
    oEdge = vec4(0);
    if (id == 0u) return;
    vec4 n = texelFetch(uNormal, px, 0);
    vec2 grad = vec2(0);
    bool edge = false;
    for (int y = -1; y <= 1; y++)
        for (int x = -1; x <= 1; x++) {
            if (x == 0 && y == 0) continue;
            ivec2 q = clamp(px + ivec2(x, y), ivec2(0), last);
            uint idq = texelFetch(uId, q, 0).x;
            vec4 m = texelFetch(uNormal, q, 0);
            float dz = idq == 0u ? 1e3 : m.w - n.w;
            ivec2 r = clamp(px - ivec2(x, y), ivec2(0), last);
            float back = texelFetch(uNormal, r, 0).w - n.w;
            bool split = idq != id || (texelFetch(uId, r, 0).x == id && abs(dz) > abs(back) && abs(dz + back) > uDepthThreshold * n.w);
            float alike = split ? 0.0 : max(dot(n.xyz, m.xyz), 0.0);
            grad += vec2(x, y) * (x == 0 || y == 0 ? 2.0 : 1.0) * alike;
            if (x != 0 && y != 0) continue;
            bool front = abs(dz) > 0.001 * n.w ? dz > 0.0 : idq != id ? id > idq : x + y > 0;
            edge = edge || (front && alike < 1.0 - uNormalThreshold);
        }
    float len = length(grad);
    if (!edge || len < 1e-4) return;
    vec2 t = vec2(-grad.y, grad.x) / len;
    oEdge = vec4(t.x*t.x - t.y*t.y, 2.0*t.x*t.y, 1, 0);
}
