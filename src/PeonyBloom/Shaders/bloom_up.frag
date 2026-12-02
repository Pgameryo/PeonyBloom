#version 430 core
in vec2 vTex;
out vec4 oColor;
uniform sampler2D uSource;
uniform float uSpread;
vec3 tap(float x, float y) { return texture(uSource, vTex + vec2(x, y) / vec2(textureSize(uSource, 0))).rgb; }
void main() {
    vec3 c = tap(-1, 0) + tap(1, 0) + tap(0, -1) + tap(0, 1)
           + 2.0 * (tap(-0.5, -0.5) + tap(0.5, -0.5) + tap(-0.5, 0.5) + tap(0.5, 0.5));
    oColor = vec4(c / 12.0 * uSpread, 1);
}
