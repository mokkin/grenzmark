// Gemeinsame Teile: Oberflächentexturen, Kriegsnebel, Wind, Wolken, Lampenschein.
uniform sampler2DArray detail : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D fog_map : filter_linear, repeat_disable;   // R = Sicht, G = bebaut/ausgetreten, B = Lampenschein
uniform float fog_scale = 0.0;                               // 0 = ohne Kriegsnebel (Symbole)
uniform vec3 tint = vec3(1.0);
global uniform float night;

const int THATCH = 1; const int PLANKS = 4; const int MASONRY = 5; const int CLOTH = 7; const int METAL = 8; const int SKIN = 9; const int ROCK = 12; const int LEAF = 14; const int NEEDLE = 15; const int GLOW = 16; const int FLAG = 18; const int GRASS = 19; const int DIRT = 20; const int WATER = 21; const int SILVER = 22;
//                                 Plain Thatch Shingle Tile Planks Masonry Plaster Cloth Metal Skin Leather Bark Rock Straw Leaf Needle Glow Fur Flag Grass Dirt Water Silver
const float SCALE[23] = float[23](1.0, 0.95, 0.75, 0.75, 1.15, 0.85, 0.80, 2.2, 1.6, 3.0, 2.6, 1.8, 1.1, 1.8, 1.0, 1.0, 1.0, 4.5, 1.0, 1.5, 1.4, 1.0, 0.9);
const float BUMP[23]  = float[23](0.0, 1.00, 1.00, 1.00, 0.80, 1.00, 0.60, 0.6, 0.5, 0.2, 0.6, 1.0, 1.0, 0.9, 0.5, 0.5, 0.0, 0.5, 0.4, 0.8, 0.8, 0.0, 0.9);
const vec3 LAMP = vec3(1.0, 0.60, 0.27);

vec3 fog_at(vec3 w) {
	return fog_scale > 0.0 ? texture(fog_map, vec2(w.x, -w.z) * fog_scale).rgb : vec3(1.0, 0.0, 0.0);
}
float gust(vec3 w, float t) {
	return sin(t * 1.3 + w.x * 0.35 + w.z * 0.21) * 0.6 + sin(t * 2.9 + w.x * 0.9 - w.z * 0.7) * 0.25;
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
