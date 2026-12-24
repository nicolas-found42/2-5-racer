shader_type canvas_item;
render_mode unshaded, blend_premul_alpha;

void fragment() {
    // Skia stores the HUD in premultiplied BGRA.
    COLOR = texture(TEXTURE, UV).bgra;
}
