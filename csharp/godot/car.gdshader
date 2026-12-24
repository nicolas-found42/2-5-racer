shader_type spatial;
render_mode cull_disabled;
uniform sampler2D color_tex : source_color, filter_linear_mipmap; uniform sampler2D material_tex : filter_linear_mipmap;
uniform vec4 rows[15];
uniform float brake;
void vertex() {
    int base = int(round(COLOR.a * 255.0)) * 3;
    vec4 x = rows[base], y = rows[base + 1], z = rows[base + 2];
    vec4 p = vec4(VERTEX, 1.0);
    VERTEX = vec3(dot(x, p), dot(z, p), dot(y, p));
    NORMAL = normalize(vec3(dot(x.xyz, NORMAL), dot(z.xyz, NORMAL), dot(y.xyz, NORMAL)));
}
void fragment() {
	vec4 c = texture(color_tex, UV); vec4 m = texture(material_tex, UV); if (c.a < 0.5) discard;
	vec3 n = normalize(NORMAL); if (dot(n, VIEW) < -0.2) n = -n; NORMAL = n;
	ALBEDO = min(c.rgb, vec3(0.9)); ROUGHNESS = m.r; METALLIC = m.g; CLEARCOAT = m.b; CLEARCOAT_ROUGHNESS = 0.05;
	if (m.a > 0.52) EMISSION = (c.rgb * 0.6 + 0.4) * 3.0; else if (m.a > 0.075) EMISSION = c.rgb * (1.6 + brake * 4.0);
}
