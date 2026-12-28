shader_type spatial;
render_mode diffuse_lambert, specular_disabled, cull_disabled, alpha_to_coverage;
#include "common.gdshaderinc"
varying vec3 world;
varying flat int id;
uniform float decor = 0.0;   // 1 = kleiner Zierrat, .5 = größerer; siehe scatter
// Wie weit sich der Bewuchs im Wind neigt: Bäume 1, Getreide viel mehr
uniform float sway = 1.0;
// Frisch angelegtes Feld: Boden, Stangen und Zaun stehen schon, der Bewuchs steckt noch so tief in der Erde
uniform float sunk = 0.0;

void vertex() {
	id = int(COLOR.a * 255.0 / 4.0 + 0.25);
	bool leaf = id >= OAK && id <= HERB || id == CROP;
	if (id == 0 || leaf || id == GRASS) VERTEX.y -= sunk;
	if (decor > 0.0) VERTEX *= scatter(MODEL_MATRIX[3].xyz, CAMERA_POSITION_WORLD, decor);
	vec3 base = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	float g = gust(base, TIME), k = max(VERTEX.y, 0.0);
	VERTEX.x += g * k * k * 0.0075 * sway;
	VERTEX.z += g * k * k * 0.0046 * sway;
	if (leaf) {
		// Zweige wippen, je weiter außen, desto mehr
		float far = min(length(VERTEX.xz), 1.0) + 0.15 * k, w = 0.6 + 0.4 * g;
		VERTEX += far * w * vec3(0.012 * sin(TIME * 2.9 + dot(base, vec3(2.1, 1.3, 1.7))), 0.022 * sin(TIME * 2.3 + dot(base, vec3(1.9, 0.7, 2.6))), 0.012 * sin(TIME * 3.4 + dot(base, vec3(1.3, 2.2, 2.0))));
	}
	world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	vec3 f = fog_at(world);
	float seen = f.r * f.r;
	bool leaf = id >= OAK && id <= HERB || id == CROP;
	vec3 grain = vec3(1.0), n = FRONT_FACING ? NORMAL : -NORMAL;   // das Licht folgt der Krone, von beiden Seiten gleich
	float cover = 1.0;
	if (leaf) {
		vec3 at = vec3(UV, LAYER[id]);
		vec4 t = texture(hue, at);
		// Kante auf einen Bildpunkt Breite schärfen, den Rest glättet die Kantenglättung
		cover = clamp((t.a - 0.41) / max(fwidth(t.a), 0.02) + 0.5, 0.0, 1.0);
		// Karten, die fast auf der Kante stehen, wirken wie Pappe: ausblenden
		cover *= smoothstep(0.14, 0.38, abs(dot(normalize(cross(dFdx(VERTEX), dFdy(VERTEX))), VIEW)));
		if (cover < 0.05) discard;
		grain = t.rgb * t.rgb * 4.0;
		vec2 s = texture(form, at).rg * 2.0 - 1.0;
		n = normalize(n + (TANGENT * s.x + BINORMAL * s.y) * 0.55);
	} else if (id > 0) {
		vec3 slope; float gloss;
		grain = fabric(id, UV, slope, gloss);
		slope.xy = slope.xy * 2.0 - 1.0;
		n = normalize(n + (TANGENT * slope.x + BINORMAL * slope.y) * BUMP[id]);
	}
	// Jeder Baum hat seinen eigenen Ton
	float own = fract(sin(dot(floor(NODE_POSITION_WORLD.xz * 3.0), vec2(12.9, 78.2))) * 437.5);
	vec3 c = COLOR.rgb * tint * grain * clouds(world, TIME);
	if (leaf) c *= mix(vec3(0.84, 0.90, 0.80), vec3(1.14, 1.06, 1.05), own);
	NORMAL = n;
	IRRADIANCE = dome((INV_VIEW_MATRIX * vec4(n, 0.0)).xyz);
	ALBEDO = c * seen;
	EMISSION = lamplight(c, f.b, world, TIME) * seen;
	if (leaf) BACKLIGHT = c * seen * vec3(0.62, 0.66, 0.22);
	ROUGHNESS = 1.0;
	ALPHA = cover;
	ALPHA_SCISSOR_THRESHOLD = 0.05;
	ALPHA_ANTIALIASING_EDGE = 0.0;
	ALPHA_TEXTURE_COORDINATE = vec2(0.0);
}
