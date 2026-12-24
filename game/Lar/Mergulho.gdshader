shader_type canvas_item;

// O que a água faz com a vista de quem está dentro dela.
uniform float quanto : hint_range(0.0, 1.0) = 0.0;

void fragment() {
    vec2 q = UV - 0.5;
    float t = TIME * 0.4;
    // Faixas de luz que descem da superfície.
    float raio = sin(q.x * 9.0 + q.y * 3.0 + t) * sin(q.x * 5.0 - q.y * 2.0 - 1.3 * t);
    float luz = smoothstep(0.35, 1.0, raio) * smoothstep(0.35, -0.5, q.y) * 0.10;
    float beira = smoothstep(0.25, 0.85, length(q * vec2(1.1, 1.0)));
    COLOR = vec4(mix(vec3(0.05, 0.36, 0.40), vec3(0.75, 1.0, 0.92), luz * 4.0), (0.13 + 0.34 * beira + luz) * quanto);
}
