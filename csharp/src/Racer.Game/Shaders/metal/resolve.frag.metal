// resolve.frag 5dbf6057951884fa samplers=4 buffers=0 uniforms=1
#pragma clang diagnostic ignored "-Wmissing-prototypes"
#include <metal_stdlib>
#include <simd/simd.h>
using namespace metal;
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
float luma(thread const float3& c) {
    return dot(c, float3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875)); }
static inline __attribute__((always_inline))
float3 squeeze(thread const float3& c) {
    float3 param = c;
    return c / float3(1.0 + luma(param)); }
static inline __attribute__((always_inline))
float3 toY(thread const float3& c) {
    return float3(dot(c, float3(0.25, 0.5, 0.25)), dot(c, float3(0.5, 0.0, -0.5)), dot(c, float3(-0.25, 0.5, -0.25))); }
static inline __attribute__((always_inline))
float4 clipFrom(thread const float3& v, thread const float3& r, thread const float3& u, thread const float3& n, thread const float& tx, thread const float& ty, thread const float2& jit) {
    float w = dot(v, n);
    return float4((dot(v, r) / tx) + (jit.x * w), (dot(v, u) / ty) + (jit.y * w), 0.300000011920928955078125, w); }
static inline __attribute__((always_inline))
float3 fromY(thread const float3& c) {
    return float3((c.x + c.y) - c.z, c.x + c.z, (c.x - c.y) - c.z); }
static inline __attribute__((always_inline))
float3 expand(thread const float3& c) {
    float3 param = c;
    return c / float3(fast::max(1.0 - luma(param), 9.9999997473787516355514526367188e-05)); }
static inline __attribute__((always_inline))
float sat(thread const float& x) {
    return fast::clamp(x, 0.0, 1.0); }
static inline __attribute__((always_inline))
float3 history(thread const float2& q, constant Frame& f, texture2d<float> lastTex, sampler lastTexSmplr) {
    float2 s = q * f.size.xy;
    float2 i = floor(s - float2(0.5)) + float2(0.5);
    float2 t = s - i;
    float2 t2 = t * t;
    float2 t3 = t2 * t;
    float2 w0 = t2 - ((t3 + t) * 0.5);
    float2 w1 = ((t3 * 1.5) - (t2 * 2.5)) + float2(1.0);
    float2 w3 = (t3 - t2) * 0.5;
    float2 w2 = ((float2(1.0) - w0) - w1) - w3;
    float2 w12 = w1 + w2;
    float2 a = (i - float2(1.0)) * f.size.zw;
    float2 b = (i + (w2 / w12)) * f.size.zw;
    float2 c = (i + float2(2.0)) * f.size.zw;
    float4 _342 = ((((float4(lastTex.sample(lastTexSmplr, float2(b.x, a.y)).xyz, 1.0) * (w12.x * w0.y)) + (float4(lastTex.sample(lastTexSmplr, float2(a.x, b.y)).xyz, 1.0) * (w0.x * w12.y))) + (float4(lastTex.sample(lastTexSmplr, b).xyz, 1.0) * (w12.x * w12.y))) + (float4(lastTex.sample(lastTexSmplr, float2(c.x, b.y)).xyz, 1.0) * (w3.x * w12.y))) + (float4(lastTex.sample(lastTexSmplr, float2(b.x, c.y)).xyz, 1.0) * (w12.x * w3.y));
    float4 r = _342;
    return fast::max(r.xyz / float3(r.w), float3(0.0)); }
fragment main0_out main0(main0_in in [[stage_in]], constant Frame& f [[buffer(0)]], texture2d<float> lastTex [[texture(1)]], texture2d<float> nowTex [[texture(0)]], texture2d<float> depthTex [[texture(3)]], texture2d<float> motionTex [[texture(2)]], sampler lastTexSmplr [[sampler(1)]], sampler nowTexSmplr [[sampler(0)]], sampler depthTexSmplr [[sampler(3)]], sampler motionTexSmplr [[sampler(2)]]) {
    main0_out out = {};
    float2 px = f.size.zw;
    float2 near_ = in.uv;
    float dn = -1.0;
    float3 m1 = float3(0.0);
    float3 m2 = float3(0.0);
    float3 here = float3(0.0);
    float3 lo = float3(1000000000.0);
    float3 hi = float3(-1000000000.0);
    for (int y = -1; y <= 1; y++) {
        for (int x = -1; x <= 1; x++) {
            float2 q = in.uv + (float2(float(x), float(y)) * px);
            float3 param = nowTex.sample(nowTexSmplr, q).xyz;
            float3 param_1 = squeeze(param);
            float3 c = toY(param_1);
            if ((x == 0) && (y == 0)) {
                here = c; }
            m1 += c;
            m2 += (c * c);
            lo = fast::min(lo, c);
            hi = fast::max(hi, c);
            float d = depthTex.sample(depthTexSmplr, q).x;
            if (d > dn) {
                dn = d;
                near_ = q; } } }
    float2 from = in.uv + motionTex.sample(motionTexSmplr, near_).xy;
    if (dn <= 0.0) {
        float2 ndc = float2((in.uv.x * 2.0) - 1.0, 1.0 - (in.uv.y * 2.0));
        float3 r = (f.fwd.xyz + ((f.right.xyz * ndc.x) * f.right.w)) + ((f.up.xyz * ndc.y) * f.up.w);
        float3 param_2 = r;
        float3 param_3 = f.pRight.xyz;
        float3 param_4 = f.pUp.xyz;
        float3 param_5 = f.pFwd.xyz;
        float param_6 = f.pRight.w;
        float param_7 = f.pUp.w;
        float2 param_8 = float2(0.0);
        float4 c_1 = clipFrom(param_2, param_3, param_4, param_5, param_6, param_7, param_8);
        from = float2(((c_1.x / c_1.w) * 0.5) + 0.5, 0.5 - ((c_1.y / c_1.w) * 0.5)); }
    bool _549 = f.mood.w > 0.5;
    bool _557;
    if (!_549) {
        _557 = any(from < float2(0.0)); }
    else {
        _557 = _549; }
    bool _565;
    if (!_557) {
        _565 = any(from > float2(1.0)); }
    else {
        _565 = _557; }
    if (_565) {
        float3 param_9 = here;
        float3 param_10 = fromY(param_9);
        out.o = float4(expand(param_10), 1.0);
        return out; }
    m1 /= float3(9.0);
    float3 dev = sqrt(fast::max((m2 / float3(9.0)) - (m1 * m1), float3(0.0)));
    float moved = length((from - in.uv) * f.size.xy);
    float param_11 = moved * 0.100000001490116119384765625;
    float gamma = mix(1.60000002384185791015625, 1.0, sat(param_11));
    float2 param_12 = from;
    float3 param_13 = history(param_12, f, lastTex, lastTexSmplr);
    float3 param_14 = squeeze(param_13);
    float3 old = toY(param_14);
    float3 a = fast::max(lo, m1 - (dev * gamma));
    float3 b = fast::min(hi, m1 + (dev * gamma));
    float3 mid = (a + b) * 0.5;
    float3 ext = ((b - a) * 0.5) + float3(9.9999997473787516355514526367188e-05);
    float3 d_1 = (old - mid) / ext;
    float k = fast::max(abs(d_1.x), fast::max(abs(d_1.y), abs(d_1.z)));
    if (k > 1.0) {
        old = mid + ((old - mid) / float3(k)); }
    float param_15 = moved * 0.0500000007450580596923828125;
    float w = mix(0.0599999986588954925537109375, 0.1599999964237213134765625, sat(param_15));
    float3 param_16 = mix(old, here, float3(w));
    float3 param_17 = fromY(param_16);
    out.o = float4(expand(param_17), 1.0);
    return out;
}
