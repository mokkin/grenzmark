shader_type spatial;
render_mode diffuse_lambert, specular_schlick_ggx;
#include "common.gdshaderinc"
#include "ground.gdshaderinc"
varying vec3 world;
varying float cliff;

void vertex() {
	cliff = 1.0 - step(0.02, abs(NORMAL.y));          // Abbruchkante am Kartenrand
	world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

// Eine Bodenlage: Farbe als Verhältnis zur mittleren, Neigung in Kartenrichtung (x nach rechts, y nach Norden), Höhe. turn dreht das Bild, damit keine Reihen entstehen.
// fine = Verkleinerungsstufe bei einer Kachel je Feld. Aus der Schrägsicht der Karte genügt sie für alle Lagen; schräg gestaffelte Abtastung kostete das Doppelte und sähe gleich aus.
void lay(float l, vec2 p, float size, vec2 turn, float fine, out vec3 c, out vec2 n, out float h) {
	mat2 r = mat2(turn, vec2(-turn.y, turn.x));
	vec3 at = vec3(r * p * size, l);
	float lod = fine + log2(size);
	vec4 t = textureLod(hue, at, lod);
	c = t.rgb * t.rgb * 4.0;
	h = t.a;
	n = vec2(0.0);
	if (plain < 0.5) { n = textureLod(form, at, lod).rg * 2.0 - 1.0; n = vec2(n.x, -n.y) * r; }
}
// Nimmt der Aufnahme die Spitzen: Helle Steine und Halme stechen nicht mehr heraus, die Schatten bleiben.
vec3 calm(vec3 c, float k) { return c / (1.0 - k + k * dot(c, vec3(0.3, 0.6, 0.1))); }
// Legt eine Lage mit dem Anteil w darüber: Was höher liegt, schaut zuerst heraus, Vertiefungen füllen sich zuletzt.
float over(inout vec3 c, inout vec2 n, inout float h, vec3 c2, vec2 n2, float h2, float w, float soft) {
	float e = smoothstep(0.5 - soft, 0.5 + soft, w + (h2 - h) * 2.6 * w * (1.0 - w));
	c = mix(c, c2, e); n = mix(n, n2, e); h = mix(h, h2, e);
	return e;
}

void fragment() {
	vec2 p = vec2(world.x, -world.z);
	// Gräben und Fallgruben sind Löcher im Gelände, darin liegt das Modell der Grube
	if (fog_scale > 0.0 && texelFetch(fog_map, ivec2(floor(p)), 0).a > 0.5) discard;
	vec3 f = fog_at(world);
	float seen = f.r * f.r;
	vec2 dx = dFdx(p), dy = dFdy(p);
	float fine = 10.0 + max(0.5 * log2(max(abs(dx.x * dy.y - dx.y * dy.x), 1e-9)), log2(max(max(length(dx), length(dy)), 1e-5)) - 1.0);
	float n1 = texture(detail, vec3(p * 0.47, NOISE)).r, n2 = texture(detail, vec3(p.yx * 0.113, NOISE)).r, n3 = texture(detail, vec3(p * 0.21 + 0.37, NOISE)).r;
	vec4 w = ground_mix(p, n2, f.g);
	vec3 c, c2; vec2 n, m; float h, h2;
	// Wiese, aus zwei verschieden gedrehten Lagen gemischt
	lay(WIESE, p, 0.46, vec2(0.92, 0.39), fine, c, n, h);
	if (plain < 0.5) {
		lay(WIESE, p + 3.7, 0.33, vec2(-0.45, 0.89), fine, c2, m, h2);
		over(c, n, h, c2, m, h2, smoothstep(0.36, 0.56, n3), 0.35);
	}
	c = mix(vec3(dot(c, vec3(0.3, 0.6, 0.1))), c, 0.75) * meadow(p, w.x);
	// Magere Stellen: Moos, Kräuter, blanke Krume
	float lean = smoothstep(0.38, 1.05, w.x * 0.75 + n2 * 0.55 + (n3 - 0.45) * 1.0 + smoothstep(0.02, 0.45, w.y) * 0.50);
	if (lean > 0.01) { lay(TRIFT, p, 0.36, vec2(0.71, 0.71), fine, c2, m, h2); c2 = calm(c2, 0.40); over(c, n, h, mix(vec3(dot(c2, vec3(0.3, 0.6, 0.1))), c2, 0.78) * HEATH, m, h2, lean, 0.42); }
	// Erde, wo viel gelaufen wird mit eingetretenem Stroh
	float e = 0.0;
	if (w.y > 0.02) {
		lay(ERDE, p, 0.40, vec2(0.80, -0.60), fine, c2, m, h2);
		vec3 soil = calm(c2, 0.62) * mix(vec3(0.222, 0.170, 0.112), vec3(0.330, 0.268, 0.186), smoothstep(0.34, 0.60, n2 + (n1 - 0.45) * 0.4));
		float yard = smoothstep(0.12, 0.55, f.g + (n1 - 0.45) * 0.5) * 0.9 + smoothstep(0.50, 0.62, n3) * 0.35;
		if (yard > 0.01 && plain < 0.5) {
			vec3 c3; vec2 m3; float h3;
			lay(HOF, p, 0.42, vec2(-0.31, 0.95), fine, c3, m3, h3);
			over(soil, m, h2, calm(c3, 0.45) * vec3(0.310, 0.245, 0.162), m3, h3, clamp(yard, 0.0, 1.0), 0.30);
		}
		// Große Erdflächen sind nicht überall blank: Abseits der Wege hält sich ausgetretenes Gras
		float isle = smoothstep(0.42, 0.56, n2 + (n3 - 0.45) * 0.45) * (1.0 - smoothstep(0.10, 0.45, f.g)) * (1.0 - step(0.02, w.z));
		e = over(c, n, h, soil, m * 0.8, h2, clamp(w.y * (0.95 - 0.66 * isle) + (n1 - 0.45) * 0.9 * w.y + (n3 - 0.45) * 1.2 * w.y, 0.0, 1.0), 0.40);
	}
	// Waldboden: Laub, Moos, Nadeln, Zweige
	float wood = clamp(w.w * 1.25 + (n1 - 0.45) * 0.5, 0.0, 1.0) * (1.0 - 0.75 * e);
	if (wood > 0.02) { lay(WALD, p, 0.40, vec2(0.95, 0.31), fine, c2, m, h2); over(c, n, h, c2 * mix(vec3(0.205, 0.156, 0.092), vec3(0.155, 0.162, 0.074), smoothstep(0.40, 0.60, n2)), m, h2, wood, 0.28); }
	// Gefälle zum Wasser: 0.045 heißt trockenes Land, -0.16 die Uferlinie. Mulden mitten in der Wiese liegen auch tief, bleiben aber trocken.
	// Die Wellen des Landes sind dieselben wie in Terrain.Roll.
	float dry = 0.07 * sin(p.x * 0.55) * cos(p.y * 0.47) + 0.005;
	float brink = world.y < -0.16 ? world.y : 0.045 - 0.205 * clamp((dry - world.y) / (dry + 0.16), 0.0, 1.0);
	// Meeresstrand: heller, feiner Sand, landeinwärts in die Erde verlaufend
	float beach = smoothstep(0.30, 0.62, w.z + (n2 - 0.45) * 0.9) * smoothstep(-0.35, 0.02, 0.02 - f.g);
	// Uferstreifen: am Meer Sand, an Teich und Fluss Schlamm und Kies, darunter der Grund
	float bank = smoothstep(0.03, -0.10, brink + (n1 - 0.45) * 0.10), sea = step(0.02, w.z);
	if (beach > 0.01 || bank * sea > 0.01) { lay(SAND, p, 0.50, vec2(0.60, 0.80), fine, c2, m, h2); over(c, n, h, c2 * vec3(0.56, 0.465, 0.315) * (0.80 + 0.45 * n2), m * 0.8, h2, max(beach * smoothstep(0.02, 0.2, w.y + bank), bank * sea), 0.30); }
	if (bank * (1.0 - sea) > 0.01) { lay(MATSCH, p, 0.45, vec2(0.60, 0.80), fine, c2, m, h2); over(c, n, h, c2 * vec3(0.205, 0.162, 0.108), m, h2, bank * (1.0 - sea), 0.25); }
	float stones = smoothstep(0.02, -0.16, brink) * smoothstep(0.34, 0.56, n3 + 0.16 * (1.0 - sea));
	float under = smoothstep(-0.150, -0.235, world.y), low = smoothstep(-0.26, -0.95, world.y);
	stones *= 1.0 - 0.75 * low;
	if (stones > 0.01) { lay(KIESEL, p, 0.86, vec2(-0.71, 0.71), fine + log2(1.0 + 2.0 * under), c2, m, h2); over(c, n, h, calm(c2, 0.30 + 0.40 * under) * vec3(0.300, 0.272, 0.226), m, h2, stones, 0.22); }
	// Nass zum Wasser hin; unter Wasser Lichtnetze im Flachen, dunkel und algig in der Tiefe
	float wet = smoothstep(-0.05, -0.16, brink + (n1 - 0.45) * 0.05);
	c *= mix(1.0, 0.62, wet);
	if (under > 0.0) {
		// Wo sich zwei gegeneinander laufende Lichtnetze decken, tanzt das Licht über den Grund
		float net = min(texture(detail, vec3(p * 0.36 + vec2(TIME * 0.022, TIME * 0.014), RIPPLES)).a, texture(detail, vec3(p.yx * 0.47 - vec2(TIME * 0.018, TIME * 0.021), RIPPLES)).a);
		c *= mix(1.0, mix(1.25, 0.50, low), under);
		c *= 1.0 + under * (1.0 - low) * (net * 6.0 - 0.8) * 0.55 * (1.0 - 0.8 * night);
	}
	// Spülsaum: Tang und Treibgut an der Hochwasserlinie
	float wrack = smoothstep(0.022, 0.004, abs(brink + 0.058 + (n2 - 0.45) * 0.07)) * smoothstep(0.44, 0.58, n1) * step(0.5, w.z);
	c = mix(c, vec3(0.10, 0.085, 0.050), wrack * 0.55);
	c *= mix(1.0, 0.86, clamp(f.g * 1.5, 0.0, 1.0));
	if (cliff > 0.5 && world.y < -0.6) c = vec3(0.20, 0.155, 0.11) * (0.4 + 1.3 * n1);
	c *= clouds(world, TIME);
	ALBEDO = c * seen;
	EMISSION = lamplight(c, f.b, world, TIME) * seen;
	vec3 up = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz;
	up = normalize(up + vec3(n.x, 0.0, -n.y) * 0.95);
	NORMAL = normalize((VIEW_MATRIX * vec4(up, 0.0)).xyz);
	IRRADIANCE = dome(up);
	ROUGHNESS = mix(0.96, 0.52, wet);
	SPECULAR = 0.2 * seen;
}
