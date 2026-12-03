#version 430 core
#include "common.glsl"
layout(std430, binding = 0) readonly buffer Parts { Part parts[]; };
in vec2 vLocal;
flat in int vGlyph;
flat in vec4 vColor;
out vec4 oColor;
uniform sampler2D uAtlas;
uniform usampler2D uId;
uniform vec2 uCell;
uniform int uPart;

float ink(vec2 p) {
    p = clamp(p, vec2(0.5), uCell - 0.5);
    return texture(uAtlas, vec2((float(vGlyph - 32) * uCell.x + p.x) / float(textureSize(uAtlas, 0).x), 1.0 - p.y / uCell.y)).r;
}

void main() {
    if (uPart >= 0) {
        uint id = texelFetch(uId, ivec2(gl_FragCoord.xy), 0).x;
        if (id == 0u || int(id - 1u >> 12) != parts[uPart].flowerId) discard;
        float halo = 0.0;
        for (int i = 0; i < 12; i++) halo = max(halo, ink(vLocal + 5.0 * vec2(cos(float(i) * PI / 6.0), sin(float(i) * PI / 6.0))));
        float body = ink(vLocal);
        oColor = vec4(vColor.rgb * body, max(halo * 0.85, body));
        return;
    }
    ivec2 p = ivec2(vLocal);
    float a = texelFetch(uAtlas, ivec2((vGlyph - 32) * int(uCell.x) + p.x, int(uCell.y) - 1 - p.y), 0).r;
    oColor = vec4(vColor.rgb * a, vColor.a);
}
