shader_type spatial;
render_mode diffuse_lambert, specular_disabled, cull_disabled, alpha_to_coverage;
#include "common.gdshaderinc"
#include "ground.gdshaderinc"
uniform float dune = 0.0;                             // 1 = Strandhafer: steht im Sand, blassgrün mit strohigen Spitzen
const float HALME = 40.0;                             // Lage der Grasbüschel, 4 × 4 Kacheln
varying vec3 soil;                                    // Farbe der Wiese an dieser Stelle
varying vec4 look;                                    // Kachel (x, y), Höhe im Büschel, Licht
varying vec2 lamp;                                    // Lampenschein, Ferne von 0 bis 1

void vertex() {
	vec3 root = MODEL_MATRIX[3].xyz;
	vec2 p = vec2(root.x, -root.z);
	vec3 f = fog_at(root);
	float n = textureLod(detail, vec3(p.yx * 0.113, NOISE), 2.0).r;
	vec4 w = ground_mix(p, n, f.g);
	float v = fract(sin(dot(p, vec2(12.9, 78.2))) * 43758.5), q = fract(v * 91.7);
	float keep = 1.0 - smoothstep(0.30, 0.95, w.y + (v - 0.5) * 0.6);   // zur Erde hin werden die Büschel kleiner und seltener
	keep = mix(keep, 1.0, dune);
	keep *= 1.0 - smoothstep(0.02, 0.12, f.g);
	keep *= 1.0 - 0.6 * smoothstep(0.3, 0.7, w.w);
	// In der Ferne wachsen die Büschel eins nach dem anderen in die Wiese zurück, ehe ihr Geländestück ganz ausgeblendet wird
	float off = distance(CAMERA_POSITION_WORLD, root), far = smoothstep(15.0, 38.0, off);
	keep *= 1.0 - smoothstep(0.0, 8.0, off - 31.0 - 7.0 * q);
	if (dug(root)) keep = 0.0;
	float k = 1.0 - UV.y;                             // 0 Wurzel, 1 Spitze
	VERTEX *= keep;
	vec3 at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	float g = gust(at, TIME);
	at.x += g * 0.085 * k * k; at.z += g * 0.05 * k * k;
	VERTEX = (inverse(MODEL_MATRIX) * vec4(at, 1.0)).xyz;
	NORMAL = normalize(inverse(mat3(MODEL_MATRIX)) * mix(normalize(mat3(MODEL_MATRIX) * NORMAL), vec3(0.0, 1.0, 0.0), 0.88));
	look = vec4(COLOR.r * 4.0 + floor(q * COLOR.g * 3.999), COLOR.b * 4.0, k, mix(0.86 + 0.32 * v, 1.0, 0.7 * far) * f.r * f.r * clouds(root, TIME));
	// Von fern verschmelzen sie mit dem Boden, auch auf mageren, bräunlichen Stellen
	float lean = smoothstep(0.38, 1.05, w.x * 0.75 + n * 0.55 + smoothstep(0.02, 0.45, w.y) * 0.50);
	soil = mix(meadow(p, clamp(w.x + (v - 0.5) * 0.5 * (1.0 - far), 0.0, 1.0)), HEATH, lean * (0.25 + 0.55 * far));
	soil = mix(soil, vec3(0.42, 0.40, 0.22), dune);
	lamp = vec2(f.b, far);
}

void fragment() {
	vec3 at = vec3((look.xy + vec2(clamp(UV.x, 0.01, 0.99), clamp(UV.y, 0.01, 0.99))) * 0.25, HALME);
	vec4 t = texture(hue, at);
	float cover = clamp((t.a - 0.41) / max(fwidth(t.a), 0.02) + 0.5, 0.0, 1.0);
	// Am Fuß verlieren sich die Halme einzeln im Boden, sonst stünde dort eine gerade Kante
	cover *= smoothstep(0.05, 0.24, look.z + (t.g - 0.5) * 0.30);
	if (cover < 0.05) discard;
	vec3 c = t.rgb * t.rgb * 4.0;
	// Grüne Halme nehmen die Farbe der Wiese an, Ähren und Blüten behalten ihre
	float green = smoothstep(0.02, 0.22, (c.g * 0.170 - max(c.r * 0.148, c.b * 0.049 * 2.0)) / max(c.g * 0.170, 0.01));
	vec3 own = c * vec3(0.148, 0.170, 0.049) * 1.5;
	c /= mix(1.0, dot(c, vec3(0.3, 0.6, 0.1)), mix(0.35, 0.80, lamp.y));   // breite helle Halme stechen nicht heraus
	c = mix(mix(own, soil, 0.45 * lamp.y), soil * mix(vec3(dot(c, vec3(0.3, 0.6, 0.1))), c, 0.35) * mix(1.14, 1.0, lamp.y), green);
	c *= look.w * mix(mix(0.86, 1.12, smoothstep(0.0, 0.55, look.z)), 1.0, 0.6 * lamp.y);
	if (!FRONT_FACING) NORMAL = -NORMAL;               // Halme von beiden Seiten gleich hell
	IRRADIANCE = dome((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz);
	ALBEDO = c;
	EMISSION = lamplight(c, lamp.x, vec3(0.0), TIME);
	BACKLIGHT = c * vec3(0.40, 0.45, 0.18) * (1.0 - 0.9 * lamp.y);
	ROUGHNESS = 1.0;
	ALPHA = cover;
	ALPHA_SCISSOR_THRESHOLD = 0.05;
	ALPHA_ANTIALIASING_EDGE = 0.0;
	ALPHA_TEXTURE_COORDINATE = vec2(0.0);
}
