shader_type spatial;
render_mode cull_disabled;
#include "res://common.gdshaderinc"
#include "res://facade.gdshaderinc"
uniform sampler2DArray color_map : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray surface_map : filter_linear_mipmap_anisotropic, repeat_enable;
uniform float layer_scale[18];
uniform float mood_wet = 0.62;
uniform float glow_gain = 1.0;
varying vec3 pos; varying vec3 nrm; varying flat vec4 mat_; varying vec4 tint_;
void vertex() { vec3 w = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; pos = w.xzy; nrm = NORMAL.xzy; mat_ = CUSTOM0; tint_ = COLOR; }
void tiled(int layer, vec2 p, out vec3 c, out vec3 s) {
	vec2 q = p / layer_scale[layer]; vec2 dx = dFdx(q); vec2 dy = dFdy(q);
	float k = smoothstep(0.35, 0.65, noise2(p * 0.23 + float(layer) * 17.0));
	vec2 q2 = mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8)) * q + vec2(0.37, 0.71);
	c = textureGrad(color_map, vec3(q, float(layer)), dx, dy).rgb; s = textureGrad(surface_map, vec3(q, float(layer)), dx, dy).rgb;
	if (k > 0.0) { c = mix(c, textureGrad(color_map, vec3(q2, float(layer)), dx, dy).rgb, k); s = mix(s, textureGrad(surface_map, vec3(q2, float(layer)), dx, dy).rgb, k); }
}
void fragment() {
	ivec4 mat = ivec4(round(mat_ * 255.0)); int kind = mat.y & 15; int style = mat.y >> 4;
	vec3 n = normalize(nrm); vec3 eye = CAMERA_POSITION_WORLD.xzy; vec3 v = normalize(pos - eye); float dist = length(pos - eye); float wet = mood_wet;
	vec3 t = abs(n.z) > 0.7 ? vec3(1.0, 0.0, 0.0) : normalize(vec3(n.y, -n.x, 0.0)); vec3 b = abs(n.z) > 0.7 ? vec3(0.0, 1.0, 0.0) : vec3(0.0, 0.0, 1.0);
	Surface s; s.metal = 0.0; s.occl = 1.0; s.glow = vec3(0.0); s.normal = n; vec3 c; vec3 m;
	if (kind == 3) { s.albedo = vec3(0.02); s.rough = 0.4; s.glow = tint_.rgb * float(mat.z) * 0.25; }
	else if (kind == 1 || kind == 4) {
		vec2 p = pos.xy; tiled(mat.x, p, c, m);
		float big = fbm(p * 0.045, 4); float mid = fbm(p * 0.31 + 9.0, 3);
		c *= mix(0.62, 1.20, big) * mix(0.86, 1.10, mid);
		vec2 cell = floor(p / vec2(9.0, 7.0)); vec3 patchRnd = hash32(cell);
		vec2 inCell = fract(p / vec2(9.0, 7.0)); vec2 half_ = 0.12 + 0.30 * patchRnd.xy;
		vec2 e = half_ - abs(inCell - 0.5);
		float repair = patchRnd.z > 0.80 ? smoothstep(0.0, 0.01, min(e.x, e.y)) : 0.0;
		c = mix(c, c * 0.62, repair);
		vec2 warp = p + 1.5 * vec2(noise2(p * 0.5), noise2(p * 0.5 + 40.0));
		float crack = abs(noise2(warp * 0.42) - 0.5); crack = 1.0 - smoothstep(0.0, 0.006 + dist * 0.00012, crack);
		crack *= smoothstep(0.55, 0.8, noise2(p * 0.09 + 5.0)) * smoothstep(0.35, 0.6, noise2(p * 0.8)) * exp(-dist * 0.03);
		c *= 1.0 - 0.55 * crack;
		s.albedo = c * tint_.rgb; s.rough = clamp(m.z * 1.02, 0.4, 1.0);
		vec2 bump = (m.xy * 2.0 - 1.0) * exp(-dist * 0.018);
		if (kind == 4) {
		    float wear = smoothstep(0.30, 0.62, m.z * 0.5 + 0.5 * noise2(p * 2.3) - 0.26 * big + 0.12);
		    float gone = smoothstep(0.62, 0.80, fbm(p * 1.7, 3) + 0.25 * noise2(p * 14.0));
		    wear = wear * (1.0 - gone);
		    if (wear < 0.35) discard;
		    s.albedo = mix(s.albedo, tint_.rgb * (0.80 + 0.25 * mid), 0.92); s.rough = 0.55; bump *= 0.45;
		}
		float low = fbm(p * vec2(0.115, 0.13) + 31.0, 4) - 0.10 * m.z;
		float puddle = smoothstep(0.52 - 0.22 * wet, 0.64 - 0.16 * wet, low) * sat(wet * 1.6);
		float damp = wet * mix(0.55, 1.0, smoothstep(0.25, 0.5, low));
		s.albedo *= mix(1.0, 0.52, damp); s.rough = mix(s.rough, mix(0.34, 0.20, damp), damp * 0.85); s.rough = mix(s.rough, 0.045, puddle); bump *= 1.0 - 0.97 * puddle;
		s.normal = normalize(n + vec3(bump * mix(0.85, 0.45, damp), 0.0));
	} else {
		vec2 uvw = UV; vec2 p = kind == 2 ? vec2(uvw.x * float(mat.z), uvw.y * float(mat.w)) * 0.1 : (abs(n.z) > 0.7 ? pos.xy : uvw);
		tiled(mat.x, p, c, m); vec2 bump = (m.xy * 2.0 - 1.0) * exp(-dist * 0.012);
		s.albedo = c * tint_.rgb; s.rough = clamp(m.z, 0.08, 1.0); s.normal = normalize(n + t * bump.x + b * bump.y);
		if (abs(n.z) < 0.7) s.albedo *= mix(0.72, 1.12, fbm(p * vec2(0.6, 0.13), 3)); else { s.albedo *= mix(0.70, 1.15, fbm(p * 0.21, 4)) * mix(1.0, 0.62, wet * 0.6); s.rough = mix(s.rough, 0.38, wet * 0.5); }
		if (kind == 2) s = facade(uvw, vec2(mat.zw) * 0.1, style, tint_.a, v, n, t, s, tint_.rgb, dist, 1.0);
	}
	ALBEDO = s.albedo; ROUGHNESS = s.rough; METALLIC = s.metal; AO = s.occl; EMISSION = s.glow * glow_gain; NORMAL = normalize((VIEW_MATRIX * vec4(s.normal.xzy, 0.0)).xyz);
}
