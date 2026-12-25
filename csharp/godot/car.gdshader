shader_type spatial;
render_mode cull_disabled;
uniform sampler2D color_tex : source_color, filter_linear_mipmap; uniform sampler2D material_tex : filter_linear_mipmap;
uniform vec4 rows[15];
uniform float brake;
uniform vec4 hubs[4];
uniform float blur;
varying float radial;
uniform bool ghost = false;
uniform int finish;
vec3 turn_hue(vec3 c, float turns) {
    float a = turns * TAU;
    vec3 k = vec3(0.57735);
    return max(c * cos(a) + cross(k, c) * sin(a) + k * dot(k, c) * (1.0 - cos(a)), vec3(0.0));
}
void vertex() {
    int base = int(round(COLOR.a * 255.0)) * 3;
    radial = -1.0;
    if (base != 0) {
        vec4 hub = hubs[base / 3 - 1];
        radial = length(VERTEX.xz - hub.xz) / max(hub.w, 0.01);
    }
    vec4 x = rows[base], y = rows[base + 1], z = rows[base + 2];
    vec4 p = vec4(VERTEX, 1.0);
    VERTEX = vec3(dot(x, p), dot(z, p), dot(y, p));
    NORMAL = normalize(vec3(dot(x.xyz, NORMAL), dot(z.xyz, NORMAL), dot(y.xyz, NORMAL)));
}
void fragment() {
    if (ghost && mod(floor(FRAGCOORD.x) + floor(FRAGCOORD.y), 3.0) > 0.5) discard;
	vec4 c = texture(color_tex, UV); vec4 m = texture(material_tex, UV); if (c.a < 0.5) discard;
	vec3 n = normalize(NORMAL); if (dot(n, VIEW) < -0.2) n = -n; NORMAL = n;
    if (m.b > 0.9 && m.a < 0.04) {
        float graze = 1.0 - clamp(dot(n, VIEW), 0.0, 1.0);
        if (finish == 7) c.rgb = turn_hue(c.rgb, graze * 0.45);
        if (finish == 2) c.rgb = mix(c.rgb, turn_hue(c.rgb, 0.1) * 1.25, graze * graze);
    }
    // Reduce spoke contrast in the rim at speed. Rubber and the hub cap stay sharp.
    if (radial > 0.0) {
        float rim = smoothstep(0.1, 0.3, radial) * (1.0 - smoothstep(0.64, 0.79, radial));
        c.rgb = mix(c.rgb, vec3(0.145 + 0.05 * radial), blur * rim * 0.82);
        m.r = mix(m.r, 0.6, blur * rim);
    }
    ALBEDO = min(c.rgb, vec3(0.9)); ROUGHNESS = m.r; METALLIC = m.g; CLEARCOAT = m.b; CLEARCOAT_ROUGHNESS = 0.05;
	if (m.a > 0.52) EMISSION = (c.rgb * 0.6 + 0.4) * 3.0; else if (m.a > 0.075) EMISSION = c.rgb * (1.6 + brake * 4.0);
    if (ghost) { ALBEDO = vec3(0.0); EMISSION = vec3(0.04, 1.25, 1.0); }
}
