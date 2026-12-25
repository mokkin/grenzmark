// Dünung: Höhe und Neigung (nach x und y der Karte). Dieselben Zahlen stehen in src/Art/Models.cs, Klasse Swell.
uniform float clock = 0.0;
const vec4 WAVE[4] = vec4[4](vec4(0.69, 0.72, 0.80, 0.040), vec4(-0.05, 1.00, 1.37, 0.023), vec4(0.98, 0.20, 2.35, 0.011), vec4(0.42, 0.91, 3.10, 0.007));
const float PACE[4] = float[4](1.05, 1.45, 2.05, 2.45);
const float CREST = 0.081;

float swell_force(float depth) { return smoothstep(0.14, 1.04, depth); }
vec3 swell(vec2 p) {
	vec3 s = vec3(0.0);
	for (int i = 0; i < 4; i++) {
		vec4 w = WAVE[i];
		float a = dot(p, w.xy) * w.z - clock * PACE[i];
		s += vec3(sin(a), w.xy * w.z * cos(a)) * w.w;
	}
	return s;
}
