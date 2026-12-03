#version 430 core
in vec2 vLocal;
flat in int vGlyph;
flat in vec4 vColor;
out vec4 oColor;
uniform sampler2D uAtlas;
uniform vec2 uCell;
void main() {
    ivec2 p = ivec2(vLocal);
    float ink = texelFetch(uAtlas, ivec2((vGlyph - 32) * int(uCell.x) + p.x, int(uCell.y) - 1 - p.y), 0).r;
    oColor = vec4(vColor.rgb * ink, vColor.a);
}
