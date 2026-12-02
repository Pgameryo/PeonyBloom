#version 430 core
#include "common.glsl"
in vec2 vTex;
out vec4 oColor;
uniform sampler2D uSource, uGlow, uLit;
uniform float uGlowIntensity, uExposure, uVignette, uGrain, uTime;
uniform vec3 uHaze;

float aces(float x) { return x * (2.51 * x + 0.03) / (x * (2.43 * x + 0.59) + 0.14); }

vec3 tonemap(vec3 c) {
    float m = max(c.r, max(c.g, c.b));
    if (m <= 0.0) return vec3(0);
    float t = min(aces(m * 0.6) / aces(1.4 * 0.6), 1.0);
    return mix(c / m, vec3(1), 0.5 * smoothstep(0.8, 2.5, m)) * t;
}

void main() {
    vec3 c = texture(uSource, vTex).rgb + texture(uGlow, vTex).rgb * uGlowIntensity;
    c = tonemap(c * uExposure);
    vec2 q = vTex * 2.0 - 1.0;
    float r2 = dot(q, q) * 0.5;
    c += uHaze * (1.0 - texture(uLit, vTex).a) * exp(-r2 * 4.0);
    c *= 1.0 - uVignette * r2;
    c = mix(c * 12.92, 1.055 * pow(c, vec3(1.0/2.4)) - 0.055, step(0.0031308, c));
    float noise = hash12(gl_FragCoord.xy + fract(uTime * 7.13) * 571.0) - 0.5;
    c += noise * (uGrain * smoothstep(0.0, 0.3, luminance(c)) + step(1e-5, luminance(c)) / 255.0);
    oColor = vec4(c, 1);
}
