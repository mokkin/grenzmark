shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, diffuse_lambert, specular_disabled;
#include "common.gdshaderinc"
#include "swell.gdshaderinc"
// Schaum auf dem Wasser: Kielwasser (COLOR.r = 0), Wellenringe (0.5) und aufgewühlte Stellen (1). COLOR.a = Stärke.
varying vec3 world;
varying flat float kind;
varying float power;

void vertex() {
	world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	float h = swell(vec2(world.x, -world.z)).x * UV2.x;
	VERTEX.y += h; world.y += h;
	NORMAL = vec3(0.0, 1.0, 0.0);
	kind = COLOR.r; power = COLOR.a;
}

void fragment() {
	vec2 p = world.xz;
	float age = UV2.y, a = 0.0;
	vec4 n1 = texture(detail, vec3(p * 0.62 + vec2(TIME * 0.021, -TIME * 0.013), WAVES)), n2 = texture(detail, vec3(p.yx * 1.35 - vec2(TIME * 0.03, TIME * 0.017), WAVES));
	float n3 = texture(detail, vec3(p * 2.7 + vec2(-TIME * 0.05, TIME * 0.04), WAVES)).a;
	float torn = n1.a * 0.55 + n2.a * 0.45, soft = n1.r, bright = 1.0;
	// Schaumnetz: feine Adern, die beim Altern übrig bleiben
	float lace = max(smoothstep(0.76, 0.97, n1.a), 0.85 * smoothstep(0.82, 0.985, n2.a));
	if (kind < 0.25) {
		// Zwei auseinanderlaufende Bugwellen, dazwischen der Wirbel hinter dem Heck
		float u = abs(UV.x) + (soft - 0.45) * 0.22 * smoothstep(0.02, 0.3, age), fresh = exp(-age * 7.0);
		float edge = smoothstep(0.58, 0.86, u) * smoothstep(1.02, 0.92, u), churn = smoothstep(0.78, 0.12, u);
		a = edge * (fresh * (0.62 + 0.38 * n3) + (1.0 - age) * (0.62 * lace + 0.20 * smoothstep(0.35, 0.85, n3 * torn * 1.6)));
		a += churn * (fresh * (0.45 + 0.55 * n3) + exp(-age * 2.4) * (0.72 * lace + 0.22 * smoothstep(0.3, 0.8, n3 * torn * 1.6)) + 0.07 * (1.0 - age));
		a *= pow(1.0 - age, 0.8);
	} else if (kind < 0.75) {
		// Kleine Wellen laufen auseinander: hell, wo sie sich zum Licht neigen, dunkel auf der Rückseite. Große Ringe tragen dazu zerrissenen Schaum
		float wide = max(COLOR.g * 8.0, 0.1), len = length(UV), r = len + (soft - 0.45) * 0.08, q = 0.08 + 0.84 * sqrt(age), w = (0.150 + 0.050 * age) / sqrt(max(wide, 0.35));
		float x = (r - q) / w, train = smoothstep(0.55, 0.05, x) * smoothstep(-3.4, -0.2, x), slope = cos(x * 6.2832) * train * smoothstep(0.0, 0.10, len);
		float side = dot(UV / max(len, 0.001), normalize(vec2(sunward.x, -sunward.z) + vec2(0.0001))), lit = slope * (0.30 + 0.70 * side) * (1.0 - age);
		float rim = smoothstep(0.030 + 0.030 * age, 0.0, abs(r - q)) * smoothstep(0.30, 0.85, torn) * smoothstep(0.35, 1.3, wide) * (1.0 - age) * 0.7;
		bright = lit > 0.0 ? 1.0 : 0.0; bright = mix(bright, 1.0, clamp(rim * 2.0, 0.0, 1.0));
		a = max(abs(lit) * (lit > 0.0 ? 0.62 : 0.85), rim);
	} else {
		// Aufgewühlt: erst dichte Gischt, dann nur noch ein treibendes Schaumnetz
		float r = length(UV) + (soft - 0.5) * 0.9 + (n3 - 0.6) * 0.18, fresh = exp(-age * 9.0);
		a = smoothstep(0.95, 0.30, r) * (fresh * (0.35 + 0.65 * n3) + (1.0 - age * age) * (0.78 * lace + 0.20 * smoothstep(0.35, 0.8, n3 * torn * 1.6)));
	}
	vec3 f = fog_at(world);
	float seen = f.r * f.r;
	vec3 c = mix(vec3(0.010, 0.036, 0.050), vec3(0.70, 0.74, 0.73), bright) * clouds(world, TIME);
	ALBEDO = c * seen;
	EMISSION = lamplight(c, f.b, world, TIME) * seen;
	ALPHA = clamp(a * power, 0.0, 0.74) * smoothstep(0.0, 0.25, f.r);
	ROUGHNESS = 1.0;
}
