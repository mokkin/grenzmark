// Bodenarten, von Gelände und Gras gemeinsam genutzt.
uniform sampler2D splat : filter_linear, repeat_disable;     // R trockene Wiese, G Erde, B Nähe zum Meer, A Wald
uniform float map_size = 64.0;
const vec3 LUSH = vec3(0.198, 0.228, 0.086);
const vec3 PALE = vec3(0.318, 0.292, 0.152);
const vec3 HEATH = vec3(0.262, 0.260, 0.118);         // magere Stellen

// x = Anteil trockene Wiese, y = Anteil Erde, z = Strand, w = Wald
vec4 ground_mix(vec2 p, float n, float worn) {
	vec2 q = p + vec2(sin(p.y * 1.7 + n * 5.0), cos(p.x * 1.9 + n * 4.0)) * 0.35 + (n - 0.45) * 1.6;
	vec4 s = texture(splat, q / map_size);
	return vec4(smoothstep(0.02, 0.98, s.r + (n - 0.45) * 0.5), max(s.g * (0.8 + 0.5 * n), worn * 1.05), s.b, s.a);
}
// Farbe der Wiese an dieser Stelle; danach färben sich auch die Halme. Großflächig wechseln satte Senken mit ausgeblichenen Kuppen.
vec3 meadow(vec2 p, float dry) {
	float wide = textureLod(detail, vec3(p * 0.017 + 0.2, NOISE), 3.0).r, near = textureLod(detail, vec3(p.yx * 0.071 + 0.6, NOISE), 2.0).r;
	vec3 c = mix(LUSH, PALE, clamp(dry + (near - 0.45) * 0.9, 0.0, 1.0));
	return c * mix(vec3(0.74, 0.84, 0.86), vec3(1.20, 1.10, 1.0), smoothstep(0.38, 0.58, wide));
}
