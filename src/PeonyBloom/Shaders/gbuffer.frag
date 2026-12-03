#version 430 core
#include "common.glsl"
layout(std430, binding = 0) readonly buffer Parts { Part parts[]; };
in vec2 vUV;
in vec3 vPosView, vNormalView;
flat in int vPart;
layout(location = 0) out vec4 oAlbedo;
layout(location = 1) out vec4 oNormal;
layout(location = 2) out uvec2 oId;
layout(location = 3) out vec4 oSurface;
uniform vec3 uPetalRamp[6], uStamenRamp[3], uLeafRamp[3], uStemRamp[2];

vec3 petalRamp(float t) {
    float x = saturate(t) * 5.0; int i = min(int(x), 4);
    return mix(uPetalRamp[i], uPetalRamp[i + 1], x - float(i));
}
vec3 ramp3(vec3 r[3], float t) { return t < 0.5 ? mix(r[0], r[1], t * 2.0) : mix(r[1], r[2], t * 2.0 - 1.0); }

void main() {
    Part p = parts[vPart];
    if (p.fade < 1.0 && hash12(gl_FragCoord.xy) > p.fade) discard;
    float u = vUV.x, v = vUV.y;
    if (p.type < T_STAMEN) v = sin(v * PI * 0.5);
    vec3 n = normalize(vNormalView);
    bool inner = dot(n, vPosView) <= 0.0;
    if (!inner) n = -n;
    float edge = max(smoothstep(0.86, 1.0, abs(v)) * smoothstep(0.2, 0.6, u), smoothstep(0.92, 1.0, u));
    vec3 lab;
    if (p.type == T_STAMEN) lab = ramp3(uStamenRamp, u);
    else if (p.type == T_LEAF || p.type == T_SEPAL) {
        float rib = 1.0 - smoothstep(0.02, 0.07, abs(v)), vein = smoothstep(0.75, 1.0, sin((u - abs(v) * 0.3) * 50.0)) * 0.5;
        lab = ramp3(uLeafRamp, saturate(0.3 + 0.15 * u + 0.35 * max(rib, vein * (1.0 - abs(v))) + 0.25 * edge + (inner ? 0.0 : 0.12) + p.colorJitter));
    }
    else if (p.type == T_STEM) { lab = mix(uStemRamp[0], uStemRamp[1], 0.3); edge = 0.0; }
    else {
        float streak = vnoise(vec2(v * 14.0 + p.seed, u * 1.5)) * 0.05 * u;
        float t = 0.6 * pow(u, 1.5) + 0.25 * (1.0 - p.ringDepth01) + 0.12 * edge + (inner ? 0.0 : 0.1) + streak + p.colorJitter;
        if (p.type == T_PETALOID) t = 0.05 + 0.75 * pow(u, 1.8) + 0.2 * edge + streak + 2.0 * p.colorJitter;
        lab = petalRamp(p.colorBias + saturate(t) * p.colorSpan);
        lab = mix(lab, vec3(0.96, uPetalRamp[5].yz * 0.6), p.extra1 * smoothstep(0.15, 0.85, u));
    }
    oAlbedo = vec4(max(oklabToLinear(lab), 0.0), edge);
    oNormal = vec4(n, -vPosView.z);
    oId = packId(p);
    oSurface = vec4(u, v, p.thickness, p.emissive);
}
