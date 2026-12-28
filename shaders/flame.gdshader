// Flammen: jede ist eine Karte, die sich zur Kamera dreht. Zungen und Ränder entstehen aus Rauschen, das nach oben zieht.
// UV = Stelle auf der Karte (Fuß bei 1), UV2 = Breite und Höhe, COLOR.r = Kennzahl der Flamme,
// COLOR.g = Flammenschweif eines Geschosses, COLOR.b = brennende Fläche am Boden
shader_type spatial;
render_mode unshaded, blend_mix, cull_disabled, shadows_disabled, depth_draw_never, world_vertex_coords;
#include "common.gdshaderinc"
uniform float power = 1.0;
varying vec3 world;
varying flat float seed;
varying flat vec2 size;
varying flat float pool;
varying float cover;

void vertex() {
	seed = COLOR.r;
	size = UV2 * length(MODEL_MATRIX[1].xyz) * sqrt(clamp(power, 0.0, 1.0));
	float high = 1.0 - UV.y;
	world = VERTEX; pool = COLOR.b; cover = COLOR.a;
	vec3 look = INV_VIEW_MATRIX[2].xyz;
	if (COLOR.g > 0.5) {
		vec3 back = normalize(MODEL_MATRIX[2].xyz), side = normalize(cross(back, look) + vec3(0.0001, 0.0, 0.0));
		VERTEX += side * (UV.x - 0.5) * size.x + back * (high - 0.06) * size.y + look * size.x * 0.2;
	} else if (pool < 0.5) {
		vec3 side = normalize(vec3(INV_VIEW_MATRIX[0].x, 0.0, INV_VIEW_MATRIX[0].z)), up = normalize(mix(vec3(0.0, 1.0, 0.0), INV_VIEW_MATRIX[1].xyz, 0.40));
		VERTEX += side * (UV.x - 0.5) * size.x + up * high * size.y + look * size.x * 0.16;
		VERTEX.xz += wind.xy * (0.05 + 0.20 * wind.z) * high * high * size.y;
	}
}

void fragment() {
	float y = 1.0 - UV.y, x = UV.x * 2.0 - 1.0, slim = clamp(size.y / max(size.x, 0.01), 0.8, 2.6);
	// Kleine Flammen flackern schneller als große
	float t = TIME * (0.80 + 0.30 * fract(seed * 7.3)) / sqrt(max(size.y, 0.12) * 1.6) + seed * 31.0;
	float a = texture(detail, vec3(x * 0.11 + seed * 3.7, 0.5 - y * 0.13 * slim + t * 0.16, NOISE)).r, b = texture(detail, vec3(x * 0.27 + seed * 5.1, 0.2 - y * 0.24 * slim + t * 0.37, NOISE)).r, c = texture(detail, vec3(x * 0.55 - seed * 2.3, 0.7 - y * 0.42 * slim + t * 0.66, NOISE)).r;
	float edge, body, heat;
	if (pool > 0.5) {
		// Brennende Lache: dünne Feuerschleier laufen über die Fläche, dazwischen bleibt sie schwarz
		vec2 q = world.xz; float s = TIME * 0.30;
		float d = texture(detail, vec3(q * 0.21 + vec2(s * 0.10, -s * 0.07), NOISE)).r, e = texture(detail, vec3(q * 0.55 + vec2(-s * 0.23, s * 0.19) + (d - 0.5) * 0.30, NOISE)).r, f = texture(detail, vec3(q * 1.30 + vec2(s * 0.41, s * 0.52) + (e - 0.5) * 0.20, NOISE)).r;
		edge = (d - 0.5) * 2.1 + (e - 0.5) * 2.1 + (f - 0.5) * 1.4 + 0.40 - (1.0 - cover) * 0.60;
		body = smoothstep(0.08, 0.75, edge) * 0.80;
		heat = clamp(edge * 0.66, 0.0, 0.80); y = 0.3;
	} else if (size.x > size.y) {
		// Breite Karten sind Feuerwände: viele Zungen nebeneinander, die auf und ab lecken; am Fuß ist das Feuer dünn und dunkel
		float w = x * size.x / size.y, tongue = texture(detail, vec3(w * 0.085 + seed * 2.9, seed * 0.7 + t * 0.085, NOISE)).r, lick = texture(detail, vec3(w * 0.21 - seed * 1.7, seed * 1.3 + t * 0.21, NOISE)).r;
		w += (b - 0.5) * 1.1 * y;
		float top = clamp(0.60 + (tongue - 0.5) * 2.7 + (lick - 0.5) * 1.5, 0.14, 1.0) * sqrt(max(1.0 - x * x, 0.0));
		float d = texture(detail, vec3(w * 0.20 + seed * 5.1, 0.2 - y * 0.24 + t * 0.30, NOISE)).r, e = texture(detail, vec3(w * 0.44 - seed * 2.3, 0.7 - y * 0.46 + t * 0.55, NOISE)).r;
		edge = (top - y) / max(top, 0.05) + (d - 0.5) * (0.6 + 2.6 * y) + (e - 0.5) * (0.5 + 2.0 * y) - 0.10;
		// Auf der Pechlache hat der Feuerstoß keinen geraden Fuß: Er läuft unten rund und zerrissen in den Schleier aus
		float foot = (1.0 - cover) * (0.04 + 0.20 * x * x + (e - 0.5) * 0.30);
		body = smoothstep(0.02, 0.46, edge) * smoothstep(foot, foot + mix(0.34, 0.16, cover), y + (d - 0.5) * 0.16) * smoothstep(0.0, 0.25, 1.0 - abs(x));
		heat = clamp(edge * (1.55 - 0.90 * y) * mix(0.55, 1.0, smoothstep(0.02, 0.24, y)), 0.0, 1.3);
	} else {
		x += ((a - 0.5) * 2.3 + (b - 0.5) * 0.9) * y;
		float r = 0.86 * pow(max(1.0 - y, 0.0), 0.72) * smoothstep(-0.30, 0.20, y);
		edge = 1.0 - abs(x) / max(r, 0.01) + (b - 0.5) * (0.5 + 2.4 * y) + (c - 0.5) * (0.3 + 1.7 * y) - 0.30 * y;
		body = smoothstep(0.02, 0.42, edge) * smoothstep(0.0, mix(0.30, 0.13, cover), y + (c - 0.5) * 0.08);
		heat = clamp(edge * (1.25 - 0.85 * y) * mix(0.70, 1.0, smoothstep(0.0, 0.20, y)) + 0.05 * (1.0 - y), 0.0, 1.3);
	}
	vec3 k = mix(vec3(0.46, 0.030, 0.003), vec3(1.0, 0.200, 0.012), smoothstep(0.03, 0.36, heat));
	k = mix(k, vec3(1.0, 0.560, 0.110), smoothstep(0.34, 0.72, heat));
	k = mix(k, vec3(1.0, 0.860, 0.420), smoothstep(0.70, 1.15, heat));
	ALBEDO = k;
	ALPHA = body * mix(0.95, 0.55, y) * smoothstep(0.35, 0.85, fog_at(world).r) * smoothstep(0.0, 0.3, power);
}
