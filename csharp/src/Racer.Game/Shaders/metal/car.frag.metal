// car.frag 20a91cc3783ccc1d samplers=2 buffers=0 uniforms=2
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
struct Look {
    float4 look; };
struct main0_out {
    float4 oAlbedo [[color(0)]];
    float4 oNormal [[color(1)]];
    float4 oSurface [[color(2)]];
    float4 oGlow [[color(3)]];
    float2 oMotion [[color(4)]]; };
struct main0_in {
    float3 pos [[user(locn0)]];
    float3 normal [[user(locn1)]];
    float2 uv [[user(locn2)]];
    float4 now [[user(locn3)]];
    float4 before [[user(locn4)]]; };
static inline __attribute__((always_inline))
float sat(thread const float& x) {
    return fast::clamp(x, 0.0, 1.0); }
static inline __attribute__((always_inline))
float3 turnHue(thread const float3& c, thread const float& turns) {
    float a = (turns * 2.0) * 3.1415927410125732421875;
    float3 k = float3(0.57735002040863037109375);
    return fast::max(((c * cos(a)) + (cross(k, c) * sin(a))) + ((k * dot(k, c)) * (1.0 - cos(a))), float3(0.0)); }
fragment main0_out main0(main0_in in [[stage_in]], constant Frame& f [[buffer(0)]], constant Look& l [[buffer(1)]], texture2d<float> colorTex [[texture(0)]], texture2d<float> materialTex [[texture(1)]], sampler colorTexSmplr [[sampler(0)]], sampler materialTexSmplr [[sampler(1)]]) {
    main0_out out = {};
    float4 c = colorTex.sample(colorTexSmplr, in.uv);
    float4 m = materialTex.sample(materialTexSmplr, in.uv);
    if (c.w < 0.5) {
        discard_fragment(); }
    float3 v = fast::normalize(f.eye.xyz - in.pos);
    float3 n = fast::normalize(in.normal);
    if (dot(n, v) < (-0.20000000298023223876953125)) {
        n = -n; }
    float param = dot(n, v);
    float graze = 1.0 - sat(param);
    int finish = int(l.look.x);
    bool _136 = m.z > 0.89999997615814208984375;
    bool _143;
    if (_136) {
        _143 = m.w < 0.039999999105930328369140625; }
    else {
        _143 = _136; }
    if (_143) {
        if (finish == 7) {
            float3 param_1 = c.xyz;
            float param_2 = graze * 0.449999988079071044921875;
            float3 _158 = turnHue(param_1, param_2);
            c.x = _158.x;
            c.y = _158.y;
            c.z = _158.z; }
        else {
            if (finish == 2) {
                float4 _172 = c;
                float3 param_3 = c.xyz;
                float param_4 = 0.100000001490116119384765625;
                float3 _186 = mix(_172.xyz, turnHue(param_3, param_4) * 1.25, float3(graze * graze));
                c.x = _186.x;
                c.y = _186.y;
                c.z = _186.z; } } }
    float3 glow = float3(0.0);
    if (m.w > 0.519999980926513671875) {
        glow = ((((c.xyz * 0.60000002384185791015625) + float3(0.4000000059604644775390625)) * float3(1.0, 0.949999988079071044921875, 0.86000001430511474609375)) * 14.0) * l.look.y; }
    else {
        if (m.w > 0.07500000298023223876953125) {
            glow = c.xyz * mix(1.60000002384185791015625, 6.0, l.look.z); } }
    out.oAlbedo = float4(fast::min(c.xyz, float3(0.89999997615814208984375)), 1.0);
    out.oNormal = float4(n, -1.0);
    out.oSurface = float4(m.x, m.y, 0.0, m.z);
    out.oGlow = float4(glow, 1.0);
    float2 a = in.now.xy / float2(in.now.w);
    float2 q = in.before.xy / float2(in.before.w);
    out.oMotion = (q - a) * float2(0.5, -0.5);
    return out;
}
