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

const int STEPS = 64;
float trace(Part p, bool across, out vec2 at[STEPS], out bool seen[STEPS], out vec2 run) {
    uint id = packId(p).x;
    float total = 0.0;
    vec2 first = vec2(-1);
    for (int i = 0; i < STEPS; i++) {
        float t = float(i) / float(STEPS - 1);
        vec4 c = uViewProj * vec4(surfacePoint(p, across ? 0.6 : t, across ? t * 1.8 - 0.9 : 0.0), 1);
        at[i] = (c.xy / c.w * 0.5 + 0.5) * uSize / uCell;
        ivec2 q = ivec2(floor(at[i] * uCell));
        seen[i] = all(greaterThanEqual(q, ivec2(0))) && all(lessThan(q, ivec2(uSize))) && texelFetch(uId, q, 0).x == id;
        if (!seen[i]) continue;
        if (first.x < 0.0) first = at[i];
        run = at[i] - first;
        if (i > 0 && seen[i-1]) { vec2 d = abs(at[i] - at[i-1]); total += max(d.x, d.y); }
    }
    return total;
}

vec2 walk(vec2 at[STEPS], bool seen[STEPS], float cells) {
    float sum = 0.0; int last = 0;
    for (int i = 1; i < STEPS; i++) {
        if (!seen[i] || !seen[i-1]) continue;
        vec2 d = abs(at[i] - at[i-1]);
        float l = max(d.x, d.y);
        if (cells <= sum + l) return mix(at[i-1], at[i], (cells - sum) / max(l, 1e-4));
        sum += l; last = i;
    }
    return at[last];
}

bool alongPetal(int k, out vec2 px) {
    Part p = parts[uPart];
    vec2 at[STEPS], run = vec2(0); bool seen[STEPS];
    float need = float(uCount), total = trace(p, false, at, seen, run);
    if (total < need) total = trace(p, true, at, seen, run);
    if (total < need || hash12(vec2(k, p.seed)) >= p.textAlpha) return false;
    bool flat_ = abs(run.x) > abs(run.y);
    if (flat_ ? run.x < 0.0 : run.y > 0.0) k = uCount - 1 - k;
    vec2 q = walk(at, seen, 0.5 * (total - need + 1.0) + float(k));
    if (flat_) {
        float row = floor(walk(at, seen, 0.5 * total).y) + 0.5, d = q.y - row;
        q.y = row + sign(d) * max(abs(d) - 0.8, 0.0);
    }
    px = floor(q) * uCell;
    return true;
}

void main() {
    Quad q = quads[gl_InstanceID];
    vec2 px = vec2(q.x, q.y);
    bool show;
    if (uPart >= 0) show = alongPetal(gl_InstanceID, px);
    else {
        float wall = texelFetch(uNormal, clamp(ivec2(px + 0.5 * uCell), ivec2(0), ivec2(uSize) - 1), 0).w;
        show = wall == 0.0 || q.depth < wall;
    }
    vLocal = vec2(gl_VertexID & 1, gl_VertexID >> 1) * uCell;
    vGlyph = int(q.glyph);
    vColor = q.color;
    gl_Position = show && vGlyph >= 32 && vGlyph < 127 ? vec4((px + vLocal) / uSize * 2.0 - 1.0, 0, 1) : vec4(0, 0, 2, 1);
}
