shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, diffuse_lambert, specular_disabled;
#include "common.gdshaderinc"
// Fische dicht unter der Oberfläche: dunkle Rücken, ab und zu blitzt eine Flanke. INSTANCE_CUSTOM: x Eigenart, y Deckkraft, z Schlagzahl.
uniform float clock = 0.0;
varying vec3 world;
varying flat vec3 own;

void vertex() {
	own = INSTANCE_CUSTOM.xyz;
	float back = clamp(UV.x, 0.0, 1.0);               // 0 = Maul, 1 = Schwanzflosse
	VERTEX.x += sin(clock * (7.0 + 5.0 * own.z) + own.x * 1.7 - back * 3.6) * 0.115 * back * back;
	world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	NORMAL = vec3(0.0, 1.0, 0.0);
}

void fragment() {
	vec3 f = fog_at(world);
	float seen = f.r * f.r, u = abs(UV.y);
	float dapple = texture(detail, vec3(world.xz * 0.9 + vec2(clock * 0.03, 0.0), float(WATER))).a;
	vec3 c = mix(vec3(0.020, 0.060, 0.075), vec3(0.055, 0.150, 0.170), smoothstep(0.15, 0.95, u));
	// Dreht sich der Fisch auf die Seite, glänzt die Flanke
	float flash = pow(max(0.0, sin(clock * (0.55 + 0.05 * own.z) + own.x * 2.3)), 26.0) * smoothstep(1.0, 0.2, u) * (1.0 - UV.x);
	c = mix(c, vec3(0.72, 0.80, 0.82), flash * 0.75);
	ALBEDO = c * seen * clouds(world, TIME);
	ALPHA = own.y * smoothstep(1.0, 0.30, u) * (0.45 + 0.55 * dapple) * mix(1.0, 0.55, UV.x) + flash * 0.35 * own.y;
	ROUGHNESS = 1.0;
}
