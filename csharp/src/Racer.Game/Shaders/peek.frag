#version 450
// A small copy of depth for the effects still drawn on the processor, as 1 / distance in world units. 0.3 is NEAR in common.glsl.
layout(set = 2, binding = 0) uniform sampler2D depthTex;
layout(location = 0) in vec2 uv;
layout(location = 0) out float o;
void main() { o = texture(depthTex, uv).r / (0.3 * 7.5); }
