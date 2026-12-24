// down.frag 1737eb6ca9311650 samplers=1 buffers=0 uniforms=1
#pragma clang diagnostic ignored "-Wmissing-prototypes"
#include <metal_stdlib>
#include <simd/simd.h>
using namespace metal;
struct Step {
    float4 px; };
struct main0_out {
    float4 o [[color(0)]]; };
struct main0_in {
    float2 uv [[user(locn0)]]; };
static inline __attribute__((always_inline))
float3 t(thread const float& x, thread const float& y, texture2d<float> src, sampler srcSmplr, thread float2& uv, constant Step& s) {
    float3 c = src.sample(srcSmplr, (uv + (float2(x, y) * s.px.xy))).xyz;
    float3 _69;
    if (s.px.z > 0.5) {
        _69 = fast::min(c, float3(60.0)); }
    else {
        _69 = c; }
    return _69; }
static inline __attribute__((always_inline))
float luma(thread const float3& c) {
    return dot(c, float3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875)); }
static inline __attribute__((always_inline))
float3 box(thread const float3& a, thread const float3& b, thread const float3& c, thread const float3& d, constant Step& s) {
    if (s.px.z < 0.5) {
        return (((a + b) + c) + d) * 0.25; }
    float3 param = a;
    float wa = 1.0 / (1.0 + luma(param));
    float3 param_1 = b;
    float wb = 1.0 / (1.0 + luma(param_1));
    float3 param_2 = c;
    float wc = 1.0 / (1.0 + luma(param_2));
    float3 param_3 = d;
    float wd = 1.0 / (1.0 + luma(param_3));
    return ((((a * wa) + (b * wb)) + (c * wc)) + (d * wd)) / float3(((wa + wb) + wc) + wd); }
fragment main0_out main0(main0_in in [[stage_in]], constant Step& s [[buffer(0)]], texture2d<float> src [[texture(0)]], sampler srcSmplr [[sampler(0)]]) {
    main0_out out = {};
    float param = -2.0;
    float param_1 = -2.0;
    float3 a = t(param, param_1, src, srcSmplr, in.uv, s);
    float param_2 = 0.0;
    float param_3 = -2.0;
    float3 b = t(param_2, param_3, src, srcSmplr, in.uv, s);
    float param_4 = 2.0;
    float param_5 = -2.0;
    float3 c = t(param_4, param_5, src, srcSmplr, in.uv, s);
    float param_6 = -2.0;
    float param_7 = 0.0;
    float3 d = t(param_6, param_7, src, srcSmplr, in.uv, s);
    float param_8 = 0.0;
    float param_9 = 0.0;
    float3 e = t(param_8, param_9, src, srcSmplr, in.uv, s);
    float param_10 = 2.0;
    float param_11 = 0.0;
    float3 g = t(param_10, param_11, src, srcSmplr, in.uv, s);
    float param_12 = -2.0;
    float param_13 = 2.0;
    float3 h = t(param_12, param_13, src, srcSmplr, in.uv, s);
    float param_14 = 0.0;
    float param_15 = 2.0;
    float3 i = t(param_14, param_15, src, srcSmplr, in.uv, s);
    float param_16 = 2.0;
    float param_17 = 2.0;
    float3 j = t(param_16, param_17, src, srcSmplr, in.uv, s);
    float param_18 = -1.0;
    float param_19 = -1.0;
    float3 k = t(param_18, param_19, src, srcSmplr, in.uv, s);
    float param_20 = 1.0;
    float param_21 = -1.0;
    float3 l = t(param_20, param_21, src, srcSmplr, in.uv, s);
    float param_22 = -1.0;
    float param_23 = 1.0;
    float3 m = t(param_22, param_23, src, srcSmplr, in.uv, s);
    float param_24 = 1.0;
    float param_25 = 1.0;
    float3 n = t(param_24, param_25, src, srcSmplr, in.uv, s);
    float3 param_26 = k;
    float3 param_27 = l;
    float3 param_28 = m;
    float3 param_29 = n;
    float3 param_30 = a;
    float3 param_31 = b;
    float3 param_32 = d;
    float3 param_33 = e;
    float3 param_34 = b;
    float3 param_35 = c;
    float3 param_36 = e;
    float3 param_37 = g;
    float3 param_38 = d;
    float3 param_39 = e;
    float3 param_40 = h;
    float3 param_41 = i;
    float3 param_42 = e;
    float3 param_43 = g;
    float3 param_44 = i;
    float3 param_45 = j;
    out.o = float4((box(param_26, param_27, param_28, param_29, s) * 0.5) + ((((box(param_30, param_31, param_32, param_33, s) + box(param_34, param_35, param_36, param_37, s)) + box(param_38, param_39, param_40, param_41, s)) + box(param_42, param_43, param_44, param_45, s)) * 0.125), 1.0);
    return out;
}
