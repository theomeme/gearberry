shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, depth_draw_never, blend_mix;

// Cada gota tem um lugar fixo no mundo. O quadrado visível acompanha o jogador ou a câmera aérea.
uniform vec3 centro;
uniform float lado = 34.0;
uniform float altura = 13.0;
uniform float espessura = 1.0;
uniform float forca : hint_range(0.0, 1.0) = 0.0;
// Telhados em x e z. A chuva não entra na casa nem nos galpões.
uniform vec4 cobertas[11];
uniform int quantas = 4;

void vertex() {
    vec3 sorte = INSTANCE_CUSTOM.xyz;
    float y = fract(sorte.y - TIME * (0.78 + 0.30 * sorte.x)) * altura;
    vec2 p = centro.xz + (fract(sorte.xz - centro.xz / lado) - 0.5) * lado;
    p.x += y * 0.10;
    bool abrigada = INSTANCE_CUSTOM.w > forca;
    for (int i = 0; i < quantas; i++)
        if (p.x > cobertas[i].x && p.y > cobertas[i].y && p.x < cobertas[i].z && p.y < cobertas[i].w) abrigada = true;
    // De tão perto, uma gota viraria uma faixa branca na tela.
    if (distance(CAMERA_POSITION_WORLD, vec3(p.x, y, p.y)) < 2.2) abrigada = true;
    vec3 gota = VERTEX * vec3(espessura, 1.0, espessura);
    gota.x += gota.y * 0.10;
    VERTEX = abrigada ? vec3(0.0, -200.0, 0.0) : vec3(p.x, y, p.y) + gota;
}

void fragment() {
    ALBEDO = vec3(0.74, 0.87, 0.95);
    ALPHA = 0.55;
}
