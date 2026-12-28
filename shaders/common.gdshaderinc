// Gemeinsame Teile: Oberflächentexturen, Kriegsnebel, Wind, Wolken, Lampenschein.
uniform sampler2DArray detail : filter_linear_mipmap, repeat_enable;   // im Code erzeugt: Rauschen und Wasser
uniform sampler2DArray hue : filter_linear_mipmap_anisotropic, repeat_enable;      // Aufnahmen: Farbe im Verhältnis zur mittleren (Wurzel aus einem Viertel), A = Glanz, bei Böden die Höhe
uniform sampler2DArray form : filter_linear_mipmap_anisotropic, repeat_enable;     // dazu die Neigung
uniform sampler2D fog_map : filter_linear, repeat_disable;   // R = Sicht, G = bebaut/ausgetreten, B = Lampenschein
uniform float fog_scale = 0.0;                               // 0 = ohne Kriegsnebel (Symbole)
uniform vec3 tint = vec3(1.0);
global uniform float night;
global uniform float plain;  // 1 = Grafik niedrig: ohne Neigungskarten und feine Zusatzlagen
global uniform vec3 wind;   // xy = wohin er weht (Welt x, z), z = Stärke von 0 bis 1

global uniform vec3 sky_above;   // Himmelslicht auf Flächen, die nach oben schauen
global uniform vec3 sky_below;   // Widerschein des Bodens auf Flächen, die nach unten schauen
global uniform vec3 sunward;     // waagerecht zur Sonne hin; dort ist der Himmel heller
uniform float studio = 0.0;      // 1 = Symbolbild: gleichmäßiges Licht statt der Tageszeit

// Ebenen in „detail“
const float NOISE = 0.0; const float WAVES = 1.0; const float RIPPLES = 2.0;   // NOISE: vier Körnungen, R sanft um 0,49, G/B/A voll ausgesteuert mit 8, 22 und 58 Zellen je Kachel. RIPPLES: R Höhe, G/B Neigung, A Lichtnetz (ein Viertel = mittlere Helligkeit)
// Böden in „hue“ und „form“
const float WIESE = 0.0; const float TRIFT = 1.0; const float ERDE = 2.0; const float HOF = 3.0; const float WALD = 4.0; const float MATSCH = 5.0; const float SAND = 6.0; const float KIESEL = 7.0; const float ADERN = 21.0;
// Stoffe, Nummern wie Art.Mat
const int PLAIN = 0; const int THATCH = 1; const int PLANKS = 4; const int MASONRY = 5; const int CLOTH = 7; const int METAL = 8; const int SKIN = 9; const int ROCK = 12; const int LEAF = 14; const int PANE = 15; const int GLOW = 16; const int FLAG = 18; const int GRASS = 19; const int DIRT = 20; const int WATER = 21; const int SILVER = 22; const int HEWN = 23; const int TIMBER = 24; const int MAIL = 26; const int HAIR = 27; const int OAK = 33; const int SPRUCE = 37; const int HERB = 41; const int CROP = 43; const int SHAKE = 44; const int CLAY = 45; const int FELT = 46; const int BOULDER = 42; const int FLEECE = 32;
//                                Plain Thatch Shingle Tile Planks Masonry Plaster Cloth Metal Skin Leather Bark Rock Straw Leaf Pane Glow Fur Flag Grass Dirt Water Silver Hewn Timber Wool Mail Hair Wicker Quilt Pine Birch Fleece, dann Laub: Oak Beech BirchLeaf Maple Spruce PineLeaf Shrub Blades Herb, Boulder, Feldfrucht, einzelne Schindel, Tonziegel, Filz
const float LAYER[47] = float[47](0.0, 8.0, 9.0, 10.0, 11.0, 13.0, 15.0, 23.0, 28.0, 29.0, 26.0, 17.0, 20.0, 16.0, 0.0, 0.0, 0.0, 31.0, 23.0, 0.0, 2.0, 0.0, 42.0, 14.0, 12.0, 24.0, 27.0, 30.0, 22.0, 25.0, 18.0, 19.0, 32.0, 33.0, 34.0, 35.0, 36.0, 37.0, 38.0, 39.0, 40.0, 41.0, 42.0, 50.0, 12.0, 15.0, 24.0);
const float SCALE[47] = float[47](1.0, 0.70, 0.42, 0.95, 0.62, 0.62, 0.55, 2.4, 1.4, 3.0, 2.2, 1.4, 0.55, 1.1, 1.0, 1.0, 1.0, 2.4, 1.0, 0.8, 0.8, 1.0, 1.0, 1.15, 1.3, 2.2, 5.0, 3.0, 2.4, 2.8, 1.4, 1.2, 3.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.5, 1.1, 1.3);
const float BUMP[47] = float[47](0.0, 1.00, 1.00, 1.00, 1.00, 1.00, 0.80, 0.9, 0.5, 0.4, 0.8, 1.2, 1.00, 1.0, 0.5, 0.5, 0.0, 0.8, 0.5, 0.8, 1.0, 0.0, 1.00, 1.00, 1.0, 0.9, 1.0, 0.9, 1.0, 1.0, 1.2, 0.9, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 0.9, 0.7, 1.1);
// Wie viel von der Buntheit der Aufnahme bleibt; gefärbte Stoffe behalten die Farbe des Modells
const float VIVID[47] = float[47](0.0, 0.70, 0.80, 0.90, 0.80, 0.90, 0.60, 0.1, 0.2, 0.5, 0.5, 0.9, 0.80, 0.8, 0.0, 0.0, 0.0, 0.2, 0.1, 0.8, 0.9, 0.0, 0.35, 0.90, 0.6, 0.1, 0.2, 0.2, 0.8, 0.1, 0.9, 0.8, 0.3, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 1.0, 0.8, 1.0, 0.35, 0.5, 0.1);
const vec3 LAMP = vec3(1.0, 0.60, 0.27);

// Umgebungslicht einer Fläche mit der Richtung n (Welt): oben kühler Himmel, unten der warme Widerschein des Bodens
vec4 dome(vec3 n) {
	return vec4(mix(sky_below, sky_above, 0.5 + 0.5 * n.y) * (1.0 + 0.35 * dot(n, sunward)), 1.0 - studio);
}
// Der Himmel im Spiegel des Wassers: am Horizont heller Dunst, darüber Blau, zur Sonne hin heller
vec3 heaven(vec3 beam) {
	return mix(vec3(0.82, 0.88, 0.93), vec3(0.42, 0.60, 0.88), sqrt(clamp(beam.y, 0.0, 1.0))) * (0.25 + 2.2 * dot(sky_above, vec3(0.3, 0.5, 0.2))) * (1.0 + 0.45 * dot(beam, sunward)) * mix(1.0, 0.55, night);
}
vec3 fog_at(vec3 w) {
	if (fog_scale <= 0.0) return vec3(1.0, 0.0, 0.0);
	vec2 q = vec2(w.x, -w.z) * fog_scale, e = min(q, 1.0 - q);
	// Am Kartenrand verliert sich das Land auf einem halben Feld im Dunkeln
	return texture(fog_map, q).rgb * vec3(smoothstep(-0.10, 0.50, min(e.x, e.y) / fog_scale), 1.0, 1.0);
}
// Ist das Feld aufgegraben (Graben oder offene Fallgrube)? Dort wächst nichts, und das Gelände hat ein Loch.
bool dug(vec3 w) { return fog_scale > 0.0 && texelFetch(fog_map, ivec2(floor(vec2(w.x, -w.z))), 0).a > 0.5; }
// Größe von Zierrat an der Stelle root: Auf bebautem Boden verschwindet er. Kleiner (decor = 1) schrumpft auch in der Ferne, ehe sein ganzes Geländestück ausgeblendet wird.
float scatter(vec3 root, vec3 eye, float decor) {
	if (dug(root)) return 0.0;
	return (1.0 - smoothstep(0.1, 0.45, fog_at(root).g)) * (decor > 0.9 ? 1.0 - smoothstep(34.0, 42.0, distance(eye, root)) : 1.0);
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
// Stoff aus der Aufnahme: Farbe als Verhältnis zur mittleren, Neigung (für NORMAL_MAP) und Glanz
vec3 fabric(int id, vec2 uv, out vec3 slope, out float gloss) {
	vec3 at = vec3(uv * SCALE[id], LAYER[id]);
	vec4 t = texture(hue, at);
	slope = plain > 0.5 ? vec3(0.5, 0.5, 1.0) : vec3(texture(form, at).rg, 1.0);
	gloss = t.a;
	vec3 c = t.rgb * t.rgb * 4.0;
	if (id == DIRT) c /= 0.40 + 0.60 * dot(c, vec3(0.3, 0.6, 0.1));   // Erde: helle Steinchen zurücknehmen
	if (id == FLEECE) c = mix(vec3(1.0), c, 0.55);                    // zwischen den Locken nicht ganz so dunkel
	return mix(vec3(dot(c, vec3(0.3, 0.55, 0.15))), c, VIVID[id]);
}
// Ziehende Wolkenschatten, nachts kaum sichtbar
float clouds(vec3 w, float t) {
	if (fog_scale <= 0.0) return 1.0;
	vec2 p = w.xz * 0.0105 + vec2(-t * 0.0021, t * 0.0017);
	float n = textureLod(detail, vec3(p, NOISE), 5.0).r * 0.65 + textureLod(detail, vec3(p.yx * 2.3 + 0.4, NOISE), 5.0).r * 0.35;
	return 1.0 - 0.30 * (1.0 - night * 0.8) * smoothstep(0.44, 0.60, n);
}
// Warmer Schein von Fenstern und Fackeln auf der Umgebung
vec3 lamplight(vec3 albedo, float lamp, vec3 w, float t) {
	return albedo * LAMP * (lamp * night * 1.25 * (0.95 + 0.05 * sin(t * 6.0 + w.x + w.z)));
}
