#version 450
// Car skin: colour and material baked by CarSkin.cs.
#extension GL_GOOGLE_include_directive : require
#include "common.glsl"
FRAME_BLOCK(3)
layout(set = 2, binding = 0) uniform sampler2D colorTex;
layout(set = 2, binding = 1) uniform sampler2D materialTex; // roughness, metal, clear coat, lamp
layout(set = 3, binding = 1) uniform Look { vec4 look; } l; // finish, headlamps on, braking
layout(location = 0) in vec3 pos;
layout(location = 1) in vec3 normal;
layout(location = 2) in vec2 uv;
layout(location = 3) in vec4 now;
layout(location = 4) in vec4 before;
layout(location = 0) out vec4 oAlbedo;
layout(location = 1) out vec4 oNormal;
layout(location = 2) out vec4 oSurface;
layout(location = 3) out vec4 oGlow;
layout(location = 4) out vec2 oMotion;

vec3 turnHue(vec3 c, float turns) { // around the grey axis
    float a = turns * 2.0 * PI; vec3 k = vec3(0.57735);
    return max(c * cos(a) + cross(k, c) * sin(a) + k * dot(k, c) * (1.0 - cos(a)), 0.0);
}

void main() {
    vec4 c = texture(colorTex, uv), m = texture(materialTex, uv);
    if (c.a < 0.5) discard;
    vec3 v = normalize(f.eye.xyz - pos), n = normalize(normal);
    if (dot(n, v) < -0.2) n = -n; // seen from behind
    float graze = 1.0 - sat(dot(n, v));
    int finish = int(l.look.x);
    if (m.b > 0.9 && m.a < 0.04) {
        if (finish == 7) c.rgb = turnHue(c.rgb, graze * 0.45);
        else if (finish == 2) c.rgb = mix(c.rgb, turnHue(c.rgb, 0.1) * 1.25, graze * graze);
    }
    // Lamps: a lit tail lamp is a red lens, not a flare.
    vec3 glow = vec3(0);
    if (m.a > 0.52) glow = (c.rgb * 0.6 + 0.4) * vec3(1.0, 0.95, 0.86) * 14.0 * l.look.y;
    else if (m.a > 0.075) glow = c.rgb * mix(1.6, 6.0, l.look.z);
    oAlbedo = vec4(min(c.rgb, 0.9), 1.0);
    oNormal = vec4(n, -1.0);
    oSurface = vec4(m.r, m.g, 0.0, m.b);
    oGlow = vec4(glow, 1.0);
    vec2 a = now.xy / now.w, q = before.xy / before.w;
    oMotion = (q - a) * vec2(0.5, -0.5);
}
