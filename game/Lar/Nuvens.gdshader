shader_type spatial;
render_mode unshaded, shadows_disabled, fog_disabled;

// As nuvens atravessam a faixa inteira do céu e reaparecem do outro lado.
uniform float inicio = -480.0;
uniform float largura = 800.0;
uniform float vento = 0.55;
uniform float chuva : hint_range(0.0, 1.0) = 0.0;
varying vec3 normal_mundo;

void vertex() {
    float x = MODEL_MATRIX[3].x;
    float novo = mod(x + TIME * vento - inicio, largura) + inicio;
    // Some aos poucos nas duas pontas do percurso.
    float ponta = smoothstep(0.0, 70.0, min(novo - inicio, inicio + largura - novo));
    normal_mundo = normalize(MODEL_NORMAL_MATRIX * NORMAL);
    vec3 mundo = (MODEL_MATRIX * vec4(VERTEX * ponta, 1.0)).xyz + vec3(novo - x, 0.0, 0.0);
    VERTEX = (inverse(MODEL_MATRIX) * vec4(mundo, 1.0)).xyz;
}

void fragment() {
    float luz = clamp(normal_mundo.y * 0.62 + normal_mundo.x * -0.20 + normal_mundo.z * 0.16 + 0.52, 0.0, 1.0);
    vec3 clara = mix(vec3(0.62, 0.76, 0.87), vec3(1.0, 0.985, 0.94), smoothstep(0.05, 0.85, luz));
    vec3 pesada = mix(vec3(0.23, 0.29, 0.35), vec3(0.45, 0.51, 0.56), luz);
    ALBEDO = mix(clara, pesada, chuva);
}
