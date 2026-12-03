#version 430 core
#include "common.glsl"
layout(location = 0) out vec4 oCell;
layout(location = 1) out vec4 oShape;
uniform sampler2D uLit, uAlbedo, uNormal, uEdges, uPrevious;
uniform usampler2D uId;
uniform vec3 uShapes[190], uCircles[6];
uniform vec2 uCell;
uniform float uDirContrast, uGlobalContrast, uDensityGamma, uMinDensity, uVariety, uHysteresis;
uniform float uEdgeVote, uEdgeMaxDensity, uEdgeBrightness, uInk, uSaturation, uShadowLift;

const int NX = 4, NY = 6, N = NX * NY;
const vec2 DISK[8] = vec2[](vec2(0.25, 0), vec2(-0.32, 0.29), vec2(0.05, -0.56), vec2(0.40, 0.53),
                            vec2(-0.74, -0.13), vec2(0.70, -0.45), vec2(-0.23, 0.87), vec2(-0.43, -0.86));
const vec2 OUTER[10] = vec2[](vec2(0.25, 1.15), vec2(0.75, 1.15), vec2(-0.25, 0.8), vec2(1.25, 0.86), vec2(-0.25, 0.47),
                              vec2(1.25, 0.53), vec2(-0.25, 0.14), vec2(1.25, 0.2), vec2(0.25, -0.15), vec2(0.75, -0.15));
const ivec4 LINKS[6] = ivec4[](ivec4(0,1,2,4), ivec4(0,1,3,5), ivec4(2,4,6,6), ivec4(3,5,7,7), ivec4(4,6,8,9), ivec4(5,7,8,9));

ivec2 texel(vec2 p) { return clamp(ivec2(p), ivec2(0), textureSize(uId, 0) - 1); }
uint idAt(vec2 p) { return texelFetch(uId, texel(p), 0).x; }
float tone(vec3 c) {
    float v = max(c.r, max(c.g, c.b));
    return v <= 0.0 ? 0.0 : mix(uMinDensity, 1.0, pow(min(v, 1.0), uDensityGamma));
}
float density(vec2 p) {
    vec2 t = p / vec2(textureSize(uLit, 0));
    return tone(0.85 * textureLod(uLit, t, 0.0).rgb + 0.15 * textureLod(uAlbedo, t, 0.0).rgb);
}
float circle(vec2 centre, float r, uint owner, float rest) {
    float s = 0.0;
    for (int i = 0; i < 8; i++) {
        vec2 p = centre + DISK[i] * r;
        s += density(p) * (owner == 0u || idAt(p) == owner ? 1.0 : rest);
    }
    return s / 8.0;
}

void main() {
    ivec2 cell = ivec2(gl_FragCoord.xy);
    vec2 origin = vec2(cell) * uCell;
    oCell = oShape = vec4(0);

    uint ids[N]; vec2 at[N];
    for (int i = 0; i < N; i++) {
        at[i] = origin + (vec2(i % NX, i / NX) + 0.5) / vec2(NX, NY) * uCell;
        ids[i] = idAt(at[i]);
    }
    uint owner = 0u; int best = 0;
    for (int i = 0; i < N; i++) {
        if (ids[i] == 0u || ids[i] == owner) continue;
        int n = 0;
        for (int j = 0; j < N; j++) n += int(ids[j] == ids[i]);
        if (n > best) { best = n; owner = ids[i]; }
    }
    if (owner == 0u) return;

    vec3 color = vec3(0); float depth = 0.0; uint part = 0u;
    for (int i = 0; i < N; i++) if (ids[i] == owner) {
        part = texelFetch(uId, texel(at[i]), 0).y;
        color += texelFetch(uLit, texel(at[i]), 0).rgb;
        depth += texelFetch(uNormal, texel(at[i]), 0).w;
    }
    color /= float(best); depth /= float(best);

    vec2 dir = vec2(0); vec3 rim = vec3(0); float low = 0.0; int n = 0; uint xs = 0u, ys = 0u;
    ivec2 size = ivec2(uCell), o = ivec2(origin);
    for (int y = 0; y < size.y; y++)
        for (int x = 0; x < size.x; x++) {
            ivec2 p = texel(vec2(o + ivec2(x, y)));
            vec4 e = texelFetch(uEdges, p, 0);
            if (e.z == 0.0) continue;
            n++; dir += e.xy; low += float(y); xs |= 1u << x; ys |= 1u << y;
            rim += texelFetch(uLit, p, 0).rgb;
        }
    int was = int(texelFetch(uPrevious, cell, 0).a + 0.5);
    float vote = max(float(bitCount(xs)) / uCell.x, float(bitCount(ys)) / uCell.y);
    bool edge = n > 0 && vote > uEdgeVote * (was > 128 ? 0.8 : 1.0) && length(dir) > 0.5 * float(n);
    bool frill = (part & 15u) <= uint(T_PETALOID) && (part >> 4 & 15u) >= 3u;
    if (frill) {
        edge = false;
        if (n > 0 && uEdgeVote <= 1.0) color = mix(color, max(color, rim / float(n)) * uEdgeBrightness, smoothstep(0.2, 0.9, vote));
    }
    if (edge) {
        float around = 0.0;
        for (int y = -size.y; y < 2 * size.y; y++)
            for (int x = -size.x; x < 2 * size.x; x++) around += texelFetch(uEdges, texel(vec2(o + ivec2(x, y))), 0).z;
        edge = around / (9.0 * uCell.x * uCell.y) < uEdgeMaxDensity * (was > 128 ? 1.15 : 1.0);
    }

    if (uInk > 0.0 && !edge) {
        float behind = 0.0;
        for (int i = 0; i < 8; i++) {
            float a = float(i) * PI / 4.0;
            vec2 p = origin + uCell * 0.5 + vec2(cos(a), sin(a)) * uCell.y * 0.8;
            uint id = idAt(p);
            if (id != 0u && id != owner) behind += smoothstep(0.1, 0.6, depth - texelFetch(uNormal, texel(p), 0).w);
        }
        color *= 1.0 - uInk * saturate(behind / 3.0);
    }

    float outer[10], v[6]; float top = 0.0;
    float r = uCircles[0].z * uCell.y;
    float rest = best * 3 < N * 2 ? 0.6 : 0.0;
    for (int i = 0; i < 10; i++) outer[i] = circle(origin + OUTER[i] * uCell, r, 0u, 1.0);
    for (int i = 0; i < 6; i++) {
        v[i] = circle(origin + vec2(uCircles[i].x, 1.0 - uCircles[i].y) * uCell, r, owner, rest);
        ivec4 l = LINKS[i];
        float m = max(max(max(outer[l.x], outer[l.y]), max(outer[l.z], outer[l.w])), max(v[i], 1e-4));
        v[i] = pow(v[i] / m, uDirContrast) * m;
        top = max(top, v[i]);
    }
    for (int i = 0; i < 6; i++) v[i] = top > 0.0 ? pow(v[i] / top, uGlobalContrast) * top * (1.0 + uVariety * (hash12(vec2(cell) + 31.7 * float(i)) * 2.0 - 1.0)) : 0.0;
    if (frill) for (int i = 0; i < 6; i++) v[i] = tone(color);
    vec3 a = vec3(v[0], v[1], v[2]), b = vec3(v[3], v[4], v[5]);
    oShape = vec4(a, 1);

    int glyph = 32; float d = 1e9, dWas = 1e9;
    for (int i = 0; i < 95; i++) {
        vec3 x = uShapes[2*i] - a, y = uShapes[2*i + 1] - b;
        float di = dot(x, x) + dot(y, y);
        if (di < d) { d = di; glyph = i + 32; }
        if (i + 32 == was) dWas = di;
    }
    if (d > uHysteresis * dWas) glyph = was;

    if (edge) {
        color = max(color, rim / float(n)) * uEdgeBrightness;
        float angle = atan(dir.y, dir.x) * 0.5;
        float steep = abs(angle) * 180.0 / PI;
        glyph = steep > 72.0 ? 124 : steep > 25.0 ? (angle > 0.0 ? 47 : 92) : low / float(n) < 0.25 * uCell.y ? 95 : 45;
        glyph += 128;
    }
    float l = luminance(color);
    color = mix(vec3(l), color, uSaturation) * max(pow(max(l, 1e-3), -uShadowLift), 1.0);
    oCell = vec4(max(color, 0.0), float(glyph));
}
