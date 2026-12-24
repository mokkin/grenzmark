shader_type spatial;
render_mode diffuse_lambert, specular_schlick_ggx;
#include "common.gdshaderinc"
#include "ground.gdshaderinc"
varying vec3 world;

void vertex() {
	world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	vec2 p = vec2(world.x, -world.z);
	// Gräben und Fallgruben sind Löcher im Gelände, darin liegt das Modell der Grube
	if (fog_scale > 0.0 && texelFetch(fog_map, ivec2(floor(p)), 0).a > 0.5) discard;
	vec3 f = fog_at(world);
	float seen = f.r * f.r;
	vec4 g1 = texture(detail, vec3(p * 0.47, float(GRASS))), g2 = texture(detail, vec3(p.yx * 0.113, float(GRASS)));
	vec4 d1 = texture(detail, vec3(p * 0.43, float(DIRT))), d2 = texture(detail, vec3(p.yx * 0.12 + 0.3, float(DIRT)));
	vec4 w = ground_mix(p, g2.r, f.g);
	vec3 grass = mix(GRASS_A, GRASS_B, w.x) * (0.22 + 1.05 * g1.r + 0.62 * g2.r);
	// Großflächige Unterschiede: satte Senken, ausgeblichene Kuppen
	float wide = textureLod(detail, vec3(p * 0.017 + 0.2, float(GRASS)), 3.0).r;
	grass *= mix(vec3(0.80, 0.86, 0.84), vec3(1.14, 1.08, 1.0), smoothstep(0.38, 0.58, wide));
	vec3 dirt = DIRT_A * (0.2 + 1.1 * d1.r + 0.55 * d2.r);
	float e = smoothstep(0.32, 0.68, w.y + (d1.r - g1.r) * 0.55);
	vec3 c = mix(grass, dirt, e);
	// Waldboden: Laub, Moos und Nadeln
	float wood = smoothstep(0.12, 0.62, w.w + (g1.r - 0.45) * 0.5) * (1.0 - e);
	vec3 litter = mix(vec3(0.29, 0.215, 0.13), vec3(0.20, 0.245, 0.105), smoothstep(0.42, 0.62, g2.r)) * (0.25 + 1.5 * d1.r);
	c = mix(c, litter, wood * 0.82);
	// Uferstreifen: Sand, nass zum Wasser hin, darunter Grund
	float s = smoothstep(-0.02, -0.12, world.y + (g1.r - 0.45) * 0.08);
	vec3 sand = SAND_A * (0.42 + 1.1 * d1.r) * mix(1.0, 0.62, smoothstep(-0.10, -0.19, world.y));
	c = mix(c, sand, s);
	c *= mix(1.0, 0.86, clamp(f.g * 1.5, 0.0, 1.0));
	if (world.y < -0.6) c = vec3(0.33, 0.27, 0.21) * (0.4 + d1.r);
	c *= clouds(world, TIME);
	ALBEDO = c * seen;
	EMISSION = lamplight(c, f.b, world, TIME) * seen;
	NORMAL_MAP = vec3(mix(g1.gb, d1.gb, max(max(e, s), wood * 0.8)), 1.0);
	NORMAL_MAP_DEPTH = 0.75;
	ROUGHNESS = 1.0 - 0.4 * smoothstep(-0.08, -0.17, world.y);
	SPECULAR = 0.2 * seen;
}
