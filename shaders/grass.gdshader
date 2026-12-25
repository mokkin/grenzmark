shader_type spatial;
render_mode diffuse_lambert, specular_disabled, cull_disabled;
#include "common.gdshaderinc"
#include "ground.gdshaderinc"
uniform float dune = 0.0;                             // 1 = Strandhafer: steht im Sand, blassgrün mit strohigen Spitzen
varying vec3 tone;
varying float lamp;

void vertex() {
	vec3 root = MODEL_MATRIX[3].xyz;
	vec2 p = vec2(root.x, -root.z);
	vec3 f = fog_at(root);
	float n = textureLod(detail, vec3(p.yx * 0.113, float(GRASS)), 2.0).r;
	vec4 w = ground_mix(p, n, f.g);
	float keep = 1.0 - smoothstep(0.22, 0.5, w.y);
	keep = mix(keep, 1.0, dune);
	keep *= 1.0 - smoothstep(0.02, 0.12, f.g);
	keep *= 1.0 - 0.6 * smoothstep(0.3, 0.7, w.w);
	float k = UV.x;                                   // 0 Wurzel, 1 Spitze
	VERTEX *= keep;
	vec3 at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	float g = gust(at, TIME);
	at.x += g * 0.05 * k * k; at.z += g * 0.03 * k * k;
	VERTEX = (inverse(MODEL_MATRIX) * vec4(at, 1.0)).xyz;
	NORMAL = normalize(inverse(mat3(MODEL_MATRIX)) * vec3(0.0, 1.0, 0.0));
	float v = fract(sin(dot(p, vec2(12.9, 78.2))) * 43758.5);
	tone = mix(GRASS_A, GRASS_B, clamp(w.x + (v - 0.5) * 0.5, 0.0, 1.0)) * (0.74 + 0.52 * k + 0.5 * (n - 0.45)) * (0.9 + 0.25 * v) * f.r * f.r * clouds(root, TIME);
	float wide = textureLod(detail, vec3(p * 0.017 + 0.2, float(GRASS)), 3.0).r;
	tone *= mix(vec3(0.80, 0.86, 0.84), vec3(1.14, 1.08, 1.0), smoothstep(0.38, 0.58, wide));
	tone = mix(tone, mix(vec3(0.27, 0.30, 0.15), vec3(0.56, 0.50, 0.30), k * 0.85 + (v - 0.5) * 0.4) * (0.62 + 0.55 * k) * f.r * f.r * clouds(root, TIME), dune);
	lamp = f.b;
}

void fragment() {
	if (!FRONT_FACING) NORMAL = -NORMAL;               // Halme von beiden Seiten gleich hell
	ALBEDO = tone;
	EMISSION = lamplight(tone, lamp, vec3(0.0), TIME);
	ROUGHNESS = 1.0;
}
