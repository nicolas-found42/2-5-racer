// city.frag 7697df4775f61444 samplers=2 buffers=0 uniforms=2
#pragma clang diagnostic ignored "-Wmissing-prototypes"
#include <metal_stdlib>
#include <simd/simd.h>
using namespace metal;
struct Surface {
    float3 albedo;
    float3 normal;
    float rough;
    float metal;
    float occl;
    float3 glow; };
struct Layers {
    float4 scale[8]; };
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
    float4 oAlbedo [[color(0)]];
    float4 oNormal [[color(1)]];
    float4 oSurface [[color(2)]];
    float4 oGlow [[color(3)]];
    float2 oMotion [[color(4)]]; };
struct main0_in {
    float3 pos [[user(locn0)]];
    float3 normal [[user(locn1)]];
    float2 uv [[user(locn2)]];
    uint4 mat [[user(locn3)]];
    float4 color [[user(locn4)]];
    float4 now [[user(locn5)]];
    float4 before [[user(locn6)]]; };
static inline __attribute__((always_inline))
float layerScale(thread const uint& i, constant Layers& layers) {
    return layers.scale[i >> uint(2)][i & 3u]; }
static inline __attribute__((always_inline))
float hash12(thread const float2& p) {
    float3 q = fract(p.xyx * 0.103100001811981201171875);
    q += float3(dot(q, q.yzx + float3(33.3300018310546875)));
    return fract((q.x + q.y) * q.z); }
static inline __attribute__((always_inline))
float _noise2(thread const float2& p) {
    float2 i = floor(p);
    float2 w = fract(p);
    w = (w * w) * (float2(3.0) - (w * 2.0));
    float2 param = i;
    float2 param_1 = i + float2(1.0, 0.0);
    float2 param_2 = i + float2(0.0, 1.0);
    float2 param_3 = i + float2(1.0);
    return mix(mix(hash12(param), hash12(param_1), w.x), mix(hash12(param_2), hash12(param_3), w.x), w.y); }
static inline __attribute__((always_inline))
void tiled(thread const uint& layer, thread const float2& p, thread float3& c, thread float3& s, constant Layers& layers, texture2d_array<float> colorMap, sampler colorMapSmplr, texture2d_array<float> surfaceMap, sampler surfaceMapSmplr) {
    uint param = layer;
    float2 q = p / float2(layerScale(param, layers));
    float2 dx = dfdx(q);
    float2 dy = dfdy(q);
    float2 param_1 = (p * 0.23000000417232513427734375) + float2(float(layer) * 17.0);
    float k = smoothstep(0.3499999940395355224609375, 0.64999997615814208984375, _noise2(param_1));
    float2 q2 = (float2x2(float2(0.800000011920928955078125, 0.60000002384185791015625), float2(-0.60000002384185791015625, 0.800000011920928955078125)) * q) + float2(0.37000000476837158203125, 0.709999978542327880859375);
    float3 _1778 = float3(q, float(layer));
    c = colorMap.sample(colorMapSmplr, _1778.xy, uint(rint(_1778.z)), gradient2d(dx, dy)).xyz;
    float3 _1790 = float3(q, float(layer));
    s = surfaceMap.sample(surfaceMapSmplr, _1790.xy, uint(rint(_1790.z)), gradient2d(dx, dy)).xyz;
    if (k > 0.0) {
        float3 _1806 = float3(q2, float(layer));
        float3 c2 = colorMap.sample(colorMapSmplr, _1806.xy, uint(rint(_1806.z)), gradient2d(dx, dy)).xyz;
        float3 _1818 = float3(q2, float(layer));
        float3 s2 = surfaceMap.sample(surfaceMapSmplr, _1818.xy, uint(rint(_1818.z)), gradient2d(dx, dy)).xyz;
        float2 t = (s2.xy * 2.0) - float2(1.0);
        t = float2x2(float2(0.800000011920928955078125, -0.60000002384185791015625), float2(0.60000002384185791015625, 0.800000011920928955078125)) * t;
        float2 _1837 = (t * 0.5) + float2(0.5);
        s2.x = _1837.x;
        s2.y = _1837.y;
        c = mix(c, c2, float3(k));
        s = mix(s, s2, float3(k)); } }
static inline __attribute__((always_inline))
float fbm(thread float2& p, thread const int& n) {
    float a = 0.5;
    float s = 0.0;
    for (int i = 0; i < n; i++) {
        float2 param = p;
        s += (a * _noise2(param));
        p = float2x2(float2(1.60000002384185791015625, 1.2000000476837158203125), float2(-1.2000000476837158203125, 1.60000002384185791015625)) * p;
        a *= 0.5; }
    return s; }
static inline __attribute__((always_inline))
float3 hash32(thread const float2& p) {
    float3 q = fract(p.xyx * float3(0.103100001811981201171875, 0.10300000011920928955078125, 0.097300000488758087158203125));
    q += float3(dot(q, q.yxz + float3(33.3300018310546875)));
    return fract((q.xxy + q.yzz) * q.zyx); }
static inline __attribute__((always_inline))
float sat(thread const float& x) {
    return fast::clamp(x, 0.0, 1.0); }
static inline __attribute__((always_inline))
float3 roomLight(thread const float& r) {
    float3 _229;
    if (r < 0.4199999868869781494140625) {
        _229 = float3(1.0, 0.660000026226043701171875, 0.3400000035762786865234375); }
    else {
        float3 _239;
        if (r < 0.7400000095367431640625) {
            _239 = float3(1.0, 0.800000011920928955078125, 0.550000011920928955078125); }
        else {
            _239 = select(float3(0.4799999892711639404296875, 0.699999988079071044921875, 1.0), float3(0.920000016689300537109375, 0.959999978542327880859375, 1.0), bool3(r < 0.930000007152557373046875)); }
        _229 = _239; }
    return _229; }
static inline __attribute__((always_inline))
float3 interior(thread const float2& p, thread const float3& d, thread const float3& room, thread const float2& id, thread const float& seed, thread const int& style, thread const bool& lit, thread const float3& lamp) {
    float3 inv = float3(1.0) / fast::max(abs(d), float3(9.9999997473787516355514526367188e-05));
    float _274;
    if (d.x > 0.0) {
        _274 = room.x - p.x; }
    else {
        _274 = p.x; }
    float tx = _274 * inv.x;
    float _293;
    if (d.y > 0.0) {
        _293 = room.y - p.y; }
    else {
        _293 = p.y; }
    float ty = _293 * inv.y;
    float tz = room.z * inv.z;
    float t = fast::min(tx, fast::min(ty, tz));
    float3 h = float3(p, 0.0) + (d * t);
    float2 param = (id * 7.309999942779541015625) + float2(seed * 91.6999969482421875);
    float3 r = hash32(param);
    float3 wall = mix(float3(0.62000000476837158203125, 0.560000002384185791015625, 0.4799999892711639404296875), float3(0.4199999868869781494140625, 0.4699999988079071044921875, 0.519999980926513671875), float3(r.x)) * (0.550000011920928955078125 + (0.449999988079071044921875 * r.y));
    float glow = 0.0;
    float3 c;
    if (t == ty) {
        if (d.y > 0.0) {
            c = float3(0.7200000286102294921875);
            bool office = ((style == 0) || (style == 2)) || (style == 6);
            float2 _384;
            if (office) {
                _384 = abs(fract(h.xz / float2(2.400000095367431640625, 1.7999999523162841796875)) - float2(0.5)); }
            else {
                _384 = abs((h.xz / room.xz) - float2(0.5)); }
            float2 q = _384;
            float _408;
            if (office) {
                _408 = (step(q.x, 0.2599999904632568359375) * step(q.y, 0.100000001490116119384765625)) * 9.0; }
            else {
                _408 = exp((-dot(q, q)) * 60.0) * 10.0; }
            glow = _408; }
        else {
            c = mix(float3(0.20000000298023223876953125, 0.14000000059604644775390625, 0.100000001490116119384765625), float3(0.2199999988079071044921875, 0.23000000417232513427734375, 0.25), float3(r.z)); } }
    else {
        if (t == tz) {
            c = wall;
            float2 g = h.xy / float2(1.2999999523162841796875, 0.62000000476837158203125);
            float2 gi = floor(g);
            float2 param_1 = (gi + (id * 3.7000000476837158203125)) + float2(seed);
            float k = hash12(param_1);
            bool _474 = style == 5;
            bool _481;
            if (_474) {
                _481 = h.y < 2.2999999523162841796875; }
            else {
                _481 = _474; }
            if (_481) {
                float2 s = h.xy / float2(0.17000000178813934326171875, 0.4600000083446502685546875);
                float2 si = floor(s);
                float2 sf = fract(s);
                float2 param_2 = si + float2(seed * 31.0);
                float3 b = hash32(param_2);
                float2 param_3 = float2(floor(si.x / 5.0), si.y) + float2(seed * 17.0);
                float3 goods = mix(float3(0.550000011920928955078125, 0.5, 0.4199999868869781494140625), hash32(param_3), float3(0.449999988079071044921875)) * (0.25 + (0.75 * b.x));
                float near = fast::clamp(1.60000002384185791015625 - (fwidth(s.x) * 1.39999997615814208984375), 0.0, 1.0);
                float shown = step(sf.y, 0.449999988079071044921875 + (0.4000000059604644775390625 * b.y)) * step(abs(sf.x - 0.5), 0.4199999868869781494140625);
                c = mix(float3(0.23999999463558197021484375, 0.2199999988079071044921875, 0.189999997615814208984375), mix(float3(0.0500000007450580596923828125), goods, float3(shown)), float3(near));
                c = mix(c, float3(0.449999988079071044921875), float3(step(0.930000007152557373046875, sf.y))); }
            else {
                if (k > 0.660000026226043701171875) {
                    float2 param_4 = gi + id;
                    c *= (0.300000011920928955078125 + (0.5 * hash32(param_4).x)); } } }
        else {
            c = wall * 0.85000002384185791015625; } }
    float2 param_5 = float2(floor(h.x / 1.60000002384185791015625), floor(h.z / 1.5)) + id;
    float desk = hash12(param_5);
    if (((h.y < 0.75) && (desk > 0.3499999940395355224609375)) && (t != ty)) {
        c *= 0.3499999940395355224609375; }
    float fall = 1.0 / (1.0 + (0.100000001490116119384765625 * dot(h - float3(room.xy * 0.5, room.z * 0.4000000059604644775390625), h - float3(room.xy * 0.5, room.z * 0.4000000059604644775390625))));
    float3 _651;
    if (lit) {
        _651 = lamp * (((c * fall) * 1.5) + float3(glow)); }
    else {
        _651 = c * float3(0.0040000001899898052215576171875, 0.006000000052154064178466796875, 0.00999999977648258209228515625); }
    return _651; }
static inline __attribute__((always_inline))
Surface facade(thread const float2& uv, thread const float2& size, thread const int& style, thread const float& seed, thread const float3& v, thread const float3& n, thread const float3& t, thread const Surface& wall, thread const float3& tint, thread const float& dist, thread const float& nightBias) {
    float2 id = floor(uv);
    float2 p = fract(uv) * size;
    float3 d = float3(dot(v, t), v.z, fast::max(-dot(v, n), 0.001000000047497451305389404296875));
    float2 param = id + float2(seed * 57.0);
    float3 rnd = hash32(param);
    float W = size.x;
    float H = size.y;
    float frameRough = 0.449999988079071044921875;
    float frameMetal = 0.0;
    float4 o;
    float deep;
    float bar;
    float2 panes;
    float3 frame;
    if (style == 0) {
        o = float4(0.02999999932944774627685546875, 0.62000000476837158203125, W - 0.02999999932944774627685546875, H - 0.02999999932944774627685546875);
        deep = 0.0599999986588954925537109375;
        bar = 0.02999999932944774627685546875;
        panes = float2(fast::max(1.0, round(W / 1.5)), 1.0);
        frame = float3(0.100000001490116119384765625);
        frameMetal = 1.0;
        frameRough = 0.3499999940395355224609375; }
    else {
        if (style == 2) {
            o = float4(0.0, 0.949999988079071044921875, W, H - 0.550000011920928955078125);
            deep = 0.1599999964237213134765625;
            bar = 0.02999999932944774627685546875;
            panes = float2(fast::max(1.0, round(W / 1.39999997615814208984375)), 1.0);
            frame = float3(0.14000000059604644775390625);
            frameMetal = 1.0; }
        else {
            if (style == 1) {
                float w = fast::min(1.35000002384185791015625, W * 0.550000011920928955078125);
                o = float4((W - w) * 0.5, 0.85000002384185791015625, (W + w) * 0.5, fast::min(H - 0.449999988079071044921875, 2.75));
                deep = 0.2199999988079071044921875;
                bar = 0.0350000001490116119384765625;
                panes = float2(1.0, 2.0);
                frame = select(float3(0.0500000007450580596923828125, 0.0599999986588954925537109375, 0.0599999986588954925537109375), float3(0.62000000476837158203125, 0.60000002384185791015625, 0.550000011920928955078125), bool3(seed < 0.5)); }
            else {
                if (style == 3) {
                    bool door = rnd.x > 0.550000011920928955078125;
                    float _796;
                    if (door) {
                        _796 = fast::min(2.400000095367431640625, W * 0.7200000286102294921875); }
                    else {
                        _796 = fast::min(1.60000002384185791015625, W * 0.5); }
                    float w_1 = _796;
                    o = float4((W - w_1) * 0.5, door ? 0.07999999821186065673828125 : 0.949999988079071044921875, (W + w_1) * 0.5, 2.349999904632568359375);
                    deep = 0.14000000059604644775390625;
                    bar = 0.04500000178813934326171875;
                    panes = float2(2.0, 1.0);
                    frame = float3(0.660000026226043701171875, 0.64999997615814208984375, 0.62000000476837158203125); }
                else {
                    if (style == 4) {
                        o = float4(0.5, H - 1.60000002384185791015625, W - 0.5, H - 0.5);
                        deep = 0.07999999821186065673828125;
                        bar = 0.02999999932944774627685546875;
                        panes = float2(fast::max(1.0, round(W / 0.89999997615814208984375)), 2.0);
                        frame = float3(0.119999997317790985107421875); }
                    else {
                        if (style == 5) {
                            o = float4(0.14000000059604644775390625, 0.4199999868869781494140625, W - 0.14000000059604644775390625, fast::min(3.150000095367431640625, H - 0.89999997615814208984375));
                            deep = 0.3499999940395355224609375;
                            bar = 0.02999999932944774627685546875;
                            panes = float2(2.0, 1.0);
                            frame = float3(0.070000000298023223876953125);
                            frameMetal = 1.0;
                            frameRough = 0.3499999940395355224609375; }
                        else {
                            o = float4(0.0599999986588954925537109375, 0.0500000007450580596923828125, W - 0.0599999986588954925537109375, H - 0.3499999940395355224609375);
                            deep = 0.449999988079071044921875;
                            bar = 0.02500000037252902984619140625;
                            panes = float2(fast::max(1.0, round(W / 1.60000002384185791015625)), 2.0);
                            frame = float3(0.1599999964237213134765625);
                            frameMetal = 1.0; } } } } } }
    Surface s = wall;
    bool _879 = p.x > o.x;
    bool _887;
    if (_879) {
        _887 = p.x < o.z; }
    else {
        _887 = _879; }
    bool _895;
    if (_887) {
        _895 = p.y > o.y; }
    else {
        _895 = _887; }
    bool _904;
    if (_895) {
        _904 = p.y < o.w; }
    else {
        _904 = _895; }
    bool _922;
    if (_904) {
        bool _908 = style != 4;
        bool _921;
        if (!_908) {
            float2 param_1 = float2(floor(uv.x / 3.0), seed);
            _921 = hash12(param_1) > 0.4000000059604644775390625; }
        else {
            _921 = _908; }
        _922 = _921; }
    else {
        _922 = _904; }
    bool open = _922;
    if (!open) {
        bool _928 = style == 1;
        bool _937;
        if (_928) {
            _937 = p.x > (o.x - 0.119999997317790985107421875); }
        else {
            _937 = _928; }
        bool _946;
        if (_937) {
            _946 = p.x < (o.z + 0.119999997317790985107421875); }
        else {
            _946 = _937; }
        bool _955;
        if (_946) {
            _955 = p.y > (o.y - 0.14000000059604644775390625); }
        else {
            _955 = _946; }
        bool _963;
        if (_955) {
            _963 = p.y <= o.y; }
        else {
            _963 = _955; }
        if (_963) {
            s.albedo = float3(0.519999980926513671875, 0.4900000095367431640625, 0.439999997615814208984375);
            s.rough = 0.800000011920928955078125;
            s.occl = 1.0; }
        bool _973 = style == 1;
        bool _982;
        if (_973) {
            _982 = p.x > (o.x - 0.100000001490116119384765625); }
        else {
            _982 = _973; }
        bool _991;
        if (_982) {
            _991 = p.x < (o.z + 0.100000001490116119384765625); }
        else {
            _991 = _982; }
        bool _999;
        if (_991) {
            _999 = p.y >= o.w; }
        else {
            _999 = _991; }
        bool _1008;
        if (_999) {
            _1008 = p.y < (o.w + 0.23999999463558197021484375); }
        else {
            _1008 = _999; }
        if (_1008) {
            s.albedo *= 0.819999992847442626953125;
            s.occl *= ((p.y < (o.w + 0.02999999932944774627685546875)) ? 0.699999988079071044921875 : 1.0); }
        if (style == 0) {
            s.albedo = mix(float3(0.0350000001490116119384765625, 0.0419999994337558746337890625, 0.0500000007450580596923828125), tint, float3(0.25));
            s.rough = 0.180000007152557373046875;
            s.metal = 0.0;
            s.normal = n; }
        bool _1043 = style == 5;
        bool _1051;
        if (_1043) {
            _1051 = p.y > o.w; }
        else {
            _1051 = _1043; }
        if (_1051) {
            s.albedo = mix(float3(0.0500000007450580596923828125), tint, float3(0.5));
            s.rough = 0.5;
            s.normal = n; }
        if ((style == 2) || (style == 3)) {
            s.occl *= (0.75 + (0.25 * smoothstep(0.0, 0.07999999821186065673828125, abs(p.y - 0.039999999105930328369140625)))); }
        return s; }
    float2 q = p + (d.xy * (deep / d.z));
    bool _1096 = q.x < o.x;
    bool _1105;
    if (!_1096) {
        _1105 = q.x > o.z; }
    else {
        _1105 = _1096; }
    bool _1114;
    if (!_1105) {
        _1114 = q.y < o.y; }
    else {
        _1114 = _1105; }
    bool _1123;
    if (!_1114) {
        _1123 = q.y > o.w; }
    else {
        _1123 = _1114; }
    if (_1123) {
        float _1130;
        if (d.x > 0.0) {
            _1130 = (o.z - p.x) / fast::max(d.x, 9.9999997473787516355514526367188e-05); }
        else {
            _1130 = (o.x - p.x) / fast::min(d.x, -9.9999997473787516355514526367188e-05); }
        float kx = _1130;
        float _1158;
        if (d.y > 0.0) {
            _1158 = (o.w - p.y) / fast::max(d.y, 9.9999997473787516355514526367188e-05); }
        else {
            _1158 = (o.y - p.y) / fast::min(d.y, -9.9999997473787516355514526367188e-05); }
        float ky = _1158;
        bool side = kx < ky;
        float3 _1186;
        if (side) {
            float3 _1192;
            if (d.x > 0.0) {
                _1192 = -t; }
            else {
                _1192 = t; }
            _1186 = _1192; }
        else {
            _1186 = float3(0.0, 0.0, (d.y > 0.0) ? (-1.0) : 1.0); }
        s.normal = _1186;
        float in01 = (fast::min(kx, ky) * d.z) / deep;
        bool _1221 = !side;
        bool _1227;
        if (_1221) {
            _1227 = d.y > 0.0; }
        else {
            _1227 = _1221; }
        s.occl *= (mix(0.949999988079071044921875, 0.449999988079071044921875, in01) * (_1227 ? 0.60000002384185791015625 : 1.0));
        if (((style == 0) || (style == 6)) || (style == 5)) {
            s.albedo = frame;
            s.metal = frameMetal;
            s.rough = frameRough; }
        else {
            s.albedo = mix(s.albedo, float3(0.449999988079071044921875), float3(0.25)); }
        return s; }
    float2 g = ((q - o.xy) / (o.zw - o.xy)) * panes;
    float2 gf = abs(fract(g) - float2(0.5));
    float2 cell = (o.zw - o.xy) / panes;
    float px = dist * 0.0010999999940395355224609375;
    float2 edge = (float2(0.5) - gf) * cell;
    float2 wide = float2(bar) + float2(px * 0.3499999940395355224609375);
    float barMask = 1.0 - smoothstep((-px) * 0.5, (px * 0.5) + 9.9999997473787516355514526367188e-05, fast::min(edge.x - wide.x, edge.y - wide.y));
    float param_2 = (bar * 6.0) / (px + (bar * 3.0));
    barMask *= sat(param_2);
    float2 pane = floor(g) + (id * panes);
    float2 param_3 = pane + float2(seed * 13.0);
    float3 tilt = hash32(param_3) - float3(0.5);
    float3 gn = fast::normalize(n + (((t * tilt.x) + (float3(0.0, 0.0, 1.0) * tilt.y)) * ((style == 0) ? 0.01600000075995922088623046875 : 0.00999999977648258209228515625)));
    float3 roomSize = float3(W, H, 5.0);
    float2 rid = id;
    float2 rp = q;
    float share = 1.0;
    if ((style == 0) || (style == 2)) {
        share = 3.0;
        rid.x = floor(id.x / share);
        rp.x = q.x + ((id.x - (rid.x * share)) * W);
        roomSize.x = W * share;
        roomSize.z = 8.0; }
    if ((style == 5) || (style == 6)) {
        roomSize.z = 7.0; }
    float2 param_4 = (rid * float2(1.7000000476837158203125, 3.099999904632568359375)) + float2(seed * 311.0);
    float3 rr = hash32(param_4);
    float2 param_5 = float2(id.y, seed * 77.0);
    float floorOn = hash12(param_5);
    float _1445;
    if (style == 0) {
        _1445 = (floorOn > 0.7200000286102294921875) ? 0.800000011920928955078125 : 0.17000000178813934326171875; }
    else {
        float _1454;
        if (style == 2) {
            _1454 = (floorOn > 0.699999988079071044921875) ? 0.699999988079071044921875 : 0.14000000059604644775390625; }
        else {
            float _1463;
            if (style == 5) {
                _1463 = 0.800000011920928955078125; }
            else {
                float _1469;
                if (style == 6) {
                    _1469 = 1.0; }
                else {
                    _1469 = (style == 4) ? 0.119999997317790985107421875 : 0.36000001430511474609375; }
                _1463 = _1469; }
            _1454 = _1463; }
        _1445 = _1454; }
    float chance = _1445;
    bool lit = rr.x < (chance * nightBias);
    float _1494;
    if ((style == 0) || (style == 2)) {
        _1494 = 0.449999988079071044921875 + (0.5 * rr.y); }
    else {
        _1494 = rr.y; }
    float param_6 = _1494;
    float _1513;
    if (style == 5) {
        _1513 = 1.7000000476837158203125; }
    else {
        _1513 = (style == 6) ? 1.2999999523162841796875 : 1.0; }
    float3 lamp = (roomLight(param_6) * mix(0.699999988079071044921875, 2.0, rr.z)) * _1513;
    float2 param_7 = (id * 5.30000019073486328125) + float2(seed * 29.0);
    float shade = hash12(param_7);
    float _1539;
    if ((style == 5) || (style == 6)) {
        _1539 = 0.0; }
    else {
        float _1545;
        if (shade < 0.3499999940395355224609375) {
            _1545 = 1.0; }
        else {
            _1545 = (shade < 0.699999988079071044921875) ? shade : 0.0; }
        _1539 = _1545; }
    float drop = _1539;
    float along = (q.y - o.y) / (o.w - o.y);
    float3 seen;
    if (along > (1.0 - drop)) {
        float _1579;
        if ((style == 2) || (style == 0)) {
            _1579 = 0.819999992847442626953125 + ((0.180000007152557373046875 * sin(q.y * 125.0)) * exp((-dist) * 0.119999997317790985107421875)); }
        else {
            _1579 = 0.86000001430511474609375 + ((0.14000000059604644775390625 * sin((q.x * 38.0) + (shade * 40.0))) * exp((-dist) * 0.0599999986588954925537109375)); }
        float slat = _1579;
        float3 _1615;
        if (lit) {
            _1615 = ((lamp * float3(0.62000000476837158203125, 0.540000021457672119140625, 0.439999997615814208984375)) * 0.4199999868869781494140625) * slat; }
        else {
            _1615 = float3(0.0035000001080334186553955078125, 0.0040000001899898052215576171875, 0.004999999888241291046142578125) * slat; }
        seen = _1615; }
    else {
        float2 param_8 = rp;
        float3 param_9 = d;
        float3 param_10 = roomSize;
        float2 param_11 = rid;
        float param_12 = seed;
        int param_13 = style;
        bool param_14 = lit;
        float3 param_15 = lamp;
        seen = interior(param_8, param_9, param_10, param_11, param_12, param_13, param_14, param_15); }
    float3 _1653;
    if (style == 0) {
        _1653 = mix(float3(0.4199999868869781494140625, 0.550000011920928955078125, 0.60000002384185791015625), float3(0.550000011920928955078125, 0.5, 0.4199999868869781494140625), float3(step(0.60000002384185791015625, seed))); }
    else {
        _1653 = float3(0.7799999713897705078125); }
    float3 pass = _1653;
    float param_16 = dot(-v, gn);
    float fres = 0.039999999105930328369140625 + (0.959999978542327880859375 * powr(1.0 - sat(param_16), 5.0));
    s.albedo = mix(float3(0.0), frame, float3(barMask));
    s.normal = fast::normalize(mix(gn, n, float3(barMask)));
    s.rough = mix((style == 0) ? 0.02999999932944774627685546875 : 0.0500000007450580596923828125, frameRough, barMask);
    s.metal = barMask * frameMetal;
    s.occl = mix(1.0, wall.occl, barMask);
    s.glow = (((seen * 1.5) * pass) * (1.0 - fres)) * (1.0 - barMask);
    return s; }
fragment main0_out main0(main0_in in [[stage_in]], constant Layers& layers [[buffer(1)]], constant Frame& f [[buffer(0)]], texture2d_array<float> colorMap [[texture(0)]], texture2d_array<float> surfaceMap [[texture(1)]], sampler colorMapSmplr [[sampler(0)]], sampler surfaceMapSmplr [[sampler(1)]]) {
    main0_out out = {};
    uint kind = in.mat.y & 15u;
    int style = int(in.mat.y >> uint(4));
    float3 n = fast::normalize(in.normal);
    float3 v = fast::normalize(in.pos - f.eye.xyz);
    float dist = length(in.pos - f.eye.xyz);
    float wet = f.mood.x;
    float3 _1899;
    if (abs(n.z) > 0.699999988079071044921875) {
        _1899 = float3(1.0, 0.0, 0.0); }
    else {
        _1899 = fast::normalize(float3(n.y, -n.x, 0.0)); }
    float3 t = _1899;
    float3 b = select(float3(0.0, 0.0, 1.0), float3(0.0, 1.0, 0.0), bool3(abs(n.z) > 0.699999988079071044921875));
    Surface s;
    s.metal = 0.0;
    s.occl = 1.0;
    s.glow = float3(0.0);
    float puddle = 0.0;
    if (kind == 3u) {
        s.albedo = float3(0.0199999995529651641845703125);
        s.normal = n;
        s.rough = 0.4000000059604644775390625;
        s.glow = (in.color.xyz * float(in.mat.z)) * 0.25; }
    else {
        float3 c;
        float3 m;
        if ((kind == 1u) || (kind == 4u)) {
            float2 p = in.pos.xy;
            uint param = in.mat.x;
            float2 param_1 = p;
            float3 param_2;
            float3 param_3;
            tiled(param, param_1, param_2, param_3, layers, colorMap, colorMapSmplr, surfaceMap, surfaceMapSmplr);
            c = param_2;
            m = param_3;
            float2 param_4 = p * 0.04500000178813934326171875;
            int param_5 = 4;
            float _1974 = fbm(param_4, param_5);
            float big = _1974;
            float2 param_6 = (p * 0.310000002384185791015625) + float2(9.0);
            int param_7 = 3;
            float _1983 = fbm(param_6, param_7);
            float mid = _1983;
            c *= (mix(0.62000000476837158203125, 1.2000000476837158203125, big) * mix(0.86000001430511474609375, 1.10000002384185791015625, mid));
            float2 cell = floor(p / float2(9.0, 7.0));
            float2 param_8 = cell;
            float3 patchRnd = hash32(param_8);
            float2 inCell = fract(p / float2(9.0, 7.0));
            float2 half_ = float2(0.119999997317790985107421875) + (patchRnd.xy * 0.300000011920928955078125);
            float2 e = half_ - abs(inCell - float2(0.5));
            float _2022;
            if (patchRnd.z > 0.800000011920928955078125) {
                _2022 = smoothstep(0.0, 0.00999999977648258209228515625, fast::min(e.x, e.y)); }
            else {
                _2022 = 0.0; }
            float repair = _2022;
            c = mix(c, c * 0.62000000476837158203125, float3(repair));
            float2 param_9 = p * 0.5;
            float2 param_10 = (p * 0.5) + float2(40.0);
            float2 warp = p + (float2(_noise2(param_9), _noise2(param_10)) * 1.5);
            float2 param_11 = warp * 0.4199999868869781494140625;
            float crack = abs(_noise2(param_11) - 0.5);
            crack = 1.0 - smoothstep(0.0, 0.006000000052154064178466796875 + (dist * 0.00011999999696854501962661743164062), crack);
            float2 param_12 = (p * 0.0900000035762786865234375) + float2(5.0);
            float2 param_13 = p * 0.800000011920928955078125;
            crack *= ((smoothstep(0.550000011920928955078125, 0.800000011920928955078125, _noise2(param_12)) * smoothstep(0.3499999940395355224609375, 0.60000002384185791015625, _noise2(param_13))) * exp((-dist) * 0.02999999932944774627685546875));
            c *= (1.0 - (0.550000011920928955078125 * crack));
            s.albedo = c * in.color.xyz;
            s.rough = fast::clamp(m.z * 1.019999980926513671875, 0.4000000059604644775390625, 1.0);
            float2 bump = ((m.xy * 2.0) - float2(1.0)) * exp((-dist) * 0.017999999225139617919921875);
            if (kind == 4u) {
                float2 param_14 = p * 2.2999999523162841796875;
                float wear = smoothstep(0.300000011920928955078125, 0.62000000476837158203125, (((m.z * 0.5) + (0.5 * _noise2(param_14))) - (0.2599999904632568359375 * big)) + 0.119999997317790985107421875);
                float2 param_15 = p * 1.7000000476837158203125;
                int param_16 = 3;
                float _2141 = fbm(param_15, param_16);
                float2 param_17 = p * 14.0;
                float gone = smoothstep(0.62000000476837158203125, 0.800000011920928955078125, _2141 + (0.25 * _noise2(param_17)));
                wear *= (1.0 - gone);
                if (wear < 0.3499999940395355224609375) {
                    discard_fragment(); }
                s.albedo = mix(s.albedo, in.color.xyz * (0.800000011920928955078125 + (0.25 * mid)), float3(0.920000016689300537109375));
                s.rough = 0.550000011920928955078125;
                bump *= 0.449999988079071044921875; }
            float2 param_18 = (p * float2(0.115000002086162567138671875, 0.12999999523162841796875)) + float2(31.0);
            int param_19 = 4;
            float _2183 = fbm(param_18, param_19);
            float low = _2183 - (0.100000001490116119384765625 * m.z);
            float param_20 = wet * 1.60000002384185791015625;
            puddle = smoothstep(0.519999980926513671875 - (0.2199999988079071044921875 * wet), 0.63999998569488525390625 - (0.1599999964237213134765625 * wet), low) * sat(param_20);
            float damp = wet * mix(0.550000011920928955078125, 1.0, smoothstep(0.25, 0.5, low));
            s.albedo *= mix(1.0, 0.519999980926513671875, damp);
            s.rough = mix(s.rough, mix(0.3400000035762786865234375, 0.20000000298023223876953125, damp), damp * 0.85000002384185791015625);
            s.rough = mix(s.rough, 0.04500000178813934326171875, puddle);
            bump *= (1.0 - (0.9700000286102294921875 * puddle));
            s.normal = fast::normalize(n + float3(bump * mix(0.85000002384185791015625, 0.449999988079071044921875, damp), 0.0));
            wet = fast::max(damp, puddle); }
        else {
            float2 _2251;
            if (kind == 2u) {
                _2251 = float2(in.uv.x * float(in.mat.z), in.uv.y * float(in.mat.w)) * 0.100000001490116119384765625; }
            else {
                float2 _2276;
                if (abs(n.z) > 0.699999988079071044921875) {
                    _2276 = in.pos.xy; }
                else {
                    _2276 = in.uv; }
                _2251 = _2276; }
            float2 p_1 = _2251;
            uint param_21 = in.mat.x;
            float2 param_22 = p_1;
            float3 param_23;
            float3 param_24;
            tiled(param_21, param_22, param_23, param_24, layers, colorMap, colorMapSmplr, surfaceMap, surfaceMapSmplr);
            c = param_23;
            m = param_24;
            float2 bump_1 = ((m.xy * 2.0) - float2(1.0)) * exp((-dist) * 0.01200000010430812835693359375);
            s.albedo = c * in.color.xyz;
            s.rough = fast::clamp(m.z, 0.07999999821186065673828125, 1.0);
            s.normal = fast::normalize((n + (t * bump_1.x)) + (b * bump_1.y));
            float2 param_25 = p_1 * float2(0.60000002384185791015625, 0.12999999523162841796875);
            int param_26 = 3;
            float _2335 = fbm(param_25, param_26);
            float grime = _2335;
            if (abs(n.z) < 0.699999988079071044921875) {
                s.albedo *= mix(0.7200000286102294921875, 1.12000000476837158203125, grime); }
            else {
                float2 param_27 = p_1 * 0.20999999344348907470703125;
                int param_28 = 4;
                float _2356 = fbm(param_27, param_28);
                s.albedo *= mix(0.699999988079071044921875, 1.14999997615814208984375, _2356);
                float2 param_29 = (p_1 * 0.17000000178813934326171875) + float2(77.0);
                int param_30 = 4;
                float _2369 = fbm(param_29, param_30);
                float low_1 = _2369;
                float damp_1 = f.mood.x * ((in.mat.z == 1u) ? 0.3499999940395355224609375 : 0.85000002384185791015625);
                float _2381;
                if (in.mat.z == 1u) {
                    _2381 = 0.0; }
                else {
                    float param_31 = wet * 1.39999997615814208984375;
                    _2381 = (smoothstep(0.62000000476837158203125, 0.7400000095367431640625, low_1 + (0.119999997317790985107421875 * wet)) * sat(param_31)) * 0.89999997615814208984375; }
                puddle = _2381;
                s.albedo *= mix(1.0, 0.62000000476837158203125, damp_1);
                s.rough = mix(s.rough, 0.37999999523162841796875, damp_1 * 0.699999988079071044921875);
                s.rough = mix(s.rough, 0.0599999986588954925537109375, puddle);
                s.normal = fast::normalize(mix(s.normal, n, float3(puddle))); }
            if (kind == 2u) {
                float2 param_32 = in.uv;
                float2 param_33 = float2(in.mat.zw) * 0.100000001490116119384765625;
                int param_34 = style;
                float param_35 = in.color.w;
                float3 param_36 = v;
                float3 param_37 = n;
                float3 param_38 = t;
                Surface param_39 = s;
                float3 param_40 = in.color.xyz;
                float param_41 = dist;
                float param_42 = 1.0;
                s = facade(param_32, param_33, param_34, param_35, param_36, param_37, param_38, param_39, param_40, param_41, param_42); }
            wet = puddle; } }
    out.oAlbedo = float4(s.albedo, s.occl);
    out.oNormal = float4(s.normal, puddle);
    out.oSurface = float4(s.rough, s.metal, wet, 0.0);
    out.oGlow = float4(s.glow, 1.0);
    float2 a = in.now.xy / float2(in.now.w);
    float2 q = in.before.xy / float2(in.before.w);
    out.oMotion = (q - a) * float2(0.5, -0.5);
    return out;
}
