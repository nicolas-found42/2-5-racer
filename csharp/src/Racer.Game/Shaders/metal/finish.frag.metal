// finish.frag 7f8d463809455cd4 samplers=2 buffers=0 uniforms=1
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
float luma(thread const float3& c) {
    return dot(c, float3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875)); }
static inline __attribute__((always_inline))
float3 sat(thread const float3& x) {
    return fast::clamp(x, float3(0.0), float3(1.0)); }
static inline __attribute__((always_inline))
float3 agx(thread float3& c) {
    c = float3x3(float3(0.842479050159454345703125, 0.0423282422125339508056640625, 0.0423756539821624755859375), float3(0.0784336030483245849609375, 0.87846863269805908203125, 0.0784336030483245849609375), float3(0.079223744571208953857421875, 0.07916612923145294189453125, 0.8791429996490478515625)) * c;
    c = fast::clamp((log2(fast::max(c, float3(1.0000000133514319600180897396058e-10))) + float3(12.47393035888671875)) / float3(16.4999980926513671875), float3(0.0), float3(1.0));
    float3 x2 = c * c;
    float3 x4 = x2 * x2;
    c = (((((((x4 * 15.5) * x2) - ((x4 * 40.1399993896484375) * c)) + (x4 * 31.95999908447265625)) - ((x2 * 6.868000030517578125) * c)) + (x2 * 0.4298000037670135498046875)) + (c * 0.119099996984004974365234375)) - float3(0.002319999970495700836181640625);
    c = powr(fast::max(c, float3(0.0)), float3(1.2200000286102294921875));
    float3 param = c;
    float3 param_1 = c;
    c = float3(luma(param)) + ((c - float3(luma(param_1))) * 1.2400000095367431640625);
    float3 param_2 = float3x3(float3(1.19687902927398681640625, -0.0528968535363674163818359375, -0.0529716350138187408447265625), float3(-0.0980208814144134521484375, 1.1519031524658203125, -0.098043449223041534423828125), float3(-0.099029742181301116943359375, -0.098961174488067626953125, 1.1510736942291259765625)) * c;
    return sat(param_2); }
static inline __attribute__((always_inline))
float ign(thread float2& p, thread const float& frame) {
    p += float2(5.588237762451171875 * mod(frame, 64.0));
    return fract(52.98291778564453125 * fract(dot(p, float2(0.067110560834407806396484375, 0.005837149918079376220703125)))); }
fragment main0_out main0(main0_in in [[stage_in]], constant Frame& f [[buffer(0)]], texture2d<float> hdrTex [[texture(0)]], texture2d<float> bloomTex [[texture(1)]], sampler hdrTexSmplr [[sampler(0)]], sampler bloomTexSmplr [[sampler(1)]], float4 gl_FragCoord [[position]]) {
    main0_out out = {};
    float2 q = in.uv - float2(0.5);
    float3 c = hdrTex.sample(hdrTexSmplr, in.uv).xyz;
    c = mix(c, bloomTex.sample(bloomTexSmplr, in.uv).xyz, float3(0.054999999701976776123046875));
    c *= f.fwd.w;
    c *= (1.0 - (0.319999992847442626953125 * smoothstep(0.180000007152557373046875, 0.75, dot(q, q) * 1.7000000476837158203125)));
    float3 param = c;
    float3 _223 = agx(param);
    c = _223;
    float2 param_1 = gl_FragCoord.xy;
    float param_2 = f.grid.w;
    float _233 = ign(param_1, param_2);
    c += float3((_233 - 0.5) / 255.0);
    out.o = float4(c, 1.0);
    return out;
}
