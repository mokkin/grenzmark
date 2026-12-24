shader_type spatial;
render_mode diffuse_lambert, specular_schlick_ggx;
#include "common.gdshaderinc"
varying vec3 world;
varying flat int id;
varying float foot;

void vertex() {
	id = int(COLOR.a * 255.0 / 8.0 + 0.5);
	foot = VERTEX.y;
	vec3 base = MODEL_MATRIX[3].xyz;
	if (id == FLAG) {
		float k = UV.x;
		VERTEX.z += sin(TIME * 5.0 - k * 6.0 + base.x * 1.7 + UV.y) * 0.075 * k;
		VERTEX.y += sin(TIME * 3.1 - k * 4.0 + base.z) * 0.03 * k;
	}
	world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	vec2 f = fog_at(world);
	float seen = f.r * f.r;
	vec4 t = texture(detail, vec3(UV * SCALE[id], float(id)));
	vec3 c = COLOR.rgb * tint;
	if (id == GLOW) {
		ALBEDO = vec3(0.0);
		EMISSION = c * seen * (0.92 + 0.08 * sin(TIME * 7.0 + world.x * 9.0));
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
		ALBEDO = c * seen;
		ROUGHNESS = id == METAL ? 0.36 : 0.92 - (id > 0 ? t.a * 0.5 : 0.0);
		SPECULAR = (id == METAL ? 0.9 : 0.28) * seen;
	}
}
