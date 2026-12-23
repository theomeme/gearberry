shader_type sky;

// Direção até o sol e quantidade de chuva, atualizadas por Clima.cs.
uniform vec3 sol = vec3(0.0, 1.0, 0.0);
uniform float chuva : hint_range(0.0, 1.0) = 0.0;
uniform vec3 horizonte : source_color = vec3(0.90, 0.95, 0.92);
uniform vec3 meio : source_color = vec3(0.60, 0.83, 0.94);
uniform vec3 alto : source_color = vec3(0.29, 0.60, 0.87);

void sky() {
    float h = EYEDIR.y;
    vec3 limpo = mix(horizonte, meio, smoothstep(-0.03, 0.24, h));
    limpo = mix(limpo, alto, smoothstep(0.14, 0.86, h));
    float perto = max(dot(EYEDIR, sol), 0.0);
    limpo += vec3(1.0, 0.72, 0.36) * (0.13 * pow(perto, 7.0) + 0.30 * pow(perto, 120.0));
    limpo = mix(limpo, vec3(1.0, 0.95, 0.80), smoothstep(0.99900, 0.99935, perto));
    vec3 nublado = mix(vec3(0.50, 0.58, 0.63), vec3(0.30, 0.38, 0.46), smoothstep(-0.02, 0.70, h));
    COLOR = mix(limpo, nublado, chuva);
}
