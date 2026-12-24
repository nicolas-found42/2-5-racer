#version 450
// A car: its body and four wheels each move as one piece.
#extension GL_GOOGLE_include_directive : require
#include "common.glsl"
FRAME_BLOCK(1)
layout(set = 1, binding = 1) uniform Car { vec4 now_[15]; vec4 before_[15]; } car; // three rows for each piece
layout(location = 0) in vec3 inPos;
layout(location = 1) in vec4 inNormal; // w: which piece
layout(location = 2) in vec2 inUv;
layout(location = 0) out vec3 pos;
layout(location = 1) out vec3 normal;
layout(location = 2) out vec2 uv;
layout(location = 3) out vec4 now;
layout(location = 4) out vec4 before;
void main() {
    int k = int(inNormal.w * 127.0 + 0.5) * 3; vec4 p = vec4(inPos, 1), n = vec4(inNormal.xyz, 0);
    pos = vec3(dot(car.now_[k], p), dot(car.now_[k + 1], p), dot(car.now_[k + 2], p));
    vec3 old = vec3(dot(car.before_[k], p), dot(car.before_[k + 1], p), dot(car.before_[k + 2], p));
    normal = vec3(dot(car.now_[k], n), dot(car.now_[k + 1], n), dot(car.now_[k + 2], n)); uv = inUv;
    now = clipFrom(pos - f.eye.xyz, f.right.xyz, f.up.xyz, f.fwd.xyz, f.right.w, f.up.w, vec2(0));
    before = clipFrom(old - f.pEye.xyz, f.pRight.xyz, f.pUp.xyz, f.pFwd.xyz, f.pRight.w, f.pUp.w, vec2(0));
    gl_Position = now + vec4(f.jitter.xy * now.w, 0, 0);
}
