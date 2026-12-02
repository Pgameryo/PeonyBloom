#version 430 core
#include "common.glsl"
#include "petal_surface.glsl"
layout(location = 0) in vec2 aUV;
uniform mat4 uView, uProj;
uniform int uBase;
out vec2 vUV;
out vec3 vPosView, vNormalView;
flat out int vPart;
void main() {
    vPart = uBase + gl_InstanceID;
    Part p = parts[vPart];
    vec4 pv = uView * vec4(surfacePoint(p, aUV.x, aUV.y), 1);
    vUV = aUV;
    vPosView = pv.xyz;
    vNormalView = mat3(uView) * surfaceNormal(p, aUV.x, aUV.y);
    gl_Position = uProj * pv;
}
