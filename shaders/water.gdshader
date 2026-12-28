shader_type spatial;
render_mode blend_mix, depth_draw_never, diffuse_lambert, specular_schlick_ggx;
#include "common.gdshaderinc"
#include "swell.gdshaderinc"
uniform float salt = 0.0;                             // 1 = Meer: türkise Untiefen, Brandung, Schaumkronen
varying vec3 world;
varying float depth;
varying float mud;
varying float high;

void vertex() {
	depth = UV.x;                                     // Wassertiefe je Ecke
	mud = UV.y;                                       // 1 = schlammige Lache: trüb und ohne Schaum
	world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	float force = swell_force(depth);
	vec3 s = swell(vec2(world.x, -world.z)) * force;
	VERTEX.y += s.x;
	world.y += s.x;
	high = s.x / CREST;
	NORMAL = normalize(vec3(-s.y, 1.0, s.z));
}

// Neigung einer Wellenlage in Weltrichtung (x, z)
vec2 ripple(vec2 uv) {
	vec4 t = texture(detail, vec3(uv, RIPPLES));
	return vec2(t.g, -t.b) * 2.0 + vec2(-1.0, 1.0);
}

void fragment() {
	vec2 p = world.xz;
	float seen = fog_at(world).r; seen *= seen;
	float r1 = texture(detail, vec3(p * 0.16 + vec2(TIME * 0.016, TIME * 0.011), WAVES)).r, r2 = texture(detail, vec3(p.yx * 0.31 + vec2(-TIME * 0.021, TIME * 0.017), WAVES)).r;
	float sea = smoothstep(0.40, 1.45, depth), clear = max(depth, 0.0);

	// Kräuselung in drei Größen. Böen ziehen als raue Flecken übers Wasser, dazwischen liegt es glatt.
	vec2 way = wind.xy * TIME;
	float puff = smoothstep(0.34, 0.60, texture(detail, vec3(p * 0.05 - way * 0.010, NOISE)).r + 0.16 * (wind.z - 0.5));
	vec2 fine = ripple(p.yx * 0.93 - way.yx * 0.050 + 0.4);
	vec2 tilt = ripple(p * 0.21 - way * 0.016) * mix(0.16, 0.42, salt) + ripple(p.yx * 0.37 - way.yx * 0.026 + vec2(TIME * 0.006, 0.3)).yx * mix(0.17, 0.36, salt) + fine.yx * mix(0.26, 0.30, salt);
	tilt *= mix(mix(0.30, 0.62, salt), 1.0, puff) * (1.0 - 0.6 * mud) * smoothstep(0.0, 0.10, clear);
	vec3 swellside = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz, up = normalize(swellside + vec3(tilt.x, 0.0, tilt.y)), eye = normalize((INV_VIEW_MATRIX * vec4(VIEW, 0.0)).xyz);

	// Farbe des Wasserkörpers: Teiche und Flüsse grünlich braun und trüb, das Meer erst türkis, dann tiefblau
	vec3 c = mix(vec3(0.160, 0.160, 0.085), vec3(0.030, 0.082, 0.072), smoothstep(0.0, 0.34, clear + (r1 - 0.5) * 0.10));
	c = mix(c, mix(vec3(0.150, 0.330, 0.300), vec3(0.028, 0.125, 0.150), smoothstep(0.03, 0.62, clear + (r1 - 0.5) * 0.14)), salt);
	c = mix(c, vec3(0.21, 0.175, 0.115) * (0.8 + 0.4 * r1), mud * 0.8);
	c = mix(c, vec3(0.014, 0.060, 0.094) * (0.74 + 0.52 * r1), sea * 0.9);
	c += vec3(0.010, 0.050, 0.048) * max(0.0, high) * smoothstep(0.3, 1.0, depth) * 1.5;   // in den Wellenkämmen scheint Licht durch
	float cover = 1.0 - exp(-clear * mix(9.0, 4.4, salt));

	// Stille Buchten der Teiche: Algen und Entengrütze
	float still = (1.0 - salt) * (1.0 - mud) * smoothstep(0.50, 0.60, texture(detail, vec3(p * 0.075 + 0.31, NOISE)).r + 0.10 * (r2 - 0.5)) * smoothstep(0.02, 0.08, depth) * smoothstep(0.36, 0.16, depth);
	still *= smoothstep(0.30, 0.62, texture(detail, vec3(p * 1.9 + tilt * 0.05, NOISE)).r + still * 0.25);
	c = mix(c, vec3(0.105, 0.150, 0.040) * (0.6 + 0.9 * r2), still * 0.85);
	cover = max(cover, still * 0.9);

	// Schaum. Am Teich nur ein Hauch, am Meer zerrissene Säume und Brandung
	float wave = sin(depth * 95.0 - TIME * 1.5 + r1 * 5.0) * 0.5 + 0.5, foam = 0.0, glint = 0.0;
	if (salt > 0.5) {
		float n1 = texture(detail, vec3(p * 0.52 + vec2(TIME * 0.012, -TIME * 0.008), WAVES)).a, n2 = texture(detail, vec3(p.yx * 0.83 + vec2(-TIME * 0.010, TIME * 0.014), WAVES)).a;
		float lace = smoothstep(0.80, 0.985, n1) * 0.75 + smoothstep(0.86, 0.99, n2) * 0.55;
		float tear = texture(detail, vec3(p * 1.35 + vec2(TIME * 0.006, 0.0), NOISE)).r, shred = texture(detail, vec3(p.yx * 3.3 - vec2(TIME * 0.010, TIME * 0.007), NOISE)).r;
		// Der Saum wandert: jede Welle leckt ein Stück hinauf, reißt unterwegs auf und lässt beim Ablaufen Schaumfetzen liegen
		float beat = TIME * 0.62 + r1 * 9.0 + p.x * 0.21 - p.y * 0.17, reach = 0.020 + 0.020 * sin(beat) + (tear - 0.5) * 0.020, run = max(0.0, cos(beat)), film = smoothstep(0.40 - 0.14 * run, 0.68, shred * 0.55 + tear * 0.45);
		foam = smoothstep(reach + 0.012, reach, depth) * smoothstep(reach - 0.018, reach - 0.002, depth) * film * (0.30 + 0.60 * run);
		foam += smoothstep(0.050, 0.0, depth) * smoothstep(0.62, 0.92, wave * 0.30 + shred * 0.70) * 0.70 + smoothstep(0.045, 0.004, depth) * lace * 0.45;
		// Brandung: Schaumlinien laufen aufs Ufer zu und werden dort breiter
		float roll = fract(depth * 5.2 + TIME * 0.085 + (r2 - 0.5) * 0.55 + (tear - 0.5) * 0.26 + (shred - 0.5) * 0.09), shallow = smoothstep(0.30, 0.03, depth);
		foam += shallow * (smoothstep(0.0, 0.022, roll) * smoothstep(0.17, 0.04, roll) * (0.18 + 0.82 * smoothstep(0.42, 0.72, shred * 0.6 + n1 * 0.4)) * 0.80 + smoothstep(0.0, 0.022, roll) * smoothstep(0.75, 0.0, roll) * lace * 0.42);
		// Schaumkronen: nur wo der Wind gerade zupackt, und nur auf den höchsten Kämmen
		float squall = smoothstep(0.50, 0.63, texture(detail, vec3(p * 0.047 + vec2(-TIME * 0.004, TIME * 0.005), WAVES)).r), crest = smoothstep(0.60, 0.98, high + (r2 - 0.5) * 0.7);
		foam += crest * squall * lace * sea * 0.55;
		// Mondlicht: feine Glitzerstreifen auf den Wellenkämmen
		if (night > 0.0) {
			float g1 = texture(detail, vec3(vec2(p.x * 0.55 + p.y * 0.2, p.y * 1.5) + vec2(TIME * 0.03, -TIME * 0.02), WAVES)).a, g2 = texture(detail, vec3(vec2(p.x * 0.9, p.y * 2.1 - p.x * 0.3) - vec2(TIME * 0.035, TIME * 0.02), WAVES)).a;
			glint = pow(g1 * g2, 9.0) * (0.30 + 0.45 * clamp(high + 0.4, 0.0, 1.0)) * smoothstep(0.05, 0.6, depth) * night;
		}
	}
	else foam = smoothstep(0.016, 0.0, depth) * smoothstep(0.45, 0.75, wave * 0.4 + r2 * 0.7) * 0.25;
	foam = clamp(foam * (1.0 - mud * 0.93), 0.0, 0.62);
	c = mix(c, vec3(0.66, 0.68, 0.63), foam);
	c *= clouds(world, TIME);

	// Der Himmel spiegelt sich, am stärksten auf Wellen, die sich vom Betrachter wegneigen
	float face = clamp(dot(up, eye), 0.0, 1.0), mirror = (0.035 + 0.965 * pow(1.0 - face, 3.4)) * (1.0 - still * 0.9) * (1.0 - foam) * (1.0 - 0.7 * mud);
	mirror *= smoothstep(0.0, 0.05, clear);

	ALBEDO = c * (1.0 - mirror) * seen;
	EMISSION = (lamplight(c, fog_at(world).b, world, TIME) + heaven(reflect(-eye, up)) * mirror + vec3(0.55, 0.68, 1.0) * glint) * seen;
	ALPHA = clamp(max(cover, mirror) + foam * 0.7 + mud * 0.22, 0.0, 0.985) * smoothstep(-0.003, 0.008, depth);
	vec2 gentle = tilt / (1.0 + 1.1 * length(tilt));   // für das Sonnenlicht flacher, sonst kippen steile Kräusel in den eigenen Schatten
	NORMAL = normalize((VIEW_MATRIX * vec4(swellside + vec3(gentle.x, 0.0, gentle.y), 0.0)).xyz);
	IRRADIANCE = dome(up);
	ROUGHNESS = mix(0.10 + 0.08 * sea, 0.8, max(still, foam));
	SPECULAR = 0.6 * (1.0 - still) * seen;
}
