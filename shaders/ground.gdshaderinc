// Wald: Anteil im Kanal A des Rasters
// Bodenarten, von Gelände und Gras gemeinsam genutzt.
uniform sampler2D splat : filter_linear, repeat_disable;     // R Wiese, G Erde, B Wasser
uniform float map_size = 64.0;
const vec3 GRASS_A = vec3(0.43, 0.56, 0.27);
const vec3 GRASS_B = vec3(0.54, 0.60, 0.31);
const vec3 DIRT_A = vec3(0.61, 0.49, 0.34);
const vec3 SAND_A = vec3(0.76, 0.68, 0.51);

// x = Anteil trockene Wiese, y = Anteil Erde
vec4 ground_mix(vec2 p, float n, float worn) {
	vec2 q = p + vec2(sin(p.y * 1.7 + n * 5.0), cos(p.x * 1.9 + n * 4.0)) * 0.35 + (n - 0.45) * 1.6;
	vec4 s = texture(splat, q / map_size);
	return vec4(smoothstep(0.15, 0.85, s.r), max(s.g * (0.8 + 0.5 * n), worn * 1.05), s.b, s.a);
}
