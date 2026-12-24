// light.frag 0f99d8ef78a75651 samplers=7 buffers=2 uniforms=2
#pragma clang diagnostic ignored "-Wmissing-prototypes"
#include <metal_stdlib>
#include <simd/simd.h>
using namespace metal;
struct Light {
    float4 pos;
    float4 color;
    float4 dir; };
struct Light_1 {
    float4 pos;
    float4 color;
    float4 dir; };
struct Moving {
    float4 count;
    Light_1 car[24];
    float4 box[64]; };
struct Frame {
    float4 eye;
    float4 right;
    float4 up;
    float4 fwd;
    float4 jitter;
    float4 pEye;
    float4 pRight;
    float4 pUp;
    float4 pFwd;
    float4 size;
    float4 grid;
    float4 mood; };
struct LightGrid {
    uint cells[1]; };
struct Light_2 {
    float4 pos;
    float4 color;
    float4 dir; };
struct Lights {
    Light_2 light[1]; };
struct main0_out {
    float4 o [[color(0)]]; };
struct main0_in {
    float2 uv [[user(locn0)]]; };
static inline __attribute__((always_inline))
float sat(thread const float& x) {
    return fast::clamp(x, 0.0, 1.0); }
static inline __attribute__((always_inline))
float3 skyColor(thread const float3& d, thread const float& dusk) {
    float h = fast::max(d.z, 0.0);
    float param = (dot(fast::normalize(d.xy + float2(9.9999997473787516355514526367188e-06)), float2(-0.97014248371124267578125, -0.2425356209278106689453125)) * 0.5) + 0.5;
    float west = sat(param);
    float3 zenith = float3(0.017999999225139617919921875, 0.0320000015199184417724609375, 0.085000000894069671630859375);
    float3 mid = float3(0.054999999701976776123046875, 0.07500000298023223876953125, 0.17000000178813934326171875);
    float3 low = float3(0.1500000059604644775390625, 0.13500000536441802978515625, 0.20000000298023223876953125);
    float3 c = mix(low, mid, float3(1.0 - exp((-h) * 7.0)));
    c = mix(c, zenith, float3(1.0 - exp((-h) * 2.099999904632568359375)));
    float band = exp((-h) * 9.0);
    c += ((((float3(1.35000002384185791015625, 0.579999983310699462890625, 0.20000000298023223876953125) * band) * powr(west, 6.0)) * 0.75) * dusk);
    c += ((((float3(0.4000000059604644775390625, 0.17000000178813934326171875, 0.20000000298023223876953125) * exp((-h) * 4.5)) * powr(west, 3.0)) * 0.4199999868869781494140625) * dusk);
    c += ((float3(0.20000000298023223876953125, 0.12999999523162841796875, 0.07999999821186065673828125) * exp((-h) * 11.0)) * 0.550000011920928955078125);
    return c; }
static inline __attribute__((always_inline))
float sq(thread const float& x) {
    return x * x; }
static inline __attribute__((always_inline))
float underCars(thread const float3& p, thread const float3& n, constant Moving& moving) {
    float open = 1.0;
    for (int i = 0; i < int(moving.count.y); i++) {
        float4 c = moving.box[i * 4];
        float4 x = moving.box[(i * 4) + 1];
        float4 y = moving.box[(i * 4) + 2];
        float4 z = moving.box[(i * 4) + 3];
        float3 d = p - c.xyz;
        if (dot(d, d) > 30.0) {
            continue; }
        float far = length(fast::max((abs(float2(dot(d, x.xyz), dot(d, y.xyz))) - float2(x.w, y.w)) + float2(0.25), float2(0.0)));
        float up = fast::max(dot(-d, z.xyz) - z.w, 0.0);
        float param = far / (0.2199999988079071044921875 + up);
        float param_1 = n.z;
        open *= (1.0 - (((0.930000007152557373046875 * exp((-sq(param)) * 1.60000002384185791015625)) * sat(param_1)) * step(dot(d, z.xyz), 0.0))); }
    return open; }
static inline __attribute__((always_inline))
float3 ambientLight(thread const float3& n, thread const float& dusk) {
    float3 up = float3(0.20999999344348907470703125, 0.2700000107288360595703125, 0.5);
    float param = ((-n.x) * 0.5) + 0.3499999940395355224609375;
    float3 side = mix(float3(0.20999999344348907470703125, 0.20999999344348907470703125, 0.310000002384185791015625), float3(0.439999997615814208984375, 0.2899999916553497314453125, 0.2800000011920928955078125), float3(dusk * sat(param)));
    float3 down = float3(0.17000000178813934326171875, 0.12999999523162841796875, 0.100000001490116119384765625);
    float z = (n.z * 0.5) + 0.5;
    float param_1 = z * 2.0;
    float param_2 = (z * 2.0) - 1.0;
    return mix(mix(down, side, float3(sat(param_1))), up, float3(sat(param_2))); }
static inline __attribute__((always_inline))
float3 F_Schlick(thread const float3& f0, thread const float& vh) {
    return f0 + ((float3(1.0) - f0) * powr(1.0 - vh, 5.0)); }
static inline __attribute__((always_inline))
float D_GGX(thread const float& nh, thread const float& a) {
    float d = (((nh * a) - nh) * nh) + 1.0;
    return a / fast::max((3.1415927410125732421875 * d) * d, 1.0000000116860974230803549289703e-07); }
static inline __attribute__((always_inline))
float V_Smith(thread const float& nv, thread const float& nl, thread const float& a) {
    return 0.5 / fast::max((nl * sqrt(((nv * nv) * (1.0 - a)) + a)) + (nv * sqrt(((nl * nl) * (1.0 - a)) + a)), 9.9999997473787516355514526367188e-06); }
static inline __attribute__((always_inline))
float3 shade(thread const Light& l, thread const float3& p, thread const float3& n, thread const float3& v, thread const float& nv, thread const float3& diff, thread const float3& f0, thread const float& rough) {
    float3 d = l.pos.xyz - p;
    float d2 = dot(d, d);
    float reach = l.pos.w;
    if (d2 > (reach * reach)) {
        return float3(0.0); }
    float dist = sqrt(d2);
    float3 L = d / float3(dist);
    float nl = dot(n, L);
    if (nl <= 0.0) {
        return float3(0.0); }
    float param = d2 / (reach * reach);
    float param_1 = 1.0 - sq(param);
    float param_2 = sat(param_1);
    float fade = sq(param_2) / fast::max(d2, 0.25);
    if (l.dir.w > (-0.9900000095367431640625)) {
        float c = dot(-L, l.dir.xyz);
        fade *= smoothstep(l.dir.w, mix(l.dir.w, 1.0, 0.449999988079071044921875), c);
        if (fade <= 0.0) {
            return float3(0.0); } }
    float3 r = reflect(-v, n);
    float3 c_1 = (r * dot(d, r)) - d;
    float param_3 = l.color.w / fast::max(length(c_1), 9.9999997473787516355514526367188e-05);
    float3 q = d + (c_1 * sat(param_3));
    float3 Ls = fast::normalize(q);
    float3 h = fast::normalize(v + Ls);
    float a = rough * rough;
    float param_4 = a + (l.color.w / (2.0 * dist));
    float a2 = sat(param_4);
    float param_5 = a / a2;
    float norm = sq(param_5);
    float param_6 = dot(n, h);
    float nh = sat(param_6);
    float param_7 = dot(v, h);
    float vh = sat(param_7);
    float param_8 = dot(n, Ls);
    float nls = sat(param_8);
    float3 param_9 = f0;
    float param_10 = vh;
    float3 F = F_Schlick(param_9, param_10);
    float param_11 = nh;
    float param_12 = a * a;
    float param_13 = nv;
    float param_14 = fast::max(nls, 0.001000000047497451305389404296875);
    float param_15 = a * a;
    float3 spec = (F * ((D_GGX(param_11, param_12) * norm) * V_Smith(param_13, param_14, param_15))) * nls;
    return (((((diff * (float3(1.0) - F)) / float3(3.1415927410125732421875)) * nl) + spec) * l.color.xyz) * fade; }
static inline __attribute__((always_inline))
float luma(thread const float3& c) {
    return dot(c, float3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875)); }
static inline __attribute__((always_inline))
float pastCars(thread const float3& p, thread const float3& to, constant Moving& moving) {
    float open = 1.0;
    for (int i = 0; i < int(moving.count.y); i++) {
        float4 c = moving.box[i * 4];
        float4 x = moving.box[(i * 4) + 1];
        float4 y = moving.box[(i * 4) + 2];
        float4 z = moving.box[(i * 4) + 3];
        float3 d = p - c.xyz;
        if (dot(d, d) > c.w) {
            continue; }
        float3 o = float3(dot(d, x.xyz), dot(d, y.xyz), dot(d, z.xyz));
        float3 r = float3(dot(to, x.xyz), dot(to, y.xyz), dot(to, z.xyz));
        float3 h = float3(x.w, y.w, z.w);
        float3 inv = float3(1.0) / (r + float3(9.9999997473787516355514526367188e-06));
        float3 a = ((-h) - o) * inv;
        float3 b = (h - o) * inv;
        float3 lo = fast::min(a, b);
        float3 hi = fast::max(a, b);
        float t0 = fast::max(fast::max(lo.x, lo.y), fast::max(lo.z, 0.0));
        float t1 = fast::min(hi.x, fast::min(hi.y, hi.z));
        open *= (1.0 - smoothstep(0.0, 0.3499999940395355224609375 + (0.119999997317790985107421875 * t0), t1 - t0)); }
    return open; }
static inline __attribute__((always_inline))
float3 envBrdf(thread const float3& f0, thread const float& rough, thread const float& nv) {
    float4 r = (float4(-1.0, -0.0274999998509883880615234375, -0.572000026702880859375, 0.02199999988079071044921875) * rough) + float4(1.0, 0.0425000004470348358154296875, 1.03999996185302734375, -0.039999999105930328369140625);
    float a = (fast::min(r.x * r.x, exp2((-9.27999973297119140625) * nv)) * r.x) + r.y;
    float2 ab = (float2(-1.03999996185302734375, 1.03999996185302734375) * a) + r.zw;
    return (f0 * ab.x) + float3(ab.y); }
fragment main0_out main0(main0_in in [[stage_in]], constant Moving& moving [[buffer(1)]], constant Frame& f [[buffer(0)]], const device LightGrid& _1102 [[buffer(3)]], const device Lights& _1125 [[buffer(2)]], texture2d<float> depthTex [[texture(3)]], texture2d<float> albedoTex [[texture(0)]], texture2d<float> normalTex [[texture(1)]], texture2d<float> surfaceTex [[texture(2)]], texture2d<float> aoTex [[texture(4)]], texture2d<float> mirrorTex [[texture(5)]], texture2d<float> glowTex [[texture(6)]], sampler depthTexSmplr [[sampler(3)]], sampler albedoTexSmplr [[sampler(0)]], sampler normalTexSmplr [[sampler(1)]], sampler surfaceTexSmplr [[sampler(2)]], sampler aoTexSmplr [[sampler(4)]], sampler mirrorTexSmplr [[sampler(5)]], sampler glowTexSmplr [[sampler(6)]]) {
    main0_out out = {};
    float depth = depthTex.sample(depthTexSmplr, in.uv).x;
    float2 ndc = float2((in.uv.x * 2.0) - 1.0, 1.0 - (in.uv.y * 2.0)) - f.jitter.xy;
    float3 ray = (f.fwd.xyz + ((f.right.xyz * ndc.x) * f.right.w)) + ((f.up.xyz * ndc.y) * f.up.w);
    if (depth <= 0.0) {
        float3 param = fast::normalize(ray);
        float param_1 = f.mood.z;
        out.o = float4(skyColor(param, param_1), 1.0);
        return out; }
    float3 p = f.eye.xyz + (ray * (0.300000011920928955078125 / depth));
    float3 v = -fast::normalize(ray);
    float4 A = albedoTex.sample(albedoTexSmplr, in.uv);
    float4 N = normalTex.sample(normalTexSmplr, in.uv);
    float4 S = surfaceTex.sample(surfaceTexSmplr, in.uv);
    float3 n = fast::normalize(N.xyz);
    float nv = fast::max(abs(dot(n, v)), 0.001000000047497451305389404296875);
    float rough = fast::max(S.x, 0.02999999932944774627685546875);
    float3 f0 = mix(float3(0.039999999105930328369140625), A.xyz, float3(S.y));
    float3 diff = A.xyz * (1.0 - S.y);
    float3 dx = dfdx(n);
    float3 dy = dfdy(n);
    float var = 0.25 * (dot(dx, dx) + dot(dy, dy));
    float param_2 = rough * rough;
    float param_3 = sq(param_2) + fast::min(2.0 * var, 0.180000007152557373046875);
    float ra = sqrt(sat(param_3));
    rough = sqrt(ra);
    bool isCar = N.w < (-0.5);
    float coat = S.w;
    float ao = fast::min(A.w, aoTex.sample(aoTexSmplr, in.uv).x);
    if (!isCar) {
        float3 param_4 = p;
        float3 param_5 = n;
        ao *= underCars(param_4, param_5, moving); }
    float3 param_6 = n;
    float param_7 = f.mood.z;
    float3 c = (diff * ambientLight(param_6, param_7)) * ao;
    int2 cell = int2(floor(p.xy / float2(f.grid.x)));
    int2 dims = int2(f.grid.yz);
    bool _1078 = all(cell >= int2(0));
    bool _1085;
    if (_1078) {
        _1085 = all(cell < dims); }
    else {
        _1085 = _1078; }
    if (_1085) {
        int i = (cell.y * dims.x) + cell.x;
        uint e = _1102.cells[i + 1];
        Light l;
        float _1191;
        for (uint k = _1102.cells[i]; k < e; k++) {
            l.pos = _1125.light[_1102.cells[k]].pos;
            l.color = _1125.light[_1102.cells[k]].color;
            l.dir = _1125.light[_1102.cells[k]].dir;
            Light param_8 = l;
            float3 param_9 = p;
            float3 param_10 = n;
            float3 param_11 = v;
            float param_12 = nv;
            float3 param_13 = diff;
            float3 param_14 = f0;
            float param_15 = rough;
            float3 got = shade(param_8, param_9, param_10, param_11, param_12, param_13, param_14, param_15);
            if (coat > 0.0500000007450580596923828125) {
                Light param_16 = l;
                float3 param_17 = p;
                float3 param_18 = n;
                float3 param_19 = v;
                float param_20 = nv;
                float3 param_21 = float3(0.0);
                float3 param_22 = float3(0.039999999105930328369140625);
                float param_23 = 0.070000000298023223876953125;
                got += (shade(param_16, param_17, param_18, param_19, param_20, param_21, param_22, param_23) * coat); }
            float3 param_24 = got;
            if (luma(param_24) > 9.9999997473787516355514526367188e-06) {
                if (isCar) {
                    _1191 = 1.0; }
                else {
                    float3 param_25 = p;
                    float3 param_26 = fast::normalize(l.pos.xyz - p);
                    _1191 = pastCars(param_25, param_26, moving); }
                c += ((got * mix(1.0, ao, 0.5)) * _1191); } } }
    Light param_27;
    for (int i_1 = 0; i_1 < int(moving.count.x); i_1++) {
        param_27.pos = moving.car[i_1].pos;
        param_27.color = moving.car[i_1].color;
        param_27.dir = moving.car[i_1].dir;
        float3 param_28 = p;
        float3 param_29 = n;
        float3 param_30 = v;
        float param_31 = nv;
        float3 param_32 = diff;
        float3 param_33 = f0;
        float param_34 = rough;
        c += shade(param_27, param_28, param_29, param_30, param_31, param_32, param_33, param_34); }
    float3 mirror = mirrorTex.sample(mirrorTexSmplr, in.uv).xyz;
    if (coat > 0.0500000007450580596923828125) {
        float fc = coat * (0.039999999105930328369140625 + (0.959999978542327880859375 * powr(1.0 - nv, 5.0)));
        float3 param_35 = reflect(-v, n);
        float param_36 = f.mood.z;
        float3 param_37 = f0;
        float param_38 = rough;
        float param_39 = nv;
        c = ((c + ((ambientLight(param_35, param_36) * envBrdf(param_37, param_38, param_39)) * ao)) * (1.0 - fc)) + (mirror * fc); }
    else {
        float3 param_40 = f0;
        float param_41 = rough;
        float param_42 = nv;
        c += ((mirror * envBrdf(param_40, param_41, param_42)) * mix(ao, 1.0, 0.4000000059604644775390625)); }
    c += glowTex.sample(glowTexSmplr, in.uv).xyz;
    float dist = length(p - f.eye.xyz);
    float3 way = -v;
    float slope = way.z * 0.01200000010430812835693359375;
    float _1349;
    if (abs(slope) > 9.9999997473787516355514526367188e-06) {
        _1349 = (1.0 - exp((-dist) * slope)) / slope; }
    else {
        _1349 = dist; }
    float thick = (f.mood.y * exp((-fast::max(f.eye.z, 0.0)) * 0.01200000010430812835693359375)) * _1349;
    float clear = exp(-thick);
    float3 param_43 = fast::normalize(float3(way.xy, (abs(way.z) * 0.60000002384185791015625) + 0.0199999995529651641845703125));
    float param_44 = f.mood.z;
    float3 air = (skyColor(param_43, param_44) * float3(0.7200000286102294921875, 0.7400000095367431640625, 0.819999992847442626953125)) + float3(0.02999999932944774627685546875, 0.02199999988079071044921875, 0.01400000043213367462158203125);
    out.o = float4(mix(air, c, float3(clear)), 1.0);
    return out;
}
