shader_type spatial;
render_mode cull_disabled, depth_draw_never, shadows_disabled, specular_disabled;

// A superfície do lago. UV.x traz a fundura calculada por Nado.Leito, em metros.
uniform float chuva : hint_range(0.0, 1.0) = 0.0;
// Cores escolhidas em Lagoa.cs.
uniform vec3 rasa : source_color;
uniform vec3 funda : source_color;
uniform vec3 ceu : source_color;
uniform vec3 nublado : source_color;
uniform vec3 sol = vec3(0.0, 1.0, 0.0);
// Marolas de quem nada: x, z, idade em segundos e força.
uniform vec4 marolas[10];
uniform int quantas = 0;
varying vec2 p;

const vec2 rumos[4] = { vec2(1.7, 0.6), vec2(-0.9, 2.2), vec2(3.1, -1.9), vec2(-3.8, -3.3) };
const vec4 passos = vec4(0.9, 1.25, 1.7, 2.3);

void vertex() {
    p = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz;
}

vec2 sorte(vec2 c) {
    vec3 h = fract(vec3(c.xyx) * vec3(0.1031, 0.1030, 0.0973));
    h += dot(h, h.yzx + 33.33);
    return fract((h.xx + h.yz) * h.zy);
}

void fragment() {
    float fundo = max(UV.x, 0.0), espuma = 0.0;
    vec2 g = vec2(0.0);
    for (int i = 0; i < 4; i++) g += rumos[i] * cos(dot(p, rumos[i]) + TIME * passos[i]) * 0.018;

    for (int i = 0; i < quantas; i++) {
        vec2 v = p - marolas[i].xy;
        float d = length(v), idade = marolas[i].z, frente = 0.16 + idade * 0.85;
        float anel = exp(-pow((d - frente) * 5.5, 2.0)) * marolas[i].w * max(0.0, 1.0 - idade / 2.6);
        float crista = cos((d - frente) * 19.0);
        g += v / max(d, 0.01) * crista * anel * 0.35;
        espuma += anel * smoothstep(0.55, 0.95, crista) * 0.55;
    }
    // Cada gota abre um círculo pequeno.
    if (chuva > 0.0) {
        for (int i = 0; i < 2; i++) {
            vec2 malha = p * 2.6 + float(i) * vec2(0.37, 0.71), casa = floor(malha), s = sorte(casa + float(i) * 17.0);
            float fase = fract(TIME * (0.9 + 0.5 * s.y) + s.x);
            float d = length(fract(malha) - 0.5 - (s - 0.5) * 0.4);
            espuma += (1.0 - smoothstep(0.02, 0.06, abs(d - fase * 0.34))) * (1.0 - fase) * 0.5 * chuva;
        }
    }
    vec3 n = normalize(vec3(-g.x, 1.0, -g.y));
    vec3 olho = (INV_VIEW_MATRIX * vec4(VIEW, 0.0)).xyz;
    if (FRONT_FACING) {
        float caminho = fundo / max(olho.y, 0.24);
        float turva = 1.0 - exp(-0.85 * caminho);
        float rente = pow(1.0 - clamp(dot(olho, n), 0.0, 1.0), 4.0);
        vec3 cor = mix(rasa, funda, smoothstep(0.1, 1.9, 0.55 * fundo + 0.3 * caminho));
        cor = mix(cor, mix(ceu, nublado, chuva), 0.62 * rente);
        // Riscos claros que aparecem e somem na água funda.
        vec2 malha = p * vec2(0.55, 1.7) + vec2(TIME * 0.05, 0.0), s = sorte(floor(malha));
        vec2 v = fract(malha) - 0.5 - (s - 0.5) * vec2(0.3, 0.5);
        v.y += 0.35 * v.x * v.x;
        float risco = (1.0 - smoothstep(0.2, 1.0, length(v * vec2(2.6 + 2.4 * s.x, 24.0)))) * step(s.y, 0.62);
        espuma += risco * smoothstep(0.0, 0.8, sin(TIME * (0.3 + 0.4 * s.y) + s.x * 40.0)) * smoothstep(0.35, 0.7, fundo) * 0.34 * (1.0 - chuva);
        // O sol se quebra em pontos que piscam com as ondas.
        vec3 fina = normalize(vec3(-g.x * 1.6 + 0.05 * sin(p.x * 13.0 + p.y * 7.0 + TIME * 2.1), 1.0, -g.y * 1.6 + 0.05 * sin(p.y * 15.0 - p.x * 6.0 - TIME * 1.7)));
        float batida = pow(max(dot(reflect(-olho, fina), sol), 0.0), 190.0);
        espuma += smoothstep(0.30, 0.62, batida * (0.55 + 0.45 * sin(p.x * 23.0 + TIME * 3.0) * sin(p.y * 29.0 - TIME * 2.4))) * 0.8 * (1.0 - chuva);
        // A beira branca vai e vem.
        float vaivem = 0.030 + 0.016 * sin(TIME * 0.9 + p.x * 1.9 + 2.0 * sin(p.y * 1.3));
        espuma += (1.0 - smoothstep(vaivem, vaivem + 0.022, fundo)) * 0.8;
        espuma = clamp(espuma, 0.0, 1.0);
        ALBEDO = mix(cor, vec3(0.93, 1.0, 0.97), espuma);
        ALPHA = max(clamp(0.20 + 0.72 * turva + 0.3 * rente, 0.0, 0.95), 0.85 * espuma);
        NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.0)).xyz);
        ROUGHNESS = 1.0;
    } else {
        // De baixo, o céu aparece em uma janela acima da cabeça. Em volta dela, a superfície espelha o fundo.
        float alto = clamp(-olho.y + 0.9 * (n.x + n.z), 0.0, 1.0);
        float janela = smoothstep(0.42, 0.72, alto);
        ALBEDO = vec3(0.0);
        EMISSION = mix(vec3(0.05, 0.30, 0.34), mix(vec3(0.62, 0.90, 0.92), vec3(0.36, 0.50, 0.55), chuva), janela) + 0.25 * espuma;
        ALPHA = mix(0.93, 0.55, janela);
        ROUGHNESS = 1.0;
    }
}
