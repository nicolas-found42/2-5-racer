#version 450
// Temporal antialiasing: blends each frame, sampled at a slightly different point, into the picture so far.
#extension GL_GOOGLE_include_directive : require
#include "common.glsl"
FRAME_BLOCK(3)
layout(set = 2, binding = 0) uniform sampler2D nowTex;
layout(set = 2, binding = 1) uniform sampler2D lastTex;
layout(set = 2, binding = 2) uniform sampler2D motionTex;
layout(set = 2, binding = 3) uniform sampler2D depthTex;
layout(location = 0) in vec2 uv;
layout(location = 0) out vec4 o;

// Blend in a compressed range so one very bright sample cannot flicker.
vec3 squeeze(vec3 c) { return c / (1.0 + luma(c)); }
vec3 expand(vec3 c) { return c / max(1.0 - luma(c), 1e-4); }
vec3 toY(vec3 c) { return vec3(dot(c, vec3(.25, .5, .25)), dot(c, vec3(.5, 0, -.5)), dot(c, vec3(-.25, .5, -.25))); }
vec3 fromY(vec3 c) { return vec3(c.x + c.y - c.z, c.x + c.z, c.x - c.y - c.z); }

vec3 history(vec2 q) { // Catmull-Rom in five taps (Jimenez 2016)
    vec2 s = q * f.size.xy, i = floor(s - 0.5) + 0.5, t = s - i, t2 = t * t, t3 = t2 * t;
    vec2 w0 = t2 - 0.5 * (t3 + t), w1 = 1.5 * t3 - 2.5 * t2 + 1.0, w3 = 0.5 * (t3 - t2), w2 = 1.0 - w0 - w1 - w3, w12 = w1 + w2;
    vec2 a = (i - 1.0) * f.size.zw, b = (i + w2 / w12) * f.size.zw, c = (i + 2.0) * f.size.zw;
    vec4 r = vec4(texture(lastTex, vec2(b.x, a.y)).rgb, 1) * (w12.x * w0.y) + vec4(texture(lastTex, vec2(a.x, b.y)).rgb, 1) * (w0.x * w12.y)
        + vec4(texture(lastTex, b).rgb, 1) * (w12.x * w12.y) + vec4(texture(lastTex, vec2(c.x, b.y)).rgb, 1) * (w3.x * w12.y) + vec4(texture(lastTex, vec2(b.x, c.y)).rgb, 1) * (w12.x * w3.y);
    return max(r.rgb / r.a, 0.0);
}

void main() {
    vec2 px = f.size.zw, near_ = uv; float dn = -1.0;
    vec3 m1 = vec3(0), m2 = vec3(0), here = vec3(0), lo = vec3(1e9), hi = vec3(-1e9);
    for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) {
        vec2 q = uv + vec2(x, y) * px;
        vec3 c = toY(squeeze(texture(nowTex, q).rgb));
        if (x == 0 && y == 0) here = c;
        m1 += c; m2 += c * c; lo = min(lo, c); hi = max(hi, c);
        float d = texture(depthTex, q).r; if (d > dn) { dn = d; near_ = q; }
    }
    vec2 from = uv + texture(motionTex, near_).xy;
    if (dn <= 0.0) { // the sky moves only when the camera turns
        vec2 ndc = vec2(uv.x * 2.0 - 1.0, 1.0 - uv.y * 2.0);
        vec3 r = f.fwd.xyz + f.right.xyz * ndc.x * f.right.w + f.up.xyz * ndc.y * f.up.w;
        vec4 c = clipFrom(r, f.pRight.xyz, f.pUp.xyz, f.pFwd.xyz, f.pRight.w, f.pUp.w, vec2(0));
        from = vec2(c.x / c.w * 0.5 + 0.5, 0.5 - c.y / c.w * 0.5);
    }
    if (f.mood.w > 0.5 || any(lessThan(from, vec2(0))) || any(greaterThan(from, vec2(1)))) { o = vec4(expand(fromY(here)), 1); return; }
    m1 /= 9.0; vec3 dev = sqrt(max(m2 / 9.0 - m1 * m1, 0.0));
    float moved = length((from - uv) * f.size.xy), gamma = mix(1.6, 1.0, sat(moved * 0.1));
    vec3 old = toY(squeeze(history(from))), a = max(lo, m1 - gamma * dev), b = min(hi, m1 + gamma * dev);
    vec3 mid = 0.5 * (a + b), ext = 0.5 * (b - a) + 1e-4, d = (old - mid) / ext; float k = max(abs(d.x), max(abs(d.y), abs(d.z)));
    if (k > 1.0) old = mid + (old - mid) / k;
    float w = mix(0.06, 0.16, sat(moved * 0.05));
    o = vec4(expand(fromY(mix(old, here, w))), 1.0);
}
