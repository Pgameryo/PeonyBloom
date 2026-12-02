const int T_PETAL = 0, T_PETALOID = 1, T_STAMEN = 2, T_SEPAL = 3, T_LEAF = 4, T_STEM = 5, T_SPHERE = 6, T_QUAD = 7;
const float PI = 3.14159265359;

struct Part {
    float azimuth, attachRadius, attachHeight, seed;
    float L, W, tilt, curl;
    float twist, cupDepth, ruffleAmp, ruffleFreq;
    float edgeRuffle, crinkleAmp, fringeAmp, fringeTeeth;
    float notchDepth, hingePitch, hingeYaw, flutterPhase;
    float flutterAmp, scale, thickness, emissive;
    float colorBias, colorSpan, colorJitter, ringDepth01;
    float textAlpha, fade, extra0, extra1;
    int type, ringIndex, flowerId, partId;
    int transformIndex, textSlot, stemIndex, flags;
};

float saturate(float x) { return clamp(x, 0.0, 1.0); }
float luminance(vec3 c) { return dot(c, vec3(0.2126, 0.7152, 0.0722)); }

vec3 oklabToLinear(vec3 c) {
    float l = c.x + 0.3963377774 * c.y + 0.2158037573 * c.z;
    float m = c.x - 0.1055613458 * c.y - 0.0638541728 * c.z;
    float s = c.x - 0.0894841775 * c.y - 1.2914855480 * c.z;
    l = l*l*l; m = m*m*m; s = s*s*s;
    return vec3( 4.0767416621*l - 3.3077115913*m + 0.2309699292*s,
                -1.2684380046*l + 2.6097574011*m - 0.3413193965*s,
                -0.0041960863*l - 0.7034186147*m + 1.7076147010*s);
}

float hash12(vec2 p) {
    vec3 q = fract(vec3(p.xyx) * 0.1031);
    q += dot(q, q.yzx + 33.33);
    return fract((q.x + q.y) * q.z);
}
float vnoise(vec2 p) {
    vec2 i = floor(p), f = fract(p);
    f = f*f*(3.0 - 2.0*f);
    return mix(mix(hash12(i), hash12(i + vec2(1,0)), f.x),
               mix(hash12(i + vec2(0,1)), hash12(i + vec2(1,1)), f.x), f.y) * 2.0 - 1.0;
}
float fbm(vec2 p) { return vnoise(p) * 0.6 + vnoise(p * 2.03 + 17.1) * 0.3 + vnoise(p * 4.1 + 5.3) * 0.1; }

uvec2 packId(Part p) {
    return uvec2(uint(p.flowerId << 12 | p.partId) + 1u,
                 uint(p.type) | uint(p.ringIndex) << 4 | uint(p.textSlot + 1) << 8 | uint(saturate(p.textAlpha) * 255.0) << 16);
}
