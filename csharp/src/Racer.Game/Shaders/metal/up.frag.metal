// up.frag 29de1ed4a47fd4b0 samplers=1 buffers=0 uniforms=1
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
    return src.sample(srcSmplr, (uv + (float2(x, y) * s.px.xy))).xyz; }
fragment main0_out main0(main0_in in [[stage_in]], constant Step& s [[buffer(0)]], texture2d<float> src [[texture(0)]], sampler srcSmplr [[sampler(0)]]) {
    main0_out out = {};
    float param = 0.0;
    float param_1 = 0.0;
    float param_2 = -1.0;
    float param_3 = 0.0;
    float param_4 = 1.0;
    float param_5 = 0.0;
    float param_6 = 0.0;
    float param_7 = -1.0;
    float param_8 = 0.0;
    float param_9 = 1.0;
    float param_10 = -1.0;
    float param_11 = -1.0;
    float param_12 = 1.0;
    float param_13 = -1.0;
    float param_14 = -1.0;
    float param_15 = 1.0;
    float param_16 = 1.0;
    float param_17 = 1.0;
    float3 c = (((((t(param, param_1, src, srcSmplr, in.uv, s) * 4.0) + ((((t(param_2, param_3, src, srcSmplr, in.uv, s) + t(param_4, param_5, src, srcSmplr, in.uv, s)) + t(param_6, param_7, src, srcSmplr, in.uv, s)) + t(param_8, param_9, src, srcSmplr, in.uv, s)) * 2.0)) + t(param_10, param_11, src, srcSmplr, in.uv, s)) + t(param_12, param_13, src, srcSmplr, in.uv, s)) + t(param_14, param_15, src, srcSmplr, in.uv, s)) + t(param_16, param_17, src, srcSmplr, in.uv, s);
    out.o = float4((c / float3(16.0)) * s.px.z, 1.0);
    return out;
}
