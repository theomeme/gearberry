shader_type spatial;
render_mode cull_back, depth_draw_never;

uniform sampler2D fundo : hint_screen_texture, repeat_disable, filter_linear;

void fragment() {
    float borda = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 2.4);
    vec2 desvio = NORMAL.xy * min(0.009, 0.021 / max(-VERTEX.z, 0.1));
    vec3 cena = textureLod(fundo, SCREEN_UV - desvio, 0.0).rgb;
    vec3 reflexo = mat3(INV_VIEW_MATRIX) * reflect(-VIEW, NORMAL);
    float brilho = 1.0 - smoothstep(0.015, 0.075, abs(reflexo.y - 0.72));
    ALBEDO = vec3(0.10, 0.18, 0.17);
    ROUGHNESS = 0.17;
    SPECULAR = 0.33;
    EMISSION = cena * vec3(0.77, 0.94, 0.98) * (0.90 - 0.56 * borda)
        + vec3(0.89, 0.96, 1.0) * (0.72 * borda + 0.41 * brilho);
    ALPHA = 0.29 + 0.55 * borda;
}
