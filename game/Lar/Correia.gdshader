shader_type spatial;

// Coordenada local em metros. O relógio da fazenda também controla pausa e aceleração.
uniform float deslocamento;
varying vec3 local;
void vertex() {
    local = VERTEX;
}
void fragment() {
    float faixa = fract(local.x - deslocamento + abs(local.z) * 0.60);
    float seta = smoothstep(0.26,0.30,faixa) * (1.0-smoothstep(0.42,0.46,faixa));
    float borda = smoothstep(0.28,0.29,abs(local.z));
    float emenda = smoothstep(0.9,0.98,fract((local.x - deslocamento)*2.0));
    vec3 base = mix(vec3(0.035,0.125,0.135),vec3(0.025,0.065,0.075),emenda);
    vec3 tinta = mix(vec3(0.23,0.75,0.60),vec3(1.0,0.54,0.095),borda);
    ALBEDO = mix(base,tinta,seta);
    EMISSION = tinta * seta * 0.35;
    ROUGHNESS = 0.85;
}
