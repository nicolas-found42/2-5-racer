shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never;

void vertex() {
    float size = length(MODEL_MATRIX[0].xyz);
    MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0] * size, INV_VIEW_MATRIX[1] * size,
        INV_VIEW_MATRIX[2], MODEL_MATRIX[3]);
}

void fragment() {
    float falloff = 1.0 - smoothstep(0.0, 0.5, length(UV - 0.5));
    ALBEDO = COLOR.rgb * (1.0 + 2.0 * COLOR.a);
    ALPHA = falloff * COLOR.a;
}
