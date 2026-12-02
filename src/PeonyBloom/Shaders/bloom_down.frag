#version 430 core
#include "common.glsl"
in vec2 vTex;
out vec4 oColor;
uniform sampler2D uSource;
uniform float uThreshold;
vec3 tap(vec2 o) {
    vec3 c = texture(uSource, vTex + o / vec2(textureSize(uSource, 0))).rgb;
    if (uThreshold <= 0.0) return c;
    float m = max(c.r, max(c.g, c.b)), knee = uThreshold * 0.25;
    float soft = clamp(m - uThreshold + knee, 0.0, 2.0 * knee);
    return c * max(m - uThreshold, soft * soft / (4.0 * knee)) / max(m, 1e-4);
}
void main() {
    vec3 c = tap(vec2(0)) * 4.0 + tap(vec2(-1, -1)) + tap(vec2(1, -1)) + tap(vec2(-1, 1)) + tap(vec2(1, 1));
    oColor = vec4(c / 8.0, 1);
}
