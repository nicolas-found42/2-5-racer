#version 450
// Ground-truth ambient occlusion (Jimenez et al. 2016): how much open sky each point sees within a couple of metres.
#extension GL_GOOGLE_include_directive : require
#include "common.glsl"
FRAME_BLOCK(3)
layout(set = 2, binding = 0) uniform sampler2D depthTex;
layout(set = 2, binding = 1) uniform sampler2D normalTex;
layout(location = 0) in vec2 uv;
layout(location = 0) out float o;
#include "view.glsl"

void main() {
    float d0 = depthAt(uv);
    if (d0 <= 0.0) { o = 1.0; return; }
    vec3 p = rayAt(uv) * metres(d0), v = -normalize(p), n = normalize(texture(normalTex, uv).xyz);
    float z = metres(d0), radius = 2.2, reach = min(radius / (z * f.up.w) * 0.5, 0.16);
    if (reach * f.size.y < 1.5) { o = 1.0; return; }
    float turn = ign(gl_FragCoord.xy, f.grid.w), shift = fract(turn * 7.0 + hash12(gl_FragCoord.xy + f.grid.w));
    const int SLICES = 2, STEPS = 5;
    float sum = 0.0;
    for (int s = 0; s < SLICES; s++) {
        float a = (float(s) + turn) * PI / float(SLICES);
        vec2 dir = vec2(cos(a), sin(a));
        vec3 dirW = f.right.xyz * dir.x - f.up.xyz * dir.y;
        vec3 ortho = dirW - v * dot(dirW, v), axis = normalize(cross(ortho, v)), pn = n - axis * dot(n, axis);
        float len = length(pn), cosN = sat(dot(pn, v) / max(len, 1e-4)), gamma = sign(dot(ortho, pn)) * acos(cosN);
        float low0 = cos(gamma + PI * 0.5), low1 = cos(gamma - PI * 0.5), h0 = low0, h1 = low1;
        for (int k = 0; k < STEPS; k++) {
            float t = (float(k) + shift) / float(STEPS); t = t * t + 0.004;
            vec2 off = dir * t * reach * vec2(f.size.y / f.size.x, 1.0);
            for (int side = 0; side < 2; side++) {
                vec2 q = side == 0 ? uv + off : uv - off;
                float dq = depthAt(q);
                if (dq <= 0.0) continue;
                vec3 w = rayAt(q) * metres(dq) - p; float l = length(w), c = dot(w / l, v);
                float keep = sat(1.0 - sq(l / radius));
                if (side == 0) h1 = max(h1, mix(low1, c, keep)); else h0 = max(h0, mix(low0, c, keep));
            }
        }
        float a0 = -acos(clamp(h0, -1.0, 1.0)), a1 = acos(clamp(h1, -1.0, 1.0));
        float i0 = (cosN + 2.0 * a0 * sin(gamma) - cos(2.0 * a0 - gamma)) * 0.25, i1 = (cosN + 2.0 * a1 * sin(gamma) - cos(2.0 * a1 - gamma)) * 0.25;
        sum += len * (i0 + i1);
    }
    o = pow(sat(sum / float(SLICES)), 1.35);
}
