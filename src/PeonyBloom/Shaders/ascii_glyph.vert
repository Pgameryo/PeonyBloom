#version 430 core
#include "common.glsl"
#include "petal_surface.glsl"
struct Quad { float x, y, depth, glyph; vec4 color; };
layout(std430, binding = 7) readonly buffer Quads { Quad quads[]; };
uniform usampler2D uId;
uniform sampler2D uNormal;
uniform mat4 uViewProj;
uniform vec2 uSize, uCell;
uniform int uPart, uCount;
out vec2 vLocal;
flat out int vGlyph;
flat out vec4 vColor;

vec4 onPetal(Part p, float s, float h) {
    float u = h / (p.L * p.scale);
    float x = clamp(s / (p.W * p.scale * mix(0.3, 1.0, sin(min(u, 1.0) * PI * 0.5))), -0.97, 0.97);
    u = min(u / (1.0 - 0.46 * (1.0 - sqrt(1.0 - x * x))), 0.97);
    return uViewProj * vec4(surfacePoint(p, u, asin(x) / (PI * 0.5)), 1);
}

vec4 letter(int k, vec2 corner) {
    Part p = parts[uPart];
    float len = p.L * p.scale, width = min(0.16 * len, 1.2 * p.W * p.scale / float(uCount)), height = width * uCell.y / uCell.x;
    float mid = 0.72 * len;
    vec4 c = onPetal(p, 0.0, mid), r = onPetal(p, 0.3, mid), t = onPetal(p, 0.0, mid + 0.3);
    float right = sign(r.x / r.w - c.x / c.w), up = sign(t.y / t.w - c.y / c.w);
    return onPetal(p, (float(k) + corner.x - 0.5 * float(uCount)) * width * right, mid + (corner.y - 0.5) * height * up);
}

void main() {
    Quad q = quads[gl_InstanceID];
    vec2 px = vec2(q.x, q.y);
    bool show;
    if (uPart >= 0) show = hash12(vec2(gl_InstanceID, parts[uPart].seed)) < parts[uPart].textAlpha;
    else {
        float wall = texelFetch(uNormal, clamp(ivec2(px + 0.5 * uCell), ivec2(0), ivec2(uSize) - 1), 0).w;
        show = wall == 0.0 || q.depth < wall;
    }
    vLocal = vec2(gl_VertexID & 1, gl_VertexID >> 1) * uCell;
    vGlyph = int(q.glyph);
    vColor = q.color;
    vec2 corner = vec2(gl_VertexID & 1, gl_VertexID >> 1);
    gl_Position = !show || vGlyph < 32 || vGlyph >= 127 ? vec4(0, 0, 2, 1)
        : uPart >= 0 ? letter(gl_InstanceID, corner) : vec4((px + vLocal) / uSize * 2.0 - 1.0, 0, 1);
}
