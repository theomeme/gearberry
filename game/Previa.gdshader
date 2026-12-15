shader_type spatial;
render_mode unshaded, cull_back;

void fragment() {
    float borda = pow(1.0 - abs(dot(NORMAL, VIEW)), 1.4);
    ALBEDO = mix(vec3(.02, .89, .52), vec3(.78, 1., .87), borda);
    ALPHA = .35 + .65 * borda;
}
