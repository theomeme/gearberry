shader_type spatial;
render_mode unshaded, cull_back;
uniform float realce = 0.0;

// As bordas refletem mais luz. O centro fica claro para acompanhar a fruta.
void fragment() {
    float borda = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 1.8);
    vec3 reflexo = reflect(-VIEW, NORMAL);
    float faixa = smoothstep(0.89, 0.96, reflexo.y) * (1.0 - smoothstep(0.97, 1.0, reflexo.y));
    float linha = 1.0 - smoothstep(0.0, 0.03, abs(reflexo.y - 0.78));
    float luz = max(faixa, linha);
    ALBEDO = mix(vec3(0.06, 0.65, 0.87), vec3(0.88, 1.0, 1.0), max(luz, borda));
    ALPHA = clamp(0.16 + realce + 0.84 * borda + 0.56 * luz, 0.0, 1.0);
}
