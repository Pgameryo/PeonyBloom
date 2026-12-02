#version 430 core
out vec2 vTex;
void main() {
    vTex = vec2(gl_VertexID & 1, gl_VertexID >> 1) * 2.0;
    gl_Position = vec4(vTex * 2.0 - 1.0, 0, 1);
}
