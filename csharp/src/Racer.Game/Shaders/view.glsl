// Going between the screen and the world. Needs FRAME_BLOCK and depthTex.
vec3 rayAt(vec2 uv) {
    vec2 ndc = vec2(uv.x * 2.0 - 1.0, 1.0 - uv.y * 2.0) - f.jitter.xy;
    return f.fwd.xyz + f.right.xyz * ndc.x * f.right.w + f.up.xyz * ndc.y * f.up.w;
}
float depthAt(vec2 uv) { return textureLod(depthTex, uv, 0.0).r; }
float metres(float depth) { return NEAR / max(depth, 1e-6); }
// Screen position and distance ahead of a world point; z is behind the camera when not positive.
vec3 toScreen(vec3 p) {
    vec4 c = clipFrom(p - f.eye.xyz, f.right.xyz, f.up.xyz, f.fwd.xyz, f.right.w, f.up.w, f.jitter.xy);
    return vec3(c.x / c.w * 0.5 + 0.5, 0.5 - c.y / c.w * 0.5, c.w);
}
vec3 toLastScreen(vec3 p) {
    vec4 c = clipFrom(p - f.pEye.xyz, f.pRight.xyz, f.pUp.xyz, f.pFwd.xyz, f.pRight.w, f.pUp.w, vec2(0));
    return vec3(c.x / c.w * 0.5 + 0.5, 0.5 - c.y / c.w * 0.5, c.w);
}
