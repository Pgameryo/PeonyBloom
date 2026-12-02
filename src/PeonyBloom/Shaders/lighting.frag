#version 430 core
#include "common.glsl"
#include "viewpos.glsl"
in vec2 vTex;
out vec4 oColor;
uniform sampler2D uAlbedo, uNormal, uSurface, uAo, uShadow;
uniform usampler2D uId;
uniform mat4 uToLight;
uniform int uShadowOn, uAoOn;
uniform vec3 uKeyDir, uKey, uFillDir, uFill, uPale, uPalest, uCursorPos, uCursorColor;
uniform float uAmbient, uTranslucency, uRim, uEdge, uEmissive, uGloss, uAoStrength, uNormalOffset, uShadowStrength, uCursorRadius;

float wrap(float d) { return max(0.0, (d + 0.35) / 1.35); }

vec3 linearToOklab(vec3 c) {
    vec3 l = pow(max(mat3(0.4122214708, 0.2119034982, 0.0883024619, 0.5363325363, 0.6806995451, 0.2817188376, 0.0514459929, 0.1073969566, 0.6299787005) * c, 0.0), vec3(1.0 / 3.0));
    return mat3(0.2104542553, 1.9779984951, 0.0259040371, 0.7936177850, -2.4285922050, 0.7827717662, -0.0040720468, 0.4505937099, -0.8086757660) * l;
}

float shadow(vec3 P, vec3 N, float ndl) {
    if (uShadowOn == 0) return 1.0;
    vec3 off = N * (ndl < 0.0 ? -1.0 : 1.0) * uNormalOffset * (1.0 + 2.0 * (1.0 - abs(ndl)));
    vec3 s = (uToLight * vec4(P + off, 1)).xyz * 0.5 + 0.5;
    vec2 texel = 1.0 / vec2(textureSize(uShadow, 0));
    float lit = 0.0;
    for (int y = -1; y <= 1; y++)
        for (int x = -1; x <= 1; x++) {
            vec2 uv = s.xy + vec2(x, y) * texel * 1.5;
            lit += any(notEqual(uv, clamp(uv, 0.0, 1.0))) || s.z <= texture(uShadow, uv).r ? 1.0 : 0.0;
        }
    return mix(1.0 - uShadowStrength, 1.0, lit / 9.0);
}

void main() {
    ivec2 px = ivec2(gl_FragCoord.xy);
    vec4 a = texelFetch(uAlbedo, px, 0), n = texelFetch(uNormal, px, 0), surf = texelFetch(uSurface, px, 0);
    if (n.w <= 0.0) { oColor = vec4(0); return; }
    uint id = texelFetch(uId, px, 0).y;
    int type = int(id & 15u);
    float ring = min(float(id >> 4 & 15u) / 5.0, 1.0);
    bool petal = type == T_PETAL || type == T_PETALOID, leaf = type == T_LEAF || type == T_SEPAL;
    float u = surf.x;
    vec3 P = viewPos(vTex, n.w), N = normalize(n.xyz), V = normalize(-P);

    float ao = 1.0;
    if (uAoOn == 1) {
        ao = mix(1.0, texelFetch(uAo, px, 0).r, uAoStrength);
        if (petal) ao *= mix(0.3, 1.0, smoothstep(0.0, 0.6, u)) * mix(1.0, 0.55, ring * (1.0 - 0.7 * smoothstep(0.5, 1.0, u)));
    }

    float ndl = dot(N, uKeyDir), sh = shadow(P, N, ndl);
    vec3 key = uKey * sh;
    vec3 hue = petal ? a.rgb / max(max(a.r, max(a.g, a.b)), 1e-4) : vec3(1);
    vec3 bounced = a.rgb * hue;
    float diffuse = petal || leaf ? wrap(ndl) : saturate(ndl) * 1.15;
    vec3 c = a.rgb * key * diffuse + bounced * (uFill * wrap(dot(N, uFillDir)) + uAmbient);

    vec3 D = uCursorPos - P;
    float dist = length(D), fall = saturate(1.0 - dist * dist / (uCursorRadius * uCursorRadius));
    vec3 cursor = uCursorColor * fall * fall;
    c += a.rgb * cursor * wrap(dot(N, D / max(dist, 1e-3)));

    float fresnel = pow(1.0 - saturate(dot(N, V)), 3.0);
    if (petal) {
        float back = saturate(-ndl);
        c += uPale * a.rgb * key * back * back * (1.0 - surf.z) * uTranslucency;
        c += bounced * fresnel * uRim;
        c += mix(a.rgb, uPalest, 0.4) * a.a * uEdge * (0.35 + 0.65 * sh * wrap(ndl) + cursor);
    } else if (leaf) {
        vec3 H = normalize(uKeyDir + V);
        c = c * 0.8 + vec3(0.55, 1.0, 0.6) * key * uGloss * pow(saturate(dot(N, H)), 40.0);
        c += a.rgb * a.a * uEdge * sh;
    }
    c *= pow(vec3(ao), 2.0 - hue);
    if (petal) {
        vec3 lab = linearToOklab(c);
        vec2 h = linearToOklab(a.rgb).yz;
        lab.yz = mix(lab.yz, h / max(length(h), 1e-4) * length(lab.yz), 0.75);
        c = max(oklabToLinear(lab), 0.0);
    }
    float glow = type == T_STAMEN ? max(surf.w, smoothstep(0.5, 1.0, u)) : surf.w;
    oColor = vec4(c + a.rgb * glow * uEmissive, 1);
}
