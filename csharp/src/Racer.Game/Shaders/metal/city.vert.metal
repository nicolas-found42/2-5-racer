// city.vert ed45439d124bc508 samplers=0 buffers=0 uniforms=1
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
    float3 pos [[user(locn0)]];
    float3 normal [[user(locn1)]];
    float2 uv [[user(locn2)]];
    uint4 mat [[user(locn3)]];
    float4 color [[user(locn4)]];
    float4 now [[user(locn5)]];
    float4 before [[user(locn6)]];
    float4 gl_Position [[position]]; };
struct main0_in {
    float3 inPos [[attribute(0)]];
    float4 inNormal [[attribute(1)]];
    float2 inUv [[attribute(2)]];
    uint4 inMat [[attribute(3)]];
    float4 inColor [[attribute(4)]]; };
static inline __attribute__((always_inline))
float4 clipFrom(thread const float3& v, thread const float3& r, thread const float3& u, thread const float3& n, thread const float& tx, thread const float& ty, thread const float2& jit) {
    float w = dot(v, n);
    return float4((dot(v, r) / tx) + (jit.x * w), (dot(v, u) / ty) + (jit.y * w), 0.300000011920928955078125, w); }
vertex main0_out main0(main0_in in [[stage_in]], constant Frame& f [[buffer(0)]]) {
    main0_out out = {};
    out.pos = in.inPos;
    out.normal = in.inNormal.xyz;
    out.uv = in.inUv;
    out.mat = in.inMat;
    out.color = in.inColor;
    float3 v = in.inPos - f.eye.xyz;
    float3 p = in.inPos - f.pEye.xyz;
    float3 param = v;
    float3 param_1 = f.right.xyz;
    float3 param_2 = f.up.xyz;
    float3 param_3 = f.fwd.xyz;
    float param_4 = f.right.w;
    float param_5 = f.up.w;
    float2 param_6 = float2(0.0);
    out.now = clipFrom(param, param_1, param_2, param_3, param_4, param_5, param_6);
    float3 param_7 = p;
    float3 param_8 = f.pRight.xyz;
    float3 param_9 = f.pUp.xyz;
    float3 param_10 = f.pFwd.xyz;
    float param_11 = f.pRight.w;
    float param_12 = f.pUp.w;
    float2 param_13 = float2(0.0);
    out.before = clipFrom(param_7, param_8, param_9, param_10, param_11, param_12, param_13);
    out.gl_Position = out.now + float4(f.jitter.xy * out.now.w, 0.0, 0.0);
    return out;
}
