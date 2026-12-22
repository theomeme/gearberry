shader_type spatial;
render_mode cull_disabled;
uniform vec4 cor : source_color;
uniform bool mascara = false;
varying vec3 mundo;
varying vec3 normal_mundo;

void vertex() {
    mundo = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    normal_mundo = MODEL_NORMAL_MATRIX * NORMAL;
}

float folha(vec2 uv) {
    vec2 celula = floor(uv);
    vec3 h = fract(vec3(celula.xyx) * vec3(0.1031, 0.1030, 0.0973));
    h += dot(h, h.yzx + 33.33);
    vec2 s = fract((h.xx + h.yz) * h.zy);
    vec2 p = fract(uv) - 0.5 + (s.yx - 0.5) * 0.30;
    vec2 eixo = normalize(s - 0.5 + vec2(0.0001));
    vec2 q = vec2(dot(p,eixo), dot(p,vec2(-eixo.y,eixo.x)));
    float forma = length(vec2(q.x, 1.87*q.y)) + 0.34*abs(q.y);
    return 1.0 - smoothstep(0.29, 0.48, forma + 0.17*(s.y-0.5));
}

void fragment() {
    if (mascara) {
        vec2 p = mundo.xz;
        float ramo = sin(p.x*2.7 + 1.5*sin(p.y*1.8)) + cos(2.3*p.y + sin(4.3*p.x));
        float recorte = folha(p*4.4) + folha(p*vec2(3.4,4.5)+p.yx*vec2(.8,-.8));
        if (recorte + 0.39*ramo < 0.63) discard;
    } else {
        vec2 p = vec2(mundo.x + mundo.z * 0.58, mundo.y + mundo.z * 0.69);
        p += 0.03 * sin(13.0*p.yx + sin(p*8.0));
        float detalhe = folha(p * 9.0) + 0.65*folha(p * 16.3 + p.yx*vec2(.9,-.9));
        vec3 n = normalize(normal_mundo);
        float topo = smoothstep(-.95, .75, n.y);
        float contorno = abs(dot(NORMAL,VIEW));
        if (contorno < .40 && detalhe < .8 - contorno * 1.85) discard;
        ALBEDO = cor.rgb * (.78 + .61*detalhe) * (.85 + .62*topo);
        BACKLIGHT = cor.rgb * (0.24 + detalhe*.29);
        EMISSION = cor.rgb * (.09 + .22 * topo) * (.52 + detalhe);
        ROUGHNESS = .93;
    }
}
