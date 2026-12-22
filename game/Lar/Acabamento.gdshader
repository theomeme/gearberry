shader_type spatial;

uniform vec4 cor : source_color;
uniform int tipo : hint_enum("Reboco","Madeira","Tecido","Metal","Pintura","Piso","Pelo","Abóbada") = 0;

const int REBOCO = 0;
const int TECIDO = 2;
const int METAL = 3;
const int PINTURA = 4;
const int PISO = 5;
const int PELO = 6;
const int ABOBADA = 7;

varying vec2 metros;
varying float semente;
varying vec4 tabua;

float hash(vec2 p) {
    vec3 a = fract(p.xyx * 0.1031);
    a += dot(a, a.yzx + 33.33);
    return fract((a.x + a.y) * a.z);
}

float ruido(vec2 p) {
    vec2 i = floor(p), u = fract(p);
    u = u * u * (3.0 - 2.0 * u);
    return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), u.x),
               mix(hash(i + vec2(0.0, 1.0)), hash(i + 1.0), u.x), u.y) - 0.5;
}

void vertex() {
    vec3 tamanho = vec3(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[1].xyz),
                        length(MODEL_MATRIX[2].xyz));
    vec3 p = VERTEX * tamanho;
    tabua = vec4(p.xz, tamanho.xz * 0.5);
    vec3 centro = MODEL_MATRIX[3].xyz;
    vec2 chave = (tipo == METAL || tipo == PINTURA) ? round(tamanho.xy * 1000.0)
                                         : centro.xz + centro.y * vec2(2.17, 3.41);
    semente = hash(chave) - 0.5;

    if (tipo == REBOCO || tipo == ABOBADA) {
        vec3 mundo = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
        if (tipo == ABOBADA) tabua.y = max(mundo.y - 2.85, 0.0);
        metros = vec2(mundo.x + mundo.z, mundo.y + 0.5 * (mundo.x - mundo.z));
    } else if (tipo == TECIDO || tipo == PELO) {
        metros = p.xz + p.y * vec2(0.71, 0.83);
    } else if (tipo == METAL) {
        metros = p.xy + p.z * vec2(0.8, 0.21) + semente;
    } else {
        if (tamanho.y > max(tamanho.x, tamanho.z)) {
            p = p.yxz;
        } else if (tamanho.z > tamanho.x) {
            p = p.zyx;
        }
        metros = vec2(p.x, p.z + 0.83 * p.y) + semente * 11.0;
    }
}

float detalhe(vec2 p) {
    vec2 pixel = fwidth(p);
    return 1.0 - smoothstep(0.35, 0.95, max(pixel.x, pixel.y));
}

void fragment() {
    if (tipo == ABOBADA) {
        vec2 arco = vec2(tabua.x / tabua.z, tabua.y / 1.6);
        if (dot(arco, arco) > 1.025) discard;
    }
    vec2 p = metros;
    float mancha = ruido(p * 3.7);
    float tom = 1.0;
    float altura = 0.0;
    float fino = 0.0;
    float visivel = 1.0;
    METALLIC = 0.0;

    if (tipo == REBOCO || tipo == ABOBADA) {
        float massa = ruido(p * 19.0 + mancha);
        visivel = detalhe(p * 155.0);
        float grao = ruido(p * 155.0);
        tom += 0.18 * mancha + 0.12 * massa + 0.14 * grao * visivel;
        altura = 0.002 * massa;
        fino = 0.00065 * grao;
        ROUGHNESS = 0.87 + 0.12 * massa;
    } else if (tipo == PELO) {
        vec2 pelo = vec2(p.x + 0.025 * mancha, p.y) * vec2(188.0, 42.0);
        visivel = detalhe(pelo);
        float tufo = ruido(pelo * 0.32);
        float fio = ruido(pelo);
        tom += 0.16 * mancha + 0.15 * tufo + 0.29 * fio * visivel;
        fino = 0.0005 * fio;
        ROUGHNESS = 0.95;
        RIM = 0.085;
        RIM_TINT = 0.83;
    } else if (tipo == TECIDO) {
        vec2 fios = p * vec2(73.0, 87.0);
        visivel = detalhe(fios * 2.0);
        vec2 onda = sin(fios * TAU);
        float trama = onda.x * onda.y + 0.35 * (onda.x + onda.y);
        float la = ruido(p * 42.0);
        float urdume = sin(p.x * 124.0 + la) * sin(p.y * 120.0);
        tom += (0.17 * urdume + 0.32 * ruido(p * 78.0)) * detalhe(p * 38.0);
        tom += 0.26 * mancha + 0.49 * la + 0.13 * trama * visivel;
        altura = 0.0034 * la + 0.001 * urdume;
        fino = 0.00042 * trama;
        ROUGHNESS = 0.91 + 0.11 * la;
    } else if (tipo == METAL) {
        float patina = smoothstep(0.08, 0.45, mancha + 0.53 * ruido(p * 26.0));
        vec2 escova = p * vec2(9.0, 285.0);
        visivel = detalhe(escova);
        float risco = ruido(escova);
        tom += 0.09 * semente - 0.22 * patina + 0.16 * risco * visivel;
        fino = 0.00019 * risco;
        METALLIC = 0.68 - 0.35 * patina;
        ROUGHNESS = 0.29 + 0.24 * patina + 0.2 * risco * visivel;
    } else {
        float curva = p.y + 0.033 * ruido(p * vec2(1.6, 4.3)) + 0.009 * mancha;
        vec2 veio = vec2(p.x * 2.9, curva * 31.0);
        float fibra = ruido(veio);
        vec2 poros = veio * vec2(4.0, 5.7) + fibra;
        visivel = detalhe(poros);
        float poro = ruido(poros);
        float anel = sin((curva + fibra * 0.01) * 286.0);
        tom += 0.13 * anel * detalhe(veio * 1.6);
        float verniz = tipo == PINTURA ? 0.38 : 1.0;
        tom += 0.12 * semente + 0.17 * mancha
             + verniz * (0.59 * fibra + 0.54 * poro * visivel);
        altura = verniz * 0.0032 * fibra;
        fino = verniz * 0.00072 * poro;
        ROUGHNESS = (tipo == PINTURA ? 0.49 : 0.62) - 0.21 * fibra + 0.1 * mancha;

        if (tipo == PISO) {
            vec2 margem = tabua.zw - abs(tabua.xy);
            float borda = min(margem.x, margem.y);
            float faixa = max(0.007, fwidth(borda));
            float fenda = 1.0 - smoothstep(0.0, faixa, borda);
            float desgaste = (1.0 - smoothstep(0.003, 0.025, borda)) * (0.5 + fibra);
            tom += 0.26 * desgaste - 0.91 * fenda * (0.007 / faixa);
            altura -= 0.0015 * (1.0 - smoothstep(0.0, 0.009, borda));
            ROUGHNESS += 0.12 * desgaste;
        }
    }

    vec3 x = cross(dFdy(VERTEX), NORMAL);
    vec3 y = cross(NORMAL, dFdx(VERTEX));
    float det = dot(dFdx(VERTEX), x);
    vec2 dh = vec2(dFdx(altura), dFdy(altura)) + visivel * vec2(dFdx(fino), dFdy(fino));
    NORMAL = normalize(NORMAL - (dh.x * x + dh.y * y) * sign(det) / max(abs(det), 1e-10));
    ALBEDO = cor.rgb * tom;
}
