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
	vec4 n1 = texture(detail, vec3(p * 0.62 + vec2(TIME * 0.021, -TIME * 0.013), float(WATER))), n2 = texture(detail, vec3(p.yx * 1.35 - vec2(TIME * 0.03, TIME * 0.017), float(WATER)));
	float torn = n1.a * 0.55 + n2.a * 0.45, soft = n1.r;
	if (kind < 0.25) {
		// Zwei auseinanderlaufende Bugwellen, dazwischen der Wirbel hinter dem Heck
		float u = abs(UV.x);
		float edge = smoothstep(0.52, 0.84, u) * smoothstep(1.0, 0.88, u);
		float churn = smoothstep(0.62, 0.05, u) * exp(-age * 3.2) * 0.95;
		float lace = smoothstep(0.75, 0.2, u) * (1.0 - age) * 0.32;
		float t = smoothstep(0.30 + 0.32 * age, 0.72 + 0.2 * age, torn);
		a = edge * mix(0.95, 0.5, age) * mix(t, 1.0, 0.35 * (1.0 - age)) + churn * mix(t, 1.0, 0.45) + lace * smoothstep(0.48, 0.78, torn);
		a *= pow(1.0 - age, 1.3);
	} else if (kind < 0.75) {
		float r = length(UV), q = 0.12 + 0.82 * sqrt(age);
		a = smoothstep(0.10, 0.0, abs(r - q)) + 0.55 * smoothstep(0.07, 0.0, abs(r - q * 0.55));
		a *= (1.0 - age) * (0.45 + 0.55 * soft);
	} else {
		float r = length(UV) + (soft - 0.5) * 0.45;
		a = smoothstep(1.0, 0.25, r) * smoothstep(0.28 + 0.4 * age, 0.75, torn) * (1.0 - age * age);
	}
	vec3 f = fog_at(world);
	float seen = f.r * f.r;
	vec3 c = vec3(0.70, 0.74, 0.73) * clouds(world, TIME);
	ALBEDO = c * seen;
	EMISSION = lamplight(c, f.b, world, TIME) * seen;
	ALPHA = clamp(a * power, 0.0, 0.86) * smoothstep(0.0, 0.25, f.r);
	ROUGHNESS = 1.0;
}
