#version 430 core
#include "common.glsl"
layout(std430, binding = 0) readonly buffer Parts { Part parts[]; };
flat in int vPart;
void main() {
    float fade = parts[vPart].fade;
    if (fade < 1.0 && hash12(gl_FragCoord.xy) > fade) discard;
}
