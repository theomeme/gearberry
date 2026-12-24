shader_type spatial;

// O fundo do lago. UV.x traz a fundura, em metros. A areia da margem é a mesma das trilhas.
uniform float chuva : hint_range(0.0, 1.0) = 0.0;
uniform vec3 areia : source_color;
uniform vec3 limo : source_color;
varying vec2 p;

void vertex() {
    p = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz;
}

vec2 sorte(vec2 c) {
    vec3 h = fract(vec3(c.xyx) * vec3(0.1031, 0.1030, 0.0973));
    h += dot(h, h.yzx + 33.33);
    return fract((h.xx + h.yz) * h.zy);
}

// Luz dobrada pela superfície: as bordas de células que se movem devagar. Bastam as quatro células
// em volta do ponto. As outras só ficam perto quando a luz já se apagou.
float reflexos(vec2 q, float t) {
    vec2 casa = floor(q - 0.5), f = q - casa;
    float a = 4.0, b = 4.0;
    for (int j = 0; j < 2; j++)
        for (int i = 0; i < 2; i++) {
            vec2 g = vec2(float(i), float(j));
            vec2 v = g + 0.5 + 0.38 * sin(t + 6.283 * sorte(casa + g)) - f;
            float d = dot(v, v);
            if (d < a) { b = a; a = d; } else if (d < b) b = d;
        }
    return pow(1.0 - clamp(sqrt(b) - sqrt(a), 0.0, 1.0), 6.0);
}

void fragment() {
    float fundo = UV.x;
    vec3 cor = mix(areia, limo, smoothstep(0.15, 1.9, fundo));
    // A areia fica escura onde a água acabou de passar.
    cor *= mix(1.0, 0.80, smoothstep(-0.10, 0.02, fundo) * (1.0 - 0.6 * smoothstep(0.1, 0.7, fundo)));
    ALBEDO = cor;
    // Duas malhas que se cruzam. Só onde elas se encontram a luz fica forte.
    float forca = 0.30 * smoothstep(0.04, 0.4, fundo) * (1.0 - 0.45 * smoothstep(1.0, 2.2, fundo)) * (1.0 - 0.85 * chuva);
    if (forca > 0.0) {
        vec2 q = p + 0.09 * sin(p.yx * 2.6 + TIME * 0.5);
        float luz = reflexos(q * 1.9, TIME * 0.7);
        if (luz > 0.01) luz = luz * 0.22 + 1.5 * luz * reflexos(q * 1.35 + 7.3, 2.0 - TIME * 0.55);
        EMISSION = vec3(0.80, 1.0, 0.82) * luz * forca;
    }
    ROUGHNESS = 1.0;
}
