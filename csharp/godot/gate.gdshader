shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_add;

void vertex() {
    vec3 right = normalize(vec3(INV_VIEW_MATRIX[0].x, 0.0, INV_VIEW_MATRIX[0].z));
    MODELVIEW_MATRIX = VIEW_MATRIX * mat4(vec4(right * length(MODEL_MATRIX[0].xyz), 0.0),
        MODEL_MATRIX[1], INV_VIEW_MATRIX[2], MODEL_MATRIX[3]);
}

void fragment() {
    float d = abs(UV.x - 0.5) * 2.0;
    float beam = exp(-d * 4.0) + 0.35 * exp(-d * 18.0);
    ALBEDO = COLOR.rgb * 2.5;
    ALPHA = COLOR.a * beam * UV.y * UV.y;
}
