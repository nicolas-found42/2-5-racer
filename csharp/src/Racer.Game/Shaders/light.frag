#version 450
#extension GL_GOOGLE_include_directive : require
#include "common.glsl"
FRAME_BLOCK(3)
layout(set = 2, binding = 0) uniform sampler2D albedoTex;
layout(set = 2, binding = 1) uniform sampler2D normalTex;
layout(set = 2, binding = 2) uniform sampler2D surfaceTex;
layout(set = 2, binding = 3) uniform sampler2D depthTex;
layout(set = 2, binding = 4) uniform sampler2D aoTex;
layout(set = 2, binding = 5) uniform sampler2D mirrorTex;
layout(set = 2, binding = 6) uniform sampler2D glowTex;
layout(set = 2, binding = 7) readonly buffer Lights { Light light[]; };
layout(set = 2, binding = 8) readonly buffer LightGrid { uint cells[]; };
layout(set = 3, binding = 1) uniform Moving { vec4 count; Light car[24]; vec4 box[64]; } moving; // count: lights, boxes. A box is its centre, then three axes with their half sizes.
layout(location = 0) in vec2 uv;
layout(location = 0) out vec4 o;

vec3 shade(Light l, vec3 p, vec3 n, vec3 v, float nv, vec3 diff, vec3 f0, float rough) {
    vec3 d = l.pos.xyz - p; float d2 = dot(d, d), reach = l.pos.w;
    if (d2 > reach * reach) return vec3(0);
    float dist = sqrt(d2); vec3 L = d / dist;
    float nl = dot(n, L); if (nl <= 0.0) return vec3(0);
    float fade = sq(sat(1.0 - sq(d2 / (reach * reach)))) / max(d2, 0.25);
    if (l.dir.w > -0.99) { float c = dot(-L, l.dir.xyz); fade *= smoothstep(l.dir.w, mix(l.dir.w, 1.0, 0.45), c); if (fade <= 0.0) return vec3(0); }
    // A lamp has a size: widen the highlight to match (Karis 2013, representative point).
    vec3 r = reflect(-v, n), c = dot(d, r) * r - d, q = d + c * sat(l.color.w / max(length(c), 1e-4));
    vec3 Ls = normalize(q), h = normalize(v + Ls);
    float a = rough * rough, a2 = sat(a + l.color.w / (2.0 * dist)), norm = sq(a / a2);
    float nh = sat(dot(n, h)), vh = sat(dot(v, h)), nls = sat(dot(n, Ls));
    vec3 F = F_Schlick(f0, vh);
    vec3 spec = F * (D_GGX(nh, a * a) * norm * V_Smith(nv, max(nls, 1e-3), a * a)) * nls;
    return (diff * (1.0 - F) / PI * nl + spec) * l.color.rgb * fade;
}

// How much of a lamp gets past the cars. The longer the path through a car's box, the darker, which softens the edges.
float pastCars(vec3 p, vec3 to) {
    float open = 1.0;
    for (int i = 0; i < int(moving.count.y); i++) {
        vec4 c = moving.box[i * 4], x = moving.box[i * 4 + 1], y = moving.box[i * 4 + 2], z = moving.box[i * 4 + 3];
        vec3 d = p - c.xyz; if (dot(d, d) > c.w) continue;
        vec3 o = vec3(dot(d, x.xyz), dot(d, y.xyz), dot(d, z.xyz)), r = vec3(dot(to, x.xyz), dot(to, y.xyz), dot(to, z.xyz)), h = vec3(x.w, y.w, z.w);
        vec3 inv = 1.0 / (r + vec3(1e-5)), a = (-h - o) * inv, b = (h - o) * inv, lo = min(a, b), hi = max(a, b);
        float t0 = max(max(lo.x, lo.y), max(lo.z, 0.0)), t1 = min(hi.x, min(hi.y, hi.z));
        open *= 1.0 - smoothstep(0.0, 0.35 + 0.12 * t0, t1 - t0);
    }
    return open;
}
// Sky and street light kept off the ground by a car standing over or beside it.
float underCars(vec3 p, vec3 n) {
    float open = 1.0;
    for (int i = 0; i < int(moving.count.y); i++) {
        vec4 c = moving.box[i * 4], x = moving.box[i * 4 + 1], y = moving.box[i * 4 + 2], z = moving.box[i * 4 + 3];
        vec3 d = p - c.xyz; if (dot(d, d) > 30.0) continue;
        float far = length(max(abs(vec2(dot(d, x.xyz), dot(d, y.xyz))) - vec2(x.w, y.w) + 0.25, 0.0)), up = max(dot(-d, z.xyz) - z.w, 0.0);
        open *= 1.0 - 0.93 * exp(-sq(far / (0.22 + up)) * 1.6) * sat(n.z) * step(dot(d, z.xyz), 0.0);
    }
    return open;
}

void main() {
    float depth = texture(depthTex, uv).r;
    vec2 ndc = vec2(uv.x * 2.0 - 1.0, 1.0 - uv.y * 2.0) - f.jitter.xy;
    vec3 ray = f.fwd.xyz + f.right.xyz * ndc.x * f.right.w + f.up.xyz * ndc.y * f.up.w;
    if (depth <= 0.0) { o = vec4(skyColor(normalize(ray), f.mood.z), 1.0); return; }
    vec3 p = f.eye.xyz + ray * (NEAR / depth), v = -normalize(ray);
    vec4 A = texture(albedoTex, uv), N = texture(normalTex, uv), S = texture(surfaceTex, uv);
    vec3 n = normalize(N.xyz); float nv = max(abs(dot(n, v)), 1e-3), rough = max(S.x, 0.03);
    vec3 f0 = mix(vec3(0.04), A.rgb, S.y), diff = A.rgb * (1.0 - S.y);
    // Keep glancing highlights from breaking up into sparkles (Tokuyoshi & Kaplanyan 2019).
    vec3 dx = dFdx(n), dy = dFdy(n); float var = 0.25 * (dot(dx, dx) + dot(dy, dy));
    float ra = sqrt(sat(sq(rough * rough) + min(2.0 * var, 0.18))); rough = sqrt(ra);

    bool isCar = N.w < -0.5; float coat = S.w;
    float ao = min(A.a, texture(aoTex, uv).r);
    if (!isCar) ao *= underCars(p, n);
    vec3 c = diff * ambientLight(n, f.mood.z) * ao;
    ivec2 cell = ivec2(floor(p.xy / f.grid.x)), dims = ivec2(f.grid.yz);
    if (all(greaterThanEqual(cell, ivec2(0))) && all(lessThan(cell, dims))) {
        int i = cell.y * dims.x + cell.x;
        for (uint k = cells[i], e = cells[i + 1]; k < e; k++) {
            Light l = light[cells[k]];
            vec3 got = shade(l, p, n, v, nv, diff, f0, rough);
            if (coat > 0.05) got += coat * shade(l, p, n, v, nv, vec3(0), vec3(0.04), 0.07);
            if (luma(got) > 1e-5) c += got * mix(1.0, ao, 0.5) * (isCar ? 1.0 : pastCars(p, normalize(l.pos.xyz - p)));
        }
    }
    for (int i = 0; i < int(moving.count.x); i++) c += shade(moving.car[i], p, n, v, nv, diff, f0, rough);
    vec3 mirror = texture(mirrorTex, uv).rgb;
    if (coat > 0.05) { // lacquer reflects sharply; what lies under it, softly
        float fc = coat * (0.04 + 0.96 * pow(1.0 - nv, 5.0));
        c = (c + ambientLight(reflect(-v, n), f.mood.z) * envBrdf(f0, rough, nv) * ao) * (1.0 - fc) + mirror * fc;
    } else c += mirror * envBrdf(f0, rough, nv) * mix(ao, 1.0, 0.4);
    c += texture(glowTex, uv).rgb;
    // Sea air: thin haze that thickens toward the ground and takes the colour of the sky behind it.
    float dist = length(p - f.eye.xyz); vec3 way = -v;
    float slope = way.z * 0.012, thick = f.mood.y * exp(-max(f.eye.z, 0.0) * 0.012) * (abs(slope) > 1e-5 ? (1.0 - exp(-dist * slope)) / slope : dist);
    float clear = exp(-thick);
    vec3 air = skyColor(normalize(vec3(way.xy, abs(way.z) * 0.6 + 0.02)), f.mood.z) * vec3(0.72, 0.74, 0.82) + vec3(0.030, 0.022, 0.014);
    o = vec4(mix(air, c, clear), 1.0);
}
