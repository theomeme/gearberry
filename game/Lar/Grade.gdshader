shader_type spatial;
render_mode unshaded, depth_draw_never, shadows_disabled, fog_disabled, cull_disabled;

// Linhas finas sobre o terreno. Só aparecem na câmera aérea e ficam mais fortes perto do cursor.
uniform float passo = 1.0;
uniform vec2 origem = vec2(0.0);
uniform vec4 limites = vec4(-164.0, -29.0, 22.0, 18.0);
uniform vec3 cor : source_color = vec3(1.0, 0.98, 0.86);
uniform vec2 cursor = vec2(9999.0);
uniform float alcance = 9.0;
uniform float elevacao = 0.04;
uniform float plano : hint_range(0.0, 1.0) = 0.0;
uniform float moldura = 0.0;
uniform bool mostrar_ocupado = false;
uniform sampler2D ocupado : filter_nearest, repeat_disable, hint_default_black;
varying vec2 chao;

void vertex() {
    VERTEX.y = mix(VERTEX.y, 0.0, plano) + elevacao;
    chao = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz;
}

float linhas(vec2 p, float espessura) {
    vec2 largura = max(fwidth(p), vec2(0.0001));
    vec2 d = abs(fract(p - 0.5) - 0.5) / largura;
    float linha = 1.0 - smoothstep(espessura - 0.7, espessura + 0.7, min(d.x, d.y));
    // De longe as linhas somem antes de virarem uma mancha.
    return linha * (1.0 - smoothstep(0.09, 0.24, max(largura.x, largura.y)));
}

void fragment() {
    float perto = 1.0 - smoothstep(0.0, alcance, distance(chao, cursor));
    vec2 p = (chao - origem) / passo;
    float alfa = linhas(p, 0.75) * (0.17 + 0.42 * perto);
    alfa = max(alfa, linhas(p / 5.0, 0.95) * (moldura > 0.0 ? 0.0 : 0.22 + 0.24 * perto));
    vec2 margem = min(chao - limites.xy, limites.zw - chao);
    float beira = min(margem.x, margem.y);
    if (beira < -0.02) discard;
    alfa = max(alfa, moldura * (1.0 - smoothstep(0.05, 0.09, beira)));
    ALBEDO = cor;
    if (mostrar_ocupado) {
        ivec2 metro = ivec2(round(chao)) + ivec2(164, 29);
        if (texelFetch(ocupado, metro, 0).r > 0.5) {
            float faixa = smoothstep(0.42, 0.5, abs(fract((chao.x + chao.y) * 0.9) - 0.5) * 2.0);
            ALBEDO = mix(cor, vec3(0.93, 0.27, 0.16), 0.85);
            alfa = max(alfa * 0.5, 0.16 + 0.17 * faixa);
        }
    }
    ALPHA = alfa;
}
