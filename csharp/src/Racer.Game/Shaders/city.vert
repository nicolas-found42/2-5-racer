#version 450
#include "common.glsl"
FRAME_BLOCK(1)
layout(location = 0) in vec3 inPos;
layout(location = 1) in vec4 inNormal;
layout(location = 2) in vec2 inUv;
layout(location = 3) in uvec4 inMat;
layout(location = 4) in vec4 inColor;
layout(location = 0) out vec3 pos;
layout(location = 1) out vec3 normal;
layout(location = 2) out vec2 uv;
layout(location = 3) flat out uvec4 mat;
layout(location = 4) out vec4 color;
layout(location = 5) out vec4 now;
layout(location = 6) out vec4 before;
void main() {
    pos = inPos; normal = inNormal.xyz; uv = inUv; mat = inMat; color = inColor;
    vec3 v = inPos - f.eye.xyz, p = inPos - f.pEye.xyz;
    now = clipFrom(v, f.right.xyz, f.up.xyz, f.fwd.xyz, f.right.w, f.up.w, vec2(0));
    before = clipFrom(p, f.pRight.xyz, f.pUp.xyz, f.pFwd.xyz, f.pRight.w, f.pUp.w, vec2(0));
    gl_Position = now + vec4(f.jitter.xy * now.w, 0, 0);
}
