// Shared by every pass. Lengths are metres and light is in photometric units (cd, cd/m2) until exposure.
// World axes: x and y on the ground, z up. Depth is reversed: near / distance, so the sky is 0.
#define PI 3.14159265359
#define NEAR 0.3

#define FRAME_BLOCK(SET) layout(set = SET, binding = 0) uniform Frame { \
    vec4 eye;        /* xyz camera, w seconds */ \
    vec4 right;      /* xyz, w tan(half fov) across */ \
    vec4 up;         /* xyz, w tan(half fov) down */ \
    vec4 fwd;        /* xyz, w exposure */ \
    vec4 jitter;     /* xy this frame, zw last frame, in NDC */ \
    vec4 pEye;       /* the same camera one frame ago */ \
    vec4 pRight; \
    vec4 pUp; \
    vec4 pFwd; \
    vec4 size;       /* pixels, 1 / pixels */ \
    vec4 grid;       /* light grid: cell size, columns, rows, frame number */ \
    vec4 mood;       /* wetness, haze, dusk glow, 1 after a camera cut */ \
} f;

struct Light { vec4 pos; vec4 color; vec4 dir; }; // pos.w reach; color in cd, color.w source radius; dir.w cos of the cone edge (-1: all round)

vec4 clipFrom(vec3 v, vec3 r, vec3 u, vec3 n, float tx, float ty, vec2 jit) {
    float w = dot(v, n);
    return vec4(dot(v, r) / tx + jit.x * w, dot(v, u) / ty + jit.y * w, NEAR, w);
}

float sat(float x) { return clamp(x, 0.0, 1.0); }
vec3 sat(vec3 x) { return clamp(x, 0.0, 1.0); }
float sq(float x) { return x * x; }
float luma(vec3 c) { return dot(c, vec3(0.2126, 0.7152, 0.0722)); }

// Hashes without sine (Dave Hoskins, MIT).
float hash12(vec2 p) { vec3 q = fract(vec3(p.xyx) * .1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
vec2 hash22(vec2 p) { vec3 q = fract(vec3(p.xyx) * vec3(.1031, .1030, .0973)); q += dot(q, q.yzx + 33.33); return fract((q.xx + q.yz) * q.zy); }
vec3 hash32(vec2 p) { vec3 q = fract(vec3(p.xyx) * vec3(.1031, .1030, .0973)); q += dot(q, q.yxz + 33.33); return fract((q.xxy + q.yzz) * q.zyx); }
float noise2(vec2 p) {
    vec2 i = floor(p), w = fract(p); w = w * w * (3.0 - 2.0 * w);
    return mix(mix(hash12(i), hash12(i + vec2(1, 0)), w.x), mix(hash12(i + vec2(0, 1)), hash12(i + vec2(1, 1)), w.x), w.y);
}
float fbm(vec2 p, int n) { float a = 0.5, s = 0.0; for (int i = 0; i < n; i++) { s += a * noise2(p); p = mat2(1.6, 1.2, -1.2, 1.6) * p; a *= 0.5; } return s; }
// Interleaved gradient noise (Jimenez 2014), moved every frame so temporal antialiasing averages it out.
float ign(vec2 p, float frame) { p += 5.588238 * mod(frame, 64.0); return fract(52.9829189 * fract(dot(p, vec2(0.06711056, 0.00583715)))); }

// Blue hour over the Pacific: deep blue overhead, a warm band where the sun went down in the west (-x), city glow all round.
vec3 skyColor(vec3 d, float dusk) {
    float h = max(d.z, 0.0);
    float west = sat(dot(normalize(d.xy + 1e-5), normalize(vec2(-1.0, -0.25))) * 0.5 + 0.5);
    vec3 zenith = vec3(0.018, 0.032, 0.085), mid = vec3(0.055, 0.075, 0.17), low = vec3(0.15, 0.135, 0.20);
    vec3 c = mix(low, mid, 1.0 - exp(-h * 7.0));
    c = mix(c, zenith, 1.0 - exp(-h * 2.1));
    float band = exp(-h * 9.0);
    c += vec3(1.35, 0.58, 0.20) * band * pow(west, 6.0) * 0.75 * dusk;
    c += vec3(0.40, 0.17, 0.20) * exp(-h * 4.5) * pow(west, 3.0) * 0.42 * dusk;
    c += vec3(0.20, 0.13, 0.08) * exp(-h * 11.0) * 0.55;
    return c;
}

// Light from the whole sky and the lit ground on a surface facing n.
vec3 ambientLight(vec3 n, float dusk) {
    vec3 up = vec3(0.21, 0.27, 0.50), side = mix(vec3(0.21, 0.21, 0.31), vec3(0.44, 0.29, 0.28), dusk * sat(-n.x * 0.5 + 0.35)), down = vec3(0.17, 0.13, 0.10);
    float z = n.z * 0.5 + 0.5;
    return mix(mix(down, side, sat(z * 2.0)), up, sat(z * 2.0 - 1.0));
}

// ----- surface reflection (Cook-Torrance: GGX, height-correlated Smith, Schlick) -----
float D_GGX(float nh, float a) { float d = (nh * a - nh) * nh + 1.0; return a / max(PI * d * d, 1e-7); } // a = alpha^2
float V_Smith(float nv, float nl, float a) {
    return 0.5 / max(nl * sqrt(nv * nv * (1.0 - a) + a) + nv * sqrt(nl * nl * (1.0 - a) + a), 1e-5);
}
vec3 F_Schlick(vec3 f0, float vh) { return f0 + (1.0 - f0) * pow(1.0 - vh, 5.0); }
// The split-sum environment term as a curve (Karis 2014, "Physically Based Shading on Mobile").
vec3 envBrdf(vec3 f0, float rough, float nv) {
    vec4 r = rough * vec4(-1, -0.0275, -0.572, 0.022) + vec4(1, 0.0425, 1.04, -0.04);
    float a = min(r.x * r.x, exp2(-9.28 * nv)) * r.x + r.y;
    vec2 ab = vec2(-1.04, 1.04) * a + r.zw;
    return f0 * ab.x + ab.y;
}
