#version 450
// Bloom, on the way down: the 13-tap filter from Call of Duty: Advanced Warfare (Jimenez 2014).
#extension GL_GOOGLE_include_directive : require
#include "common.glsl"
layout(set = 2, binding = 0) uniform sampler2D src;
layout(set = 3, binding = 0) uniform Step { vec4 px; } s; // 1 / source size, first pass flag
layout(location = 0) in vec2 uv;
layout(location = 0) out vec4 o;
vec3 t(float x, float y) { vec3 c = texture(src, uv + vec2(x, y) * s.px.xy).rgb; return s.px.z > 0.5 ? min(c, vec3(60.0)) : c; }
vec3 box(vec3 a, vec3 b, vec3 c, vec3 d) {
    if (s.px.z < 0.5) return (a + b + c + d) * 0.25;
    float wa = 1.0 / (1.0 + luma(a)), wb = 1.0 / (1.0 + luma(b)), wc = 1.0 / (1.0 + luma(c)), wd = 1.0 / (1.0 + luma(d));
    return (a * wa + b * wb + c * wc + d * wd) / (wa + wb + wc + wd);
}
void main() {
    vec3 a = t(-2, -2), b = t(0, -2), c = t(2, -2), d = t(-2, 0), e = t(0, 0), g = t(2, 0), h = t(-2, 2), i = t(0, 2), j = t(2, 2);
    vec3 k = t(-1, -1), l = t(1, -1), m = t(-1, 1), n = t(1, 1);
    o = vec4(box(k, l, m, n) * 0.5 + (box(a, b, d, e) + box(b, c, e, g) + box(d, e, h, i) + box(e, g, i, j)) * 0.125, 1.0);
}
