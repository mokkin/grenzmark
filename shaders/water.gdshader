shader_type spatial;
render_mode blend_mix, depth_draw_never, diffuse_lambert, specular_schlick_ggx, shadows_disabled;
#include "common.gdshaderinc"
varying vec3 world;
varying float depth;

void vertex() {
	depth = UV.x;                                     // Wassertiefe je Ecke
	world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	vec2 p = world.xz;
	float seen = fog_at(world).r; seen *= seen;
	vec4 a = texture(detail, vec3(p * 0.16 + vec2(TIME * 0.016, TIME * 0.011), float(WATER)));
	vec4 b = texture(detail, vec3(p.yx * 0.31 + vec2(-TIME * 0.021, TIME * 0.017), float(WATER)));
	float d = clamp(depth / 0.24, 0.0, 1.0);
	vec3 c = mix(vec3(0.38, 0.66, 0.66), vec3(0.10, 0.36, 0.50), smoothstep(0.1, 1.0, d + (a.r - 0.5) * 0.25));
	// Helle Lichtnetze und Schaum an der Uferlinie
	c += vec3(0.30, 0.36, 0.34) * pow(a.a * b.a, 5.0) * 0.9;
	float wave = sin(depth * 95.0 - TIME * 1.5 + a.r * 5.0) * 0.5 + 0.5;
	float foam = smoothstep(0.075, 0.0, depth) * smoothstep(0.35, 0.75, wave * 0.6 + b.r * 0.6) + smoothstep(0.022, 0.0, depth);
	c = mix(c, vec3(0.93, 0.97, 0.95), clamp(foam, 0.0, 0.85));
	c *= clouds(world, TIME);
	ALBEDO = c * seen;
	EMISSION = (lamplight(c, fog_at(world).b, world, TIME) + vec3(0.55, 0.68, 1.0) * night * pow(a.a * b.a, 4.0) * 0.5) * seen;
	ALPHA = clamp(mix(0.45, 0.93, smoothstep(0.0, 0.7, d)) + foam * 0.5, 0.0, 1.0) * smoothstep(-0.004, 0.012, depth);
	NORMAL_MAP = vec3((a.gb + b.gb) * 0.5, 1.0);
	NORMAL_MAP_DEPTH = 0.55;
	ROUGHNESS = 0.16;
	SPECULAR = 0.7 * seen;
}
