shader_type spatial;
render_mode diffuse_lambert, specular_disabled;
#include "common.gdshaderinc"
varying vec3 world;
varying flat int id;
varying float shade;
uniform float decor = 0.0;
// Wie weit sich der Bewuchs im Wind neigt: Bäume 1, Getreide viel mehr
uniform float sway = 1.0;
// Höhe, ab der der Bewuchs ganz im Licht steht: Bäume 1.1, Korn und Gemüse weit darunter
uniform float crown = 1.1;
// Frisch angelegtes Feld: Boden, Stangen und Zaun stehen schon, der Bewuchs steckt noch so tief in der Erde
uniform float sunk = 0.0;

void vertex() {
	id = int(COLOR.a * 255.0 / 8.0 + 0.5);
	if (id == 0 || id == LEAF || id == GRASS) VERTEX.y -= sunk;
	if (decor > 0.0) VERTEX *= 1.0 - smoothstep(0.1, 0.45, fog_at(MODEL_MATRIX[3].xyz).g);
	vec3 base = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	float g = gust(base, TIME), k = max(VERTEX.y, 0.0);
	VERTEX.x += g * k * k * 0.013 * sway;
	VERTEX.z += g * k * k * 0.008 * sway;
	if (id == LEAF || id == NEEDLE) VERTEX += NORMAL * sin(TIME * 3.7 + dot(base, vec3(7.0, 5.0, 6.0))) * 0.012;
	shade = smoothstep(-0.05, crown, VERTEX.y);
	world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	vec3 f = fog_at(world);
	float seen = f.r * f.r;
	vec4 t = texture(detail, vec3(UV * SCALE[id], float(id)));
	bool leaf = id == LEAF || id == NEEDLE;
	if (leaf && t.a < 0.42) discard;
	float tone = 0.80 + 0.45 * fract(sin(dot(floor(world.xz * 0.9), vec2(12.9, 78.2))) * 437.5);
	vec3 c = COLOR.rgb * tint * (0.12 + t.r * 1.75) * (0.58 + 0.46 * shade) * mix(1.0, tone, 0.25) * clouds(world, TIME);
	if (!leaf && id > 0) { NORMAL_MAP = vec3(t.gb, 1.0); NORMAL_MAP_DEPTH = BUMP[id]; }
	ALBEDO = c * seen;
	EMISSION = lamplight(c, f.b, world, TIME) * seen;
	if (leaf) BACKLIGHT = c * seen * vec3(0.30, 0.34, 0.10);
	ROUGHNESS = 1.0;
}
