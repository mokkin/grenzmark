// Gemeinsame Teile: Oberflächentexturen, Kriegsnebel, Wind, Wolken, Lampenschein.
uniform sampler2DArray detail : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D fog_map : filter_linear, repeat_disable;   // R = Sicht, G = bebaut/ausgetreten, B = Lampenschein
uniform float fog_scale = 0.0;                               // 0 = ohne Kriegsnebel (Symbole)
uniform vec3 tint = vec3(1.0);
global uniform float night;
global uniform vec3 wind;   // xy = wohin er weht (Welt x, z), z = Stärke von 0 bis 1

const int THATCH = 1; const int PLANKS = 4; const int MASONRY = 5; const int CLOTH = 7; const int METAL = 8; const int SKIN = 9; const int ROCK = 12; const int LEAF = 14; const int NEEDLE = 15; const int GLOW = 16; const int FLAG = 18; const int GRASS = 19; const int DIRT = 20; const int WATER = 21; const int SILVER = 22; const int HEWN = 23;
//                                 Plain Thatch Shingle Tile Planks Masonry Plaster Cloth Metal Skin Leather Bark Rock Straw Leaf Needle Glow Fur Flag Grass Dirt Water Silver Hewn
const float SCALE[24] = float[24](1.0, 0.95, 0.75, 0.75, 1.15, 0.85, 0.80, 2.2, 1.6, 3.0, 2.6, 1.8, 1.1, 1.8, 1.0, 1.0, 1.0, 4.5, 1.0, 1.5, 1.4, 1.0, 0.9, 1.05);
const float BUMP[24]  = float[24](0.0, 1.00, 1.00, 1.00, 0.80, 1.00, 0.60, 0.6, 0.5, 0.2, 0.6, 1.0, 1.0, 0.9, 0.5, 0.5, 0.0, 0.5, 0.4, 0.8, 0.8, 0.0, 0.9, 0.9);
const vec3 LAMP = vec3(1.0, 0.60, 0.27);

vec3 fog_at(vec3 w) {
	return fog_scale > 0.0 ? texture(fog_map, vec2(w.x, -w.z) * fog_scale).rgb : vec3(1.0, 0.0, 0.0);
}
float gust(vec3 w, float t) {
	return sin(t * 1.3 + w.x * 0.35 + w.z * 0.21) * 0.6 + sin(t * 2.9 + w.x * 0.9 - w.z * 0.7) * 0.25;
}
// Fahnentuch. UV.x = Abstand vom Mast (0 bis 1); UV.y = Höhe im Tuch, dazu bei freien Tüchern das Doppelte der Länge in Hundertsteln.
// Freie Tücher drehen sich um den Mast in den Wind, wie immer das Haus darunter steht, und sinken bei Flaute; hängende schwingen nur.
void flutter(inout vec3 v, inout vec3 n, inout vec3 t, inout vec3 bi, vec2 uv, mat4 model, float calm) {
	float k = uv.x, len = floor(uv.y * 0.5) * 0.01, high = uv.y - 200.0 * len;
	vec3 base = model[3].xyz;
	float wave = sin(TIME * 5.0 - k * 6.0 + base.x * 1.7 + high) * 0.075 * k, lift = sin(TIME * 3.1 - k * 4.0 + base.z) * 0.03 * k;
	vec3 to = vec3(wind.x, 0.0, wind.y) * mat3(model);
	if (len <= 0.0 || calm > 0.5 || length(to) < 0.001) { v.z += wave; v.y += lift; return; }
	vec3 a = normalize(vec3(t.x, 0.0, t.z)), w = normalize(vec3(to.x, 0.0, to.z));
	// jedes Tuch folgt den Böen auf seine Weise
	float veer = 0.16 * sin(TIME * 0.9 + base.x * 0.7 + base.z) + 0.07 * sin(TIME * 2.3 + base.z * 1.9);
	w = vec3(w.x * cos(veer) - w.z * sin(veer), 0.0, w.x * sin(veer) + w.z * cos(veer));
	vec3 as = vec3(-a.z, 0.0, a.x), ws = vec3(-w.z, 0.0, w.x);
	v += (w - a) * (k * len) + ws * (wave * (0.5 + 0.8 * wind.z) * (0.5 + len));
	v.y += lift - (0.10 + 0.34 * (1.0 - wind.z)) * len * k * k;
	n = w * dot(n, a) + ws * dot(n, as) + vec3(0.0, n.y, 0.0);
	t = w * dot(t, a) + ws * dot(t, as) + vec3(0.0, t.y, 0.0);
	bi = w * dot(bi, a) + ws * dot(bi, as) + vec3(0.0, bi.y, 0.0);
}
// Ziehende Wolkenschatten, nachts kaum sichtbar
float clouds(vec3 w, float t) {
	if (fog_scale <= 0.0) return 1.0;
	vec2 p = w.xz * 0.0105 + vec2(-t * 0.0021, t * 0.0017);
	float n = textureLod(detail, vec3(p, float(GRASS)), 5.0).r * 0.65 + textureLod(detail, vec3(p.yx * 2.3 + 0.4, float(GRASS)), 5.0).r * 0.35;
	return 1.0 - 0.30 * (1.0 - night * 0.8) * smoothstep(0.44, 0.60, n);
}
// Warmer Schein von Fenstern und Fackeln auf der Umgebung
vec3 lamplight(vec3 albedo, float lamp, vec3 w, float t) {
	return albedo * LAMP * (lamp * night * 1.25 * (0.95 + 0.05 * sin(t * 6.0 + w.x + w.z)));
}
