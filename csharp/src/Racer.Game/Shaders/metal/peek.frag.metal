// peek.frag 73850e89080f46f6 samplers=1 buffers=0 uniforms=0
#include <metal_stdlib>
#include <simd/simd.h>
using namespace metal;
struct main0_out {
    float o [[color(0)]]; };
struct main0_in {
    float2 uv [[user(locn0)]]; };
fragment main0_out main0(main0_in in [[stage_in]], texture2d<float> depthTex [[texture(0)]], sampler depthTexSmplr [[sampler(0)]]) {
    main0_out out = {};
    out.o = depthTex.sample(depthTexSmplr, in.uv).x / 2.25;
    return out;
}
