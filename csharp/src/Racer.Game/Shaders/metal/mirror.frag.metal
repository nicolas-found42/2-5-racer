// mirror.frag cbb201e631bce9f2 samplers=4 buffers=0 uniforms=1
#pragma clang diagnostic ignored "-Wmissing-prototypes"
#include <metal_stdlib>
#include <simd/simd.h>
using namespace metal;
// Implementation of the GLSL mod() function, which is slightly different than Metal fmod()
template<typename Tx, typename Ty>
inline Tx mod(Tx x, Ty y) {
    return x - y * floor(x / y); }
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
struct main0_out {
    float4 o [[color(0)]]; };
struct main0_in {
    float2 uv [[user(locn0)]]; };
static inline __attribute__((always_inline))
float depthAt(thread const float2& uv, texture2d<float> depthTex, sampler depthTexSmplr) {
    return depthTex.sample(depthTexSmplr, uv, level(0.0)).x; }
static inline __attribute__((always_inline))
float3 rayAt(thread const float2& uv, constant Frame& f) {
    float2 ndc = float2((uv.x * 2.0) - 1.0, 1.0 - (uv.y * 2.0)) - f.jitter.xy;
    return (f.fwd.xyz + ((f.right.xyz * ndc.x) * f.right.w)) + ((f.up.xyz * ndc.y) * f.up.w); }
static inline __attribute__((always_inline))
float metres(thread const float& depth) {
    return 0.300000011920928955078125 / fast::max(depth, 9.9999999747524270787835121154785e-07); }
static inline __attribute__((always_inline))
float ign(thread float2& p, thread const float& frame) {
    p += float2(5.588237762451171875 * mod(frame, 64.0));
    return fract(52.98291778564453125 * fract(dot(p, float2(0.067110560834407806396484375, 0.005837149918079376220703125)))); }
static inline __attribute__((always_inline))
float3 sampleHalf(thread const float3& ve, thread const float& a, thread const float2& u) {
    float3 vh = fast::normalize(float3(ve.xy * a, ve.z));
    float l = dot(vh.xy, vh.xy);
    float3 _421;
    if (l > 1.0000000116860974230803549289703e-07) {
        _421 = float3(-vh.y, vh.x, 0.0) / float3(sqrt(l)); }
    else {
        _421 = float3(1.0, 0.0, 0.0); }
    float3 t1 = _421;
    float3 t2 = cross(vh, t1);
    float r = sqrt(u.x);
    float phi = 6.283185482025146484375 * u.y;
    float x = r * cos(phi);
    float y = r * sin(phi);
    float s = 0.5 * (1.0 + vh.z);
    y = ((1.0 - s) * sqrt(fast::max(0.0, 1.0 - (x * x)))) + (s * y);
    float3 nh = ((t1 * x) + (t2 * y)) + (vh * sqrt(fast::max(0.0, (1.0 - (x * x)) - (y * y))));
    return fast::normalize(float3(nh.xy * a, fast::max(9.9999997473787516355514526367188e-05, nh.z))); }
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
float4 clipFrom(thread const float3& v, thread const float3& r, thread const float3& u, thread const float3& n, thread const float& tx, thread const float& ty, thread const float2& jit) {
    float w = dot(v, n);
    return float4((dot(v, r) / tx) + (jit.x * w), (dot(v, u) / ty) + (jit.y * w), 0.300000011920928955078125, w); }
static inline __attribute__((always_inline))
float3 toScreen(thread const float3& p, constant Frame& f) {
    float3 param = p - f.eye.xyz;
    float3 param_1 = f.right.xyz;
    float3 param_2 = f.up.xyz;
    float3 param_3 = f.fwd.xyz;
    float param_4 = f.right.w;
    float param_5 = f.up.w;
    float2 param_6 = f.jitter.xy;
    float4 c = clipFrom(param, param_1, param_2, param_3, param_4, param_5, param_6);
    return float3(((c.x / c.w) * 0.5) + 0.5, 0.5 - ((c.y / c.w) * 0.5), c.w); }
static inline __attribute__((always_inline))
float3 toLastScreen(thread const float3& p, constant Frame& f) {
    float3 param = p - f.pEye.xyz;
    float3 param_1 = f.pRight.xyz;
    float3 param_2 = f.pUp.xyz;
    float3 param_3 = f.pFwd.xyz;
    float param_4 = f.pRight.w;
    float param_5 = f.pUp.w;
    float2 param_6 = float2(0.0);
    float4 c = clipFrom(param, param_1, param_2, param_3, param_4, param_5, param_6);
    return float3(((c.x / c.w) * 0.5) + 0.5, 0.5 - ((c.y / c.w) * 0.5), c.w); }
fragment main0_out main0(main0_in in [[stage_in]], constant Frame& f [[buffer(0)]], texture2d<float> depthTex [[texture(0)]], texture2d<float> surfaceTex [[texture(2)]], texture2d<float> normalTex [[texture(1)]], texture2d<float> lastTex [[texture(3)]], sampler depthTexSmplr [[sampler(0)]], sampler surfaceTexSmplr [[sampler(2)]], sampler normalTexSmplr [[sampler(1)]], sampler lastTexSmplr [[sampler(3)]], float4 gl_FragCoord [[position]]) {
    main0_out out = {};
    float2 param = in.uv;
    float d0 = depthAt(param, depthTex, depthTexSmplr);
    if (d0 <= 0.0) {
        out.o = float4(0.0);
        return out; }
    float4 S = surfaceTex.sample(surfaceTexSmplr, in.uv);
    float3 n = fast::normalize(normalTex.sample(normalTexSmplr, in.uv).xyz);
    float2 param_1 = in.uv;
    float3 ray = rayAt(param_1, f);
    float param_2 = d0;
    float3 p = f.eye.xyz + (ray * metres(param_2));
    float3 v = -fast::normalize(ray);
    float _561;
    if (S.w > 0.0) {
        _561 = 0.039999999105930328369140625; }
    else {
        _561 = S.x; }
    float rough = _561;
    float2 param_3 = gl_FragCoord.xy;
    float param_4 = f.grid.w;
    float _579 = ign(param_3, param_4);
    float2 param_5 = gl_FragCoord.yx + float2(47.0);
    float param_6 = f.grid.w + 11.0;
    float _590 = ign(param_5, param_6);
    float2 u = float2(_579, _590);
    u.x *= 0.85000002384185791015625;
    float3 _603;
    if (abs(n.z) < 0.9900000095367431640625) {
        _603 = cross(n, float3(0.0, 0.0, 1.0)); }
    else {
        _603 = cross(n, float3(1.0, 0.0, 0.0)); }
    float3 t = fast::normalize(_603);
    float3 b = cross(n, t);
    float3 param_7 = float3(dot(v, t), dot(v, b), fast::max(dot(v, n), 0.0199999995529651641845703125));
    float param_8 = rough * rough;
    float2 param_9 = u;
    float3 h = sampleHalf(param_7, param_8, param_9);
    float3 r = reflect(-v, ((t * h.x) + (b * h.y)) + (n * h.z));
    if (dot(r, n) < 0.00999999977648258209228515625) {
        r = fast::normalize(r - (n * (dot(r, n) - 0.0199999995529651641845703125))); }
    float param_10 = (r.z * 2.5) + 0.3499999940395355224609375;
    float open = sat(param_10);
    float3 param_11 = fast::normalize(float3(r.xy, (abs(r.z) * 0.800000011920928955078125) + 0.039999999105930328369140625));
    float param_12 = f.mood.z;
    float3 sky = skyColor(param_11, param_12) * mix(0.3499999940395355224609375, 1.0, open);
    float3 c = sky;
    float hit = 0.0;
    if (rough < 0.62000000476837158203125) {
        float param_13 = rough * 2.0;
        float reach = mix(140.0, 25.0, sat(param_13));
        float along = dot(r, f.fwd.xyz);
        float param_14 = d0;
        float z0 = metres(param_14);
        if (along < 0.0) {
            reach = fast::min(reach, (z0 - 0.449999988079071044921875) / (-along)); }
        float3 param_15 = p + (n * (0.00999999977648258209228515625 + (z0 * 0.00120000005699694156646728515625)));
        float3 a = toScreen(param_15, f);
        float3 param_16 = p + (r * reach);
        float3 e = toScreen(param_16, f);
        float ia = 1.0 / a.z;
        float ie = 1.0 / e.z;
        float2 span = e.xy - a.xy;
        float px = fast::max(abs(span.x) * f.size.x, abs(span.y) * f.size.y);
        float jit = fract((u.y * 3.7000000476837158203125) + u.x);
        float last = 0.0;
        float k = 0.0;
        bool found = false;
        float prevZ = a.z;
        for (float i = 0.0; i < 44.0; i += 1.0) {
            k = powr((i + jit) / 44.0, 1.60000002384185791015625);
            float2 q = a.xy + (span * k);
            bool _832 = any(q < float2(0.0));
            bool _840;
            if (!_832) {
                _840 = any(q > float2(1.0)); }
            else {
                _840 = _832; }
            if (_840) {
                break; }
            float z = 1.0 / mix(ia, ie, k);
            float2 param_17 = q;
            float dz = depthAt(param_17, depthTex, depthTexSmplr);
            float param_18 = dz;
            float sz = metres(param_18);
            float thick = (0.25 + (abs(z - prevZ) * 1.2000000476837158203125)) + (sz * 0.00999999977648258209228515625);
            bool _875 = (dz > 0.0) && (z > sz);
            bool _883;
            if (_875) {
                _883 = (z - sz) < thick; }
            else {
                _883 = _875; }
            if (_883) {
                found = true;
                break; }
            last = k;
            prevZ = z; }
        if (found) {
            for (int i_1 = 0; i_1 < 5; i_1++) {
                float m = 0.5 * (last + k);
                float2 q_1 = a.xy + (span * m);
                float2 param_19 = q_1;
                float param_20 = depthAt(param_19, depthTex, depthTexSmplr);
                if ((1.0 / mix(ia, ie, m)) > metres(param_20)) {
                    k = m; }
                else {
                    last = m; } }
            float2 q_2 = a.xy + (span * k);
            float2 param_21 = q_2;
            float dq = depthAt(param_21, depthTex, depthTexSmplr);
            float2 param_22 = q_2;
            float param_23 = dq;
            float3 at = f.eye.xyz + (rayAt(param_22, f) * metres(param_23));
            float3 param_24 = at;
            float3 s = toLastScreen(param_24, f);
            float4 _963 = normalTex.sample(normalTexSmplr, q_2);
            bool _968 = dot(fast::normalize(_963.xyz), r) < 0.25;
            bool _975;
            if (_968) {
                _975 = all(s.xy > float2(0.0)); }
            else {
                _975 = _968; }
            bool _982;
            if (_975) {
                _982 = all(s.xy < float2(1.0)); }
            else {
                _982 = _975; }
            if (_982) {
                float2 edge = fast::min(q_2, float2(1.0) - q_2);
                float param_25 = fast::min(edge.x * 12.0, edge.y * 10.0);
                hit = sat(param_25);
                float3 seen = lastTex.sample(lastTexSmplr, s.xy, level(0.0)).xyz;
                c = mix(sky, fast::min(seen, float3(12.0)), float3(hit)); } } }
    out.o = float4(c, hit);
    return out;
}
