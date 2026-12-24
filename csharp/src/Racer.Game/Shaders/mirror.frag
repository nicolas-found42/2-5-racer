#version 450
// What shiny surfaces reflect: a ray through the depth buffer into last frame's picture, or the sky and city glow where it leaves the screen.
#extension GL_GOOGLE_include_directive : require
#include "common.glsl"
FRAME_BLOCK(3)
layout(set = 2, binding = 0) uniform sampler2D depthTex;
layout(set = 2, binding = 1) uniform sampler2D normalTex;
layout(set = 2, binding = 2) uniform sampler2D surfaceTex;
layout(set = 2, binding = 3) uniform sampler2D lastTex;
layout(location = 0) in vec2 uv;
layout(location = 0) out vec4 o;
#include "view.glsl"

// A half-vector drawn from the visible normals of a GGX surface (Heitz 2018).
vec3 sampleHalf(vec3 ve, float a, vec2 u) {
    vec3 vh = normalize(vec3(a * ve.xy, ve.z));
    float l = dot(vh.xy, vh.xy); vec3 t1 = l > 1e-7 ? vec3(-vh.y, vh.x, 0) / sqrt(l) : vec3(1, 0, 0), t2 = cross(vh, t1);
    float r = sqrt(u.x), phi = 2.0 * PI * u.y, x = r * cos(phi), y = r * sin(phi), s = 0.5 * (1.0 + vh.z);
    y = (1.0 - s) * sqrt(max(0.0, 1.0 - x * x)) + s * y;
    vec3 nh = x * t1 + y * t2 + sqrt(max(0.0, 1.0 - x * x - y * y)) * vh;
    return normalize(vec3(a * nh.xy, max(1e-4, nh.z)));
}

void main() {
    float d0 = depthAt(uv);
    if (d0 <= 0.0) { o = vec4(0); return; }
    vec4 S = texture(surfaceTex, uv);
    vec3 n = normalize(texture(normalTex, uv).xyz), ray = rayAt(uv), p = f.eye.xyz + ray * metres(d0), v = -normalize(ray);
    float rough = S.w > 0.0 ? 0.04 : S.x;
    vec2 u = vec2(ign(gl_FragCoord.xy, f.grid.w), ign(gl_FragCoord.yx + 47.0, f.grid.w + 11.0));
    u.x *= 0.85; // leave out the widest rays, which cost the most noise for the least light
    vec3 t = normalize(abs(n.z) < 0.99 ? cross(n, vec3(0, 0, 1)) : cross(n, vec3(1, 0, 0))), b = cross(n, t);
    vec3 h = sampleHalf(vec3(dot(v, t), dot(v, b), max(dot(v, n), 0.02)), rough * rough, u);
    vec3 r = reflect(-v, h.x * t + h.y * b + h.z * n);
    if (dot(r, n) < 0.01) r = normalize(r - n * (dot(r, n) - 0.02));

    float open = sat(r.z * 2.5 + 0.35);
    vec3 sky = skyColor(normalize(vec3(r.xy, abs(r.z) * 0.8 + 0.04)), f.mood.z) * mix(0.35, 1.0, open);
    vec3 c = sky; float hit = 0.0;
    if (rough < 0.62) {
        float reach = mix(140.0, 25.0, sat(rough * 2.0));
        // Stop the ray at the near plane if it comes back toward the camera.
        float along = dot(r, f.fwd.xyz), z0 = metres(d0);
        if (along < 0.0) reach = min(reach, (z0 - NEAR * 1.5) / -along);
        vec3 a = toScreen(p + n * (0.01 + z0 * 0.0012)), e = toScreen(p + r * reach);
        float ia = 1.0 / a.z, ie = 1.0 / e.z;
        vec2 span = e.xy - a.xy; float px = max(abs(span.x) * f.size.x, abs(span.y) * f.size.y);
        const float STEPS = 44.0;
        float jit = fract(u.y * 3.7 + u.x), last = 0.0, k = 0.0; bool found = false;
        float prevZ = a.z;
        for (float i = 0.0; i < STEPS; i++) {
            k = pow((i + jit) / STEPS, 1.6);
            vec2 q = a.xy + span * k;
            if (any(lessThan(q, vec2(0))) || any(greaterThan(q, vec2(1)))) break;
            float z = 1.0 / mix(ia, ie, k), dz = depthAt(q), sz = metres(dz);
            float thick = 0.25 + abs(z - prevZ) * 1.2 + sz * 0.01;
            if (dz > 0.0 && z > sz && z - sz < thick) { found = true; break; }
            last = k; prevZ = z;
        }
        if (found) {
            for (int i = 0; i < 5; i++) {
                float m = 0.5 * (last + k); vec2 q = a.xy + span * m;
                if (1.0 / mix(ia, ie, m) > metres(depthAt(q))) k = m; else last = m;
            }
            vec2 q = a.xy + span * k; float dq = depthAt(q);
            vec3 at = f.eye.xyz + rayAt(q) * metres(dq), s = toLastScreen(at);
            if (dot(normalize(texture(normalTex, q).xyz), r) < 0.25 && all(greaterThan(s.xy, vec2(0))) && all(lessThan(s.xy, vec2(1)))) {
                vec2 edge = min(q, 1.0 - q); hit = sat(min(edge.x * 12.0, edge.y * 10.0));
                vec3 seen = textureLod(lastTex, s.xy, 0.0).rgb;
                c = mix(sky, min(seen, vec3(12.0)), hit);
            }
        }
    }
    o = vec4(c, hit);
}
