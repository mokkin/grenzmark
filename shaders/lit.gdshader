shader_type spatial;
render_mode diffuse_lambert, specular_schlick_ggx;
#include "common.gdshaderinc"
varying vec3 world;
varying flat int id;
varying float foot;
uniform float decor = 0.0;   // 1 = Zierrat, verschwindet auf bebautem Boden

void vertex() {
	id = int(COLOR.a * 255.0 / 8.0 + 0.5);
	foot = VERTEX.y;
	vec3 base = MODEL_MATRIX[3].xyz;
	if (decor > 0.0) VERTEX *= 1.0 - smoothstep(0.1, 0.45, fog_at(base).g);
	if (id == FLAG) {
		float k = UV.x;
		VERTEX.z += sin(TIME * 5.0 - k * 6.0 + base.x * 1.7 + UV.y) * 0.075 * k;
		VERTEX.y += sin(TIME * 3.1 - k * 4.0 + base.z) * 0.03 * k;
	}
	world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	vec3 f = fog_at(world);
	float seen = f.r * f.r;
	vec4 t = texture(detail, vec3(UV * SCALE[id], float(id)));
	vec3 c = COLOR.rgb * tint;
	if (id == GLOW) {
		ALBEDO = vec3(0.0);
		EMISSION = c * seen * mix(0.62, 1.35, night) * (0.92 + 0.08 * sin(TIME * 7.0 + world.x * 9.0));
	} else {
		if (id > 0) {
			c *= 0.12 + t.r * 1.76;
			NORMAL_MAP = vec3(t.gb, 1.0);
			NORMAL_MAP_DEPTH = BUMP[id];
		}
		// Verwitterung in großen Flecken, Schmutz am Boden
		float age = texture(detail, vec3(world.xz * 0.21 + world.y * 0.13, float(GRASS))).r;
		c *= 0.86 + age * 0.34;
		c *= mix(vec3(0.66, 0.62, 0.55), vec3(1.0), smoothstep(-0.12, 0.34, foot));
		float vein = 0.0;
		vec3 shine = vec3(0.0);
		if (id == SILVER) {
			// Adern: hell und blank, darüber wandert ein weicher Glanz, einzelne Körner blitzen auf
			vein = t.a;
			vec3 v = normalize(VIEW);
			float sweep = pow(0.5 + 0.5 * sin(dot(world, vec3(2.3, 3.1, 1.6)) - TIME * 1.1 + dot(v, NORMAL) * 5.0), 7.0);
			vec2 cell = floor(UV * 46.0);
			float h = fract(sin(dot(cell, vec2(12.99, 78.23))) * 43758.55);
			vec2 q = fract(UV * 46.0) - 0.5;
			float spark = step(0.80, h) * smoothstep(0.42, 0.05, length(q)) * pow(max(0.0, sin(TIME * (1.1 + h) + h * 57.0 + v.x * 14.0 + v.y * 11.0)), 14.0);
			c = mix(c, vec3(0.80, 0.86, 0.95), vein * 0.85);
			shine = (vec3(0.62, 0.74, 0.95) * (0.22 + 0.80 * sweep) * vein * vein + vec3(1.0, 1.0, 0.96) * spark * (0.25 + vein) * 1.3) * mix(1.0, 0.6, night);
		}
		c *= clouds(world, TIME);
		ALBEDO = c * seen;
		EMISSION = (lamplight(c, f.b, world, TIME) + shine) * seen;
		ROUGHNESS = id == METAL ? 0.36 : id == SILVER ? mix(0.9, 0.24, vein) : 0.92 - (id > 0 ? t.a * 0.5 : 0.0);
		SPECULAR = (id == METAL ? 0.9 : id == SILVER ? 0.28 + 0.6 * vein : 0.28) * seen;
	}
}
