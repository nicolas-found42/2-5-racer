#version 450
// Exposure, bloom, film response and dither: from light to an 8-bit picture.
#extension GL_GOOGLE_include_directive : require
#include "common.glsl"
FRAME_BLOCK(3)
layout(set = 2, binding = 0) uniform sampler2D hdrTex;
layout(set = 2, binding = 1) uniform sampler2D bloomTex;
layout(location = 0) in vec2 uv;
layout(location = 0) out vec4 o;

// AgX by Troy Sobotka, in Benjamin Wrensch's fitted form (MIT).
vec3 agx(vec3 c) {
    const mat3 inset = mat3(0.842479062253094, 0.0423282422610123, 0.0423756549057051, 0.0784335999999992, 0.878468636469772, 0.0784336, 0.0792237451477643, 0.0791661274605434, 0.879142973793104);
    const mat3 outset = mat3(1.19687900512017, -0.0528968517574562, -0.0529716355144438, -0.0980208811401368, 1.15190312990417, -0.0980434501171241, -0.0990297440797205, -0.0989611768448433, 1.15107367264116);
    c = inset * c;
    c = clamp((log2(max(c, 1e-10)) + 12.47393) / (4.026069 + 12.47393), 0.0, 1.0);
    vec3 x2 = c * c, x4 = x2 * x2;
    c = 15.5 * x4 * x2 - 40.14 * x4 * c + 31.96 * x4 - 6.868 * x2 * c + 0.4298 * x2 + 0.1191 * c - 0.00232;
    // A little more contrast and colour than the neutral look, for night.
    c = pow(max(c, 0.0), vec3(1.22)); c = luma(c) + 1.24 * (c - luma(c));
    return sat(outset * c);
}
void main() {
    vec2 q = uv - 0.5;
    vec3 c = texture(hdrTex, uv).rgb;
    c = mix(c, texture(bloomTex, uv).rgb, 0.055);
    c *= f.fwd.w;
    c *= 1.0 - 0.32 * smoothstep(0.18, 0.75, dot(q, q) * 1.7);
    c = agx(c);
    c += (ign(gl_FragCoord.xy, f.grid.w) - 0.5) / 255.0;
    o = vec4(c, 1.0);
}
