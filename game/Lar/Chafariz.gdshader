shader_type spatial;
render_mode shadows_disabled;

// Água do chafariz. UV.y acompanha a corrente nos fios e o raio nos espelhos, que têm UV.x negativo.
// O relógio da fazenda também controla pausa e aceleração.
uniform float tempo;
// Cores escolhidas em Enfeites.cs.
uniform vec3 clara : source_color;
uniform vec3 funda : source_color;

void fragment() {
    bool espelho = UV.x < 0.0;
    float onda = espelho ? fract(UV.y * 3.4 - tempo * 0.6) : fract(UV.y * 2.0 - tempo * 2.1 + UV.x);
    float crista = smoothstep(0.5, 0.75, onda) * (1.0 - smoothstep(0.85, 1.0, onda));
    ALBEDO = mix(funda, clara, espelho ? 0.12 + 0.45 * crista : 0.45 + 0.55 * crista);
    // A luz atravessa os fios. Sem isso, o lado da sombra parece um cano.
    EMISSION = espelho ? vec3(0.0) : ALBEDO * 0.3;
    ROUGHNESS = 0.3;
    SPECULAR = 0.6;
}
