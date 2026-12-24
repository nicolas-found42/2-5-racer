// full.vert 0d22c8e0a07e0515 samplers=0 buffers=0 uniforms=0
#include <metal_stdlib>
#include <simd/simd.h>
using namespace metal;
struct main0_out {
    float2 uv [[user(locn0)]];
    float4 gl_Position [[position]]; };
vertex main0_out main0(uint gl_VertexIndex [[vertex_id]]) {
    main0_out out = {};
    out.uv = float2(float((int(gl_VertexIndex) << 1) & 2), float(int(gl_VertexIndex) & 2));
    out.gl_Position = float4((out.uv.x * 2.0) - 1.0, 1.0 - (out.uv.y * 2.0), 0.0, 1.0);
    return out;
}
