#version 430 core
in vec2 vTex;
out vec4 oColor;
uniform sampler2D uCells, uAtlas, uLit;
uniform usampler2D uId;
uniform vec2 uCell, uSize;
uniform float uBacking, uBrightness;
uniform vec3 uHaze;
uniform int uEdgesOnly;
void main() {
    ivec2 px = ivec2(gl_FragCoord.xy), size = ivec2(uCell);
    vec4 c = texelFetch(uCells, px / size, 0);
    int glyph = int(c.a + 0.5);
    vec2 d = (vTex - 0.5) * vec2(uSize.x / uSize.y, 1.0);
    oColor = vec4(uHaze * exp(-6.0 * dot(d, d)), 1);
    if (glyph == 0 || (uEdgesOnly == 1 && glyph < 128)) return;
    ivec2 p = px % size;
    float ink = texelFetch(uAtlas, ivec2((glyph % 128 - 32) * size.x + p.x, size.y - 1 - p.y), 0).r;
    oColor.rgb += c.rgb * ink * uBrightness + texelFetch(uLit, px, 0).rgb * uBacking;
}
