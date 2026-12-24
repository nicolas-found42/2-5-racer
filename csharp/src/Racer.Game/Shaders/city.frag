#version 450
// The static city: writes surface properties for the lighting pass, and its own light where it glows.
#extension GL_GOOGLE_include_directive : require
#include "common.glsl"
FRAME_BLOCK(3)
#include "facade.glsl"
layout(set = 2, binding = 0) uniform sampler2DArray colorMap;
layout(set = 2, binding = 1) uniform sampler2DArray surfaceMap; // normal xy, roughness
layout(location = 0) in vec3 pos;
layout(location = 1) in vec3 normal;
layout(location = 2) in vec2 uv;
layout(location = 3) flat in uvec4 mat;
layout(location = 4) in vec4 color;
layout(location = 5) in vec4 now;
layout(location = 6) in vec4 before;
layout(location = 0) out vec4 oAlbedo;   // rgb, occlusion
layout(location = 1) out vec4 oNormal;   // octahedral would save space; 16-bit xyz keeps mirrors clean
layout(location = 2) out vec4 oSurface;  // roughness, metal, wetness, coat
layout(location = 3) out vec4 oGlow;     // light given off
layout(location = 4) out vec2 oMotion;

const uint TEXTURED = 0u, ROAD = 1u, FACADE = 2u, GLOW = 3u, PAINT = 4u;
// Metres covered by one repeat of each texture layer.
layout(set = 3, binding = 1) uniform Layers { vec4 scale[8]; } layers;
float layerScale(uint i) { return layers.scale[i >> 2][i & 3u]; }

// Sample a tiled texture twice at different places and blend by noise, which hides the repeats.
void tiled(uint layer, vec2 p, out vec3 c, out vec3 s) {
    vec2 q = p / layerScale(layer), dx = dFdx(q), dy = dFdy(q);
    float k = smoothstep(0.35, 0.65, noise2(p * 0.23 + float(layer) * 17.0));
    vec2 q2 = mat2(0.8, 0.6, -0.6, 0.8) * q + vec2(0.37, 0.71);
    c = textureGrad(colorMap, vec3(q, layer), dx, dy).rgb;
    s = textureGrad(surfaceMap, vec3(q, layer), dx, dy).rgb;
    if (k > 0.0) {
        vec3 c2 = textureGrad(colorMap, vec3(q2, layer), dx, dy).rgb, s2 = textureGrad(surfaceMap, vec3(q2, layer), dx, dy).rgb;
        vec2 t = s2.xy * 2.0 - 1.0; t = mat2(0.8, -0.6, 0.6, 0.8) * t; s2.xy = t * 0.5 + 0.5;
        c = mix(c, c2, k); s = mix(s, s2, k);
    }
}

void main() {
    uint kind = mat.y & 15u; int style = int(mat.y >> 4);
    vec3 n = normalize(normal), v = normalize(pos - f.eye.xyz);
    float dist = length(pos - f.eye.xyz), wet = f.mood.x;
    vec3 t = abs(n.z) > 0.7 ? vec3(1, 0, 0) : normalize(vec3(n.y, -n.x, 0)), b = abs(n.z) > 0.7 ? vec3(0, 1, 0) : vec3(0, 0, 1);
    Surface s; s.metal = 0.0; s.occl = 1.0; s.glow = vec3(0); float puddle = 0.0;
    vec3 c, m;
    if (kind == GLOW) {
        s.albedo = vec3(0.02); s.normal = n; s.rough = 0.4; s.glow = color.rgb * float(mat.z) * 0.25;
    } else if (kind == ROAD || kind == PAINT) {
        vec2 p = pos.xy;
        tiled(mat.x, p, c, m);
        // Lanes polished by tyres, oil down the middle, patches and long cracks.
        float big = fbm(p * 0.045, 4), mid = fbm(p * 0.31 + 9.0, 3);
        c *= mix(0.62, 1.20, big) * mix(0.86, 1.10, mid);
        vec2 cell = floor(p / vec2(9.0, 7.0)); vec3 patchRnd = hash32(cell);
        vec2 inCell = fract(p / vec2(9.0, 7.0)); vec2 half_ = 0.12 + 0.30 * patchRnd.xy;
        vec2 e = half_ - abs(inCell - 0.5);
        float repair = patchRnd.z > 0.80 ? smoothstep(0.0, 0.01, min(e.x, e.y)) : 0.0;
        c = mix(c, c * 0.62, repair);
        vec2 warp = p + 1.5 * vec2(noise2(p * 0.5), noise2(p * 0.5 + 40.0));
        float crack = abs(noise2(warp * 0.42) - 0.5); crack = 1.0 - smoothstep(0.0, 0.006 + dist * 0.00012, crack);
        crack *= smoothstep(0.55, 0.8, noise2(p * 0.09 + 5.0)) * smoothstep(0.35, 0.6, noise2(p * 0.8)) * exp(-dist * 0.03);
        c *= 1.0 - 0.55 * crack;
        s.albedo = c * color.rgb; s.rough = clamp(m.z * 1.02, 0.4, 1.0);
        vec2 bump = (m.xy * 2.0 - 1.0) * exp(-dist * 0.018);
        if (kind == PAINT) {
            float wear = smoothstep(0.30, 0.62, m.z * 0.5 + 0.5 * noise2(p * 2.3) - 0.26 * big + 0.12);
            float gone = smoothstep(0.62, 0.80, fbm(p * 1.7, 3) + 0.25 * noise2(p * 14.0));
            wear = wear * (1.0 - gone);
            if (wear < 0.35) discard;
            s.albedo = mix(s.albedo, color.rgb * (0.80 + 0.25 * mid), 0.92); s.rough = 0.55; bump *= 0.45;
        }
        // Water lies in the low spots and films the rest.
        float low = fbm(p * vec2(0.115, 0.13) + 31.0, 4) - 0.10 * m.z;
        puddle = smoothstep(0.52 - 0.22 * wet, 0.64 - 0.16 * wet, low) * sat(wet * 1.6);
        float damp = wet * mix(0.55, 1.0, smoothstep(0.25, 0.5, low));
        s.albedo *= mix(1.0, 0.52, damp);
        s.rough = mix(s.rough, mix(0.34, 0.20, damp), damp * 0.85);
        s.rough = mix(s.rough, 0.045, puddle); bump *= 1.0 - 0.97 * puddle;
        s.normal = normalize(n + vec3(bump * mix(0.85, 0.45, damp), 0));
        wet = max(damp, puddle);
    } else {
        vec2 p = kind == FACADE ? vec2(uv.x * float(mat.z), uv.y * float(mat.w)) * 0.1 : abs(n.z) > 0.7 ? pos.xy : uv;
        tiled(mat.x, p, c, m);
        vec2 bump = (m.xy * 2.0 - 1.0) * exp(-dist * 0.012);
        s.albedo = c * color.rgb; s.rough = clamp(m.z, 0.08, 1.0); s.normal = normalize(n + t * bump.x + b * bump.y);
        float grime = fbm(p * vec2(0.6, 0.13), 3);
        if (abs(n.z) < 0.7) s.albedo *= mix(0.72, 1.12, grime);
        else {
            s.albedo *= mix(0.70, 1.15, fbm(p * 0.21, 4));
            float low = fbm(p * 0.17 + 77.0, 4);
            float damp = f.mood.x * (mat.z == 1u ? 0.35 : 0.85);
            puddle = mat.z == 1u ? 0.0 : smoothstep(0.62, 0.74, low + 0.12 * wet) * sat(wet * 1.4) * 0.9;
            s.albedo *= mix(1.0, 0.62, damp); s.rough = mix(s.rough, 0.38, damp * 0.7); s.rough = mix(s.rough, 0.06, puddle);
            s.normal = normalize(mix(s.normal, n, puddle));
        }
        if (kind == FACADE) s = facade(uv, vec2(mat.zw) * 0.1, style, color.a, v, n, t, s, color.rgb, dist, 1.0);
        wet = puddle;
    }
    oAlbedo = vec4(s.albedo, s.occl);
    oNormal = vec4(s.normal, puddle);
    oSurface = vec4(s.rough, s.metal, wet, 0.0);
    oGlow = vec4(s.glow, 1.0);
    vec2 a = now.xy / now.w, q = before.xy / before.w;
    oMotion = (q - a) * vec2(0.5, -0.5);
}
