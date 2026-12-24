shader_type spatial;
render_mode cull_disabled, specular_disabled;

// Todos os campos do mesmo tamanho repetem a mesma malha. Cada um informa em que ponto está.
instance uniform float crescimento = 1.0;
// Onde o pórtico está, em metros, e o lado já cortado. Zero quando a colheita não começou.
instance uniform float corte = 0.0;
instance uniform float lado = 0.0;
// Quem anda pelo campo afasta as hastes.
uniform vec3 visitante = vec3(0.0, -99.0, 0.0);
varying vec3 tom;

void vertex() {
    vec3 pe = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz;
    float acaso = INSTANCE_CUSTOM.y;
    float idade = clamp(crescimento * 1.08 - 0.08 * acaso, 0.0, 1.0);
    bool espiga = COLOR.r > 0.5;
    float altura = mix(0.13, 1.0, smoothstep(0.0, 0.8, idade));
    float cheia = smoothstep(0.42, 0.82, idade);
    float ouro = smoothstep(0.55, 1.0, idade);
    if ((INSTANCE_CUSTOM.x - corte) * lado > 0.0) {
        altura = 0.15;
        cheia = 0.0;
        ouro = 0.8;
    }
    // A espiga nasce do ponto em que se prende à haste.
    vec3 base = vec3(UV.x, UV2.x, UV.y);
    if (espiga) VERTEX = base + (VERTEX - base) * cheia;
    float topo = VERTEX.y;
    VERTEX.y *= altura;
    vec3 verde = espiga ? vec3(0.50, 0.66, 0.20) : vec3(0.22, 0.46, 0.08);
    vec3 maduro = espiga ? vec3(1.0, 0.64, 0.12) : vec3(0.95, 0.56, 0.12);
    tom = mix(verde, maduro, ouro) * mix(0.5, 1.0, smoothstep(0.0, 0.75, topo)) * (0.86 + 0.26 * acaso);
    float onda = sin(TIME * 1.5 + pe.x * 0.55 + pe.z * 0.4) + 0.45 * sin(TIME * 2.9 + pe.z * 1.3);
    vec3 desvio = vec3(0.075, 0.0, 0.035) * onda;
    vec2 longe = pe.xz - visitante.xz;
    desvio.xz += normalize(longe + vec2(0.001)) * 0.55 * (1.0 - smoothstep(0.25, 0.95, length(longe)));
    VERTEX += inverse(mat3(MODEL_MATRIX)) * desvio * topo * topo * altura;
}

void fragment() {
    // O motor inverte a normal do verso. Em uma haste fina, os dois lados recebem a mesma luz.
    if (!FRONT_FACING) NORMAL = -NORMAL;
    ALBEDO = tom;
    ROUGHNESS = 1.0;
}
