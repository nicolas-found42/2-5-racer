shader_type spatial;
render_mode unshaded, shadows_disabled, cull_disabled;
void fragment() {
    ALBEDO = vec3(0.005);
    ALPHA = (1.0 - smoothstep(0.05, 0.5, length(UV - 0.5))) * 0.8;
}
