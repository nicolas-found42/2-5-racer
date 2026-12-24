// ao.frag e96b185f62123dc6 samplers=2 buffers=0 uniforms=1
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
    float o [[color(0)]]; };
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
float hash12(thread const float2& p) {
    float3 q = fract(p.xyx * 0.103100001811981201171875);
    q += float3(dot(q, q.yzx + float3(33.3300018310546875)));
    return fract((q.x + q.y) * q.z); }
static inline __attribute__((always_inline))
float sat(thread const float& x) {
    return fast::clamp(x, 0.0, 1.0); }
static inline __attribute__((always_inline))
float sq(thread const float& x) {
    return x * x; }
fragment main0_out main0(main0_in in [[stage_in]], constant Frame& f [[buffer(0)]], texture2d<float> depthTex [[texture(0)]], texture2d<float> normalTex [[texture(1)]], sampler depthTexSmplr [[sampler(0)]], sampler normalTexSmplr [[sampler(1)]], float4 gl_FragCoord [[position]]) {
    main0_out out = {};
    float2 param = in.uv;
    float d0 = depthAt(param, depthTex, depthTexSmplr);
    if (d0 <= 0.0) {
        out.o = 1.0;
        return out; }
    float2 param_1 = in.uv;
    float param_2 = d0;
    float3 p = rayAt(param_1, f) * metres(param_2);
    float3 v = -fast::normalize(p);
    float3 n = fast::normalize(normalTex.sample(normalTexSmplr, in.uv).xyz);
    float param_3 = d0;
    float z = metres(param_3);
    float radius = 2.2000000476837158203125;
    float reach = fast::min((radius / (z * f.up.w)) * 0.5, 0.1599999964237213134765625);
    if ((reach * f.size.y) < 1.5) {
        out.o = 1.0;
        return out; }
    float2 param_4 = gl_FragCoord.xy;
    float param_5 = f.grid.w;
    float _238 = ign(param_4, param_5);
    float turn = _238;
    float2 param_6 = gl_FragCoord.xy + float2(f.grid.w);
    float shift = fract((turn * 7.0) + hash12(param_6));
    float sum = 0.0;
    float2 _392;
    for (int s = 0; s < 2; s++) {
        float a = ((float(s) + turn) * 3.1415927410125732421875) / 2.0;
        float2 dir = float2(cos(a), sin(a));
        float3 dirW = (f.right.xyz * dir.x) - (f.up.xyz * dir.y);
        float3 ortho = dirW - (v * dot(dirW, v));
        float3 axis = fast::normalize(cross(ortho, v));
        float3 pn = n - (axis * dot(n, axis));
        float len = length(pn);
        float param_7 = dot(pn, v) / fast::max(len, 9.9999997473787516355514526367188e-05);
        float cosN = sat(param_7);
        float gamma = sign(dot(ortho, pn)) * acos(cosN);
        float low0 = cos(gamma + 1.57079637050628662109375);
        float low1 = cos(gamma - 1.57079637050628662109375);
        float h0 = low0;
        float h1 = low1;
        for (int k = 0; k < 5; k++) {
            float t = (float(k) + shift) / 5.0;
            t = (t * t) + 0.0040000001899898052215576171875;
            float2 off = ((dir * t) * reach) * float2(f.size.y / f.size.x, 1.0);
            for (int side = 0; side < 2; side++) {
                if (side == 0) {
                    _392 = in.uv + off; }
                else {
                    _392 = in.uv - off; }
                float2 q = _392;
                float2 param_8 = q;
                float dq = depthAt(param_8, depthTex, depthTexSmplr);
                if (dq <= 0.0) {
                    continue; }
                float2 param_9 = q;
                float param_10 = dq;
                float3 w = (rayAt(param_9, f) * metres(param_10)) - p;
                float l = length(w);
                float c = dot(w / float3(l), v);
                float param_11 = l / radius;
                float param_12 = 1.0 - sq(param_11);
                float keep = sat(param_12);
                if (side == 0) {
                    h1 = fast::max(h1, mix(low1, c, keep)); }
                else {
                    h0 = fast::max(h0, mix(low0, c, keep)); } } }
        float a0 = -acos(fast::clamp(h0, -1.0, 1.0));
        float a1 = acos(fast::clamp(h1, -1.0, 1.0));
        float i0 = ((cosN + ((2.0 * a0) * sin(gamma))) - cos((2.0 * a0) - gamma)) * 0.25;
        float i1 = ((cosN + ((2.0 * a1) * sin(gamma))) - cos((2.0 * a1) - gamma)) * 0.25;
        sum += (len * (i0 + i1)); }
    float param_13 = sum / 2.0;
    out.o = powr(sat(param_13), 1.35000002384185791015625);
    return out;
}
