shader_type canvas_item;
render_mode unshaded;
uniform sampler2D scene : hint_screen_texture, repeat_disable, filter_nearest;
uniform sampler2D curve : repeat_disable, filter_linear;
uniform vec3 balance;
uniform vec3 shadows;
uniform vec3 highlights;
uniform float saturation;
uniform float streak;
uniform bool nitro;

float tone(float x) {
    return texture(curve, vec2((x * 255.0 + 0.5) / 256.0, 0.5)).r;
}

void fragment() {
    vec3 rgb = texture(scene, SCREEN_UV).rgb;
    vec3 c = vec3(tone(rgb.r), tone(rgb.g), tone(rgb.b)) * balance;
    float y = dot(c, vec3(0.2126, 0.7152, 0.0722));
    c = mix(vec3(y), c, saturation) + shadows * (1.0-y) * (1.0-y) + highlights * y*y;
    vec2 ray = UV - vec2(0.5, 0.46);
    float angle = atan(ray.y, ray.x) * 26.0 / TAU;
    float line = 1.0 - smoothstep(0.0, 0.025, abs(fract(angle) - 0.5));
    float pulse = fract(TIME * (nitro ? 5.5 : 3.2) + floor(angle) * 0.37);
    float radius = length(ray);
    float edge = smoothstep(0.38, 0.46, radius - 0.12 * pulse);
    c += (nitro ? vec3(0.5, 0.75, 1.0) : vec3(1.0, 0.87, 0.71)) * line * edge * streak * pulse;
    COLOR = vec4(c, 1.0);
}
