layout(std430, binding = 0) readonly buffer Parts { Part parts[]; };
layout(std430, binding = 1) readonly buffer Transforms { mat4 transforms[]; };
layout(std430, binding = 2) readonly buffer StemPoints { vec4 stemPoints[]; };
uniform float uTime;

vec3 petalPoint(Part p, float u, float v) {
    float az = p.azimuth + p.hingeYaw;
    vec3 radial = vec3(sin(az), 0, cos(az)), side = vec3(cos(az), 0, -sin(az)), up = vec3(0, 1, 0);
    float len = p.L * p.scale, W = p.W * p.scale;
    float x = v, w, t = u, rim = u * u * u, bend = 0.0;
    if (p.type == T_LEAF) {
        w = 0.05 * (1.0 - u) + 2.05 * pow(smoothstep(0.08, 1.0, u), 0.85) * pow(1.0 - u, 0.95);
        bend = W * w * (p.cupDepth * abs(v) + 0.05 * sin((u - abs(v) * 0.25) * 45.0) * abs(v)) + p.ruffleAmp * w * v * vnoise(vec2(u * 4.0, p.seed)) * p.scale;
    } else if (p.type == T_STAMEN) {
        w = mix(0.3, 1.0, smoothstep(0.62, 0.74, u)) * sqrt(1.0 - pow(u, 12.0));
    } else {
        x = sin(v * PI * 0.5);
        float drop = 1.0 - cos(v * PI * 0.5);
        bool sepal = p.type == T_SEPAL;
        w = mix(sepal ? 0.7 : 0.3, 1.0, sin(u * PI * 0.5));
        t = u * (1.0 - (sepal ? 0.7 : 0.46) * drop);
        t -= (p.notchDepth * exp(-pow(v * 3.5, 2.0)) + p.fringeAmp * abs(fract(v * p.fringeTeeth + p.seed) * 2.0 - 1.0)
            - 0.07 * vnoise(vec2(v * 3.0 + p.seed, 3.0))) * smoothstep(0.6, 1.0, u);
    }

    float a0 = p.tilt + p.hingePitch, c = abs(p.curl) < 1e-3 ? 1e-3 : p.curl, a = a0 + c * t;
    vec2 arc = vec2(cos(a0) - cos(a), sin(a) - sin(a0)) / c * len;
    vec3 n = -cos(a) * radial + sin(a) * up;

    float across = x * w * W;
    if (p.type != T_LEAF) {
        float phi = p.cupDepth * x * w, k = W / max(p.cupDepth, 1e-3);
        if (p.cupDepth > 1e-3) across = k * sin(phi);
        bend = k * (1.0 - cos(phi)) - p.extra0 * len * rim * u;
        rim = max(rim, u * x * x * x * x);
        bend += p.scale * rim * (p.ruffleAmp * vnoise(vec2(v * p.ruffleFreq * 1.5 + p.seed, u * 1.5)) * 1.6 + p.edgeRuffle * sin(v * PI * p.ruffleFreq + p.seed));
        if (p.crinkleAmp > 0.0) bend += p.scale * p.crinkleAmp * u * vnoise(vec2(u * 4.0, v * 2.5) + p.seed + 7.0);
    }
    bend += p.flutterAmp * 0.1 * sin(uTime * 38.0 + p.flutterPhase + u * 3.0) * u * u;

    float tw = p.twist * (p.type == T_LEAF ? u : smoothstep(0.0, 0.3, u));
    vec3 s2 = cos(tw) * side + sin(tw) * n, n2 = cos(tw) * n - sin(tw) * side;
    return radial * (p.attachRadius + arc.x) + up * (p.attachHeight + arc.y) + s2 * across + n2 * bend;
}

vec3 stemPoint(Part p, float u, float v) {
    int b = p.stemIndex * 5;
    float x = clamp(u, 0.0, 0.9999) * 4.0; int i = int(x); float t = x - float(i);
    vec4 p1 = stemPoints[b+i], p2 = stemPoints[b+i+1];
    vec4 p0 = i > 0 ? stemPoints[b+i-1] : 2.0*p1 - p2, p3 = i < 3 ? stemPoints[b+i+2] : 2.0*p2 - p1;
    vec4 q = 0.5 * (2.0*p1 + (p2-p0)*t + (2.0*p0 - 5.0*p1 + 4.0*p2 - p3)*t*t + (3.0*p1 - p0 - 3.0*p2 + p3)*t*t*t);
    vec3 d = normalize((p2 - p0 + (4.0*p0 - 10.0*p1 + 8.0*p2 - 2.0*p3)*t + (9.0*p1 - 3.0*p0 - 9.0*p2 + 3.0*p3)*t*t).xyz);
    vec3 sx = normalize(cross(d, vec3(0, 0, 1))), sz = cross(sx, d);
    return q.xyz + q.w * (cos(v * PI) * sx + sin(v * PI) * sz);
}

vec3 surfacePoint(Part p, float u, float v) {
    if (p.type == T_STEM) return stemPoint(p, u, v);
    vec3 q;
    if (p.type == T_SPHERE) q = p.L * vec3(sin(PI*u)*cos(PI*v), cos(PI*u), sin(PI*u)*sin(PI*v));
    else if (p.type == T_QUAD) q = p.L * 0.8 * vec3(v, u * 2.0 - 1.0, 1.0);
    else q = petalPoint(p, u, v);
    return (transforms[p.transformIndex] * vec4(q, 1)).xyz;
}

vec3 surfaceNormal(Part p, float u, float v) {
    float uc = clamp(u, 0.03, 0.97), vc = clamp(v, -0.98, 0.98); const float e = 0.01;
    vec3 du = surfacePoint(p, uc + e, vc) - surfacePoint(p, uc - e, vc);
    vec3 dv = surfacePoint(p, uc, vc + e) - surfacePoint(p, uc, vc - e);
    vec3 n = cross(du, dv);
    float l = length(n);
    return l > 1e-9 ? n / l : vec3(0, 1, 0);
}
