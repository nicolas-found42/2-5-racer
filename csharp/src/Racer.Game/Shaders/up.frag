#version 450
// Bloom, on the way up: a 3x3 tent.
layout(set = 2, binding = 0) uniform sampler2D src;
layout(set = 3, binding = 0) uniform Step { vec4 px; } s;
layout(location = 0) in vec2 uv;
layout(location = 0) out vec4 o;
vec3 t(float x, float y) { return texture(src, uv + vec2(x, y) * s.px.xy).rgb; }
void main() {
    vec3 c = t(0, 0) * 4.0 + (t(-1, 0) + t(1, 0) + t(0, -1) + t(0, 1)) * 2.0 + t(-1, -1) + t(1, -1) + t(-1, 1) + t(1, 1);
    o = vec4(c / 16.0 * s.px.z, 1.0);
}
