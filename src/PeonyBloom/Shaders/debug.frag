#version 430 core
#include "common.glsl"
in vec2 vTex;
out vec4 oColor;
uniform sampler2D uAlbedo, uNormal, uLit, uSurface;
uniform usampler2D uId;
uniform int uMode;
void main() {
    ivec2 px = ivec2(gl_FragCoord.xy);
    vec3 c = vec3(0);
    vec4 n = texelFetch(uNormal, px, 0);
    uint id = texelFetch(uId, px, 0).x;
    if (uMode == 0) c = texelFetch(uLit, px, 0).rgb;
    if (uMode == 1) c = texelFetch(uAlbedo, px, 0).rgb;
    if (uMode == 2) c = n.w > 0.0 ? n.xyz * 0.5 + 0.5 : vec3(0);
    if (uMode == 3) c = vec3(n.w > 0.0 ? 1.0 - (n.w - 40.0) / 70.0 : 0.0);
    if (uMode == 4 && id != 0u) c = 0.2 + 0.8 * vec3(hash12(vec2(id, 1.3)), hash12(vec2(id, 7.7)), hash12(vec2(id, 4.1)));
    oColor = vec4(pow(clamp(c, 0.0, 1.0), vec3(uMode < 2 ? 1.0/2.2 : 1.0)), 1);
}
