shader_type spatial;
render_mode cull_disabled;

// Balanço dentro da água. Nas plantas ele cresce para a ponta e nos peixes, da cabeça para a cauda.
uniform bool peixe = false;
varying vec3 cor;

vec3 linear(vec3 c) {
    return mix(pow((c + vec3(0.055)) / 1.055, vec3(2.4)), c / 12.92, lessThan(c, vec3(0.04045)));
}

void vertex() {
    // INSTANCE_CUSTOM: fase, ritmo e força.
    float t = TIME * INSTANCE_CUSTOM.y + INSTANCE_CUSTOM.x * 6.283;
    if (peixe) VERTEX.x += sin(t + VERTEX.z * 9.0) * INSTANCE_CUSTOM.z * smoothstep(0.12, -0.24, VERTEX.z);
    else {
        float alto = VERTEX.y * VERTEX.y;
        VERTEX.x += sin(t + VERTEX.y * 2.2) * INSTANCE_CUSTOM.z * alto;
        VERTEX.z += cos(t * 0.8 + VERTEX.y * 1.7) * INSTANCE_CUSTOM.z * alto;
    }
    cor = linear(COLOR.rgb);
}

void fragment() {
    ALBEDO = cor;
    ROUGHNESS = 0.85;
}
