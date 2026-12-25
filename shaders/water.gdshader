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

void fragment() {
	vec2 p = world.xz;
	float seen = fog_at(world).r; seen *= seen;
	vec4 a = texture(detail, vec3(p * 0.16 + vec2(TIME * 0.016, TIME * 0.011), float(WATER)));
	vec4 b = texture(detail, vec3(p.yx * 0.31 + vec2(-TIME * 0.021, TIME * 0.017), float(WATER)));
	float d = clamp(depth / 0.24, 0.0, 1.0), wide = clamp(depth / 0.62, 0.0, 1.0);
	float sea = smoothstep(0.40, 1.45, depth);
	vec3 c = mix(vec3(0.24, 0.31, 0.25), vec3(0.035, 0.105, 0.13), smoothstep(0.1, 1.0, d + (a.r - 0.5) * 0.25));
	c = mix(c, mix(vec3(0.17, 0.37, 0.35), vec3(0.030, 0.135, 0.165), smoothstep(0.05, 1.0, wide + (a.r - 0.5) * 0.22)), salt);
	c = mix(c, vec3(0.21, 0.175, 0.115) * (0.8 + 0.4 * a.r), mud * 0.8);
	// Offenes Meer: tieferes Blau, in den Wellenkämmen scheint Licht durch
	c = mix(c, vec3(0.016, 0.066, 0.102) * (0.72 + 0.56 * a.r), sea * 0.88);
	c += vec3(0.010, 0.050, 0.048) * max(0.0, high) * smoothstep(0.3, 1.0, depth) * 1.5;
	// Helle Lichtnetze und Schaum an der Uferlinie
	c += vec3(0.22, 0.26, 0.23) * pow(a.a * b.a, 6.0) * 0.7 * (1.0 - 0.96 * sea) * (1.0 - 0.55 * salt);
	float wave = sin(depth * 95.0 - TIME * 1.5 + a.r * 5.0) * 0.5 + 0.5;
	float foam = smoothstep(0.075, 0.0, depth) * smoothstep(0.35, 0.75, wave * 0.6 + b.r * 0.6) + smoothstep(0.022, 0.0, depth);
	// Mondlicht auf dem Meer: nur feine Glitzerstreifen auf den Wellenkämmen
	float g1 = texture(detail, vec3(vec2(p.x * 0.55 + p.y * 0.2, p.y * 1.5) + vec2(TIME * 0.03, -TIME * 0.02), float(WATER))).a, g2 = texture(detail, vec3(vec2(p.x * 0.9, p.y * 2.1 - p.x * 0.3) - vec2(TIME * 0.035, TIME * 0.02), float(WATER))).a;
	float glint = pow(g1 * g2, 9.0) * (0.30 + 0.45 * clamp(high + 0.4, 0.0, 1.0)) * smoothstep(0.05, 0.6, depth);
	if (salt > 0.5) {
		// Zerrissenes Schaumnetz aus zwei Lagen
		float n1 = texture(detail, vec3(p * 0.52 + vec2(TIME * 0.012, -TIME * 0.008), float(WATER))).a, n2 = texture(detail, vec3(p.yx * 0.83 + vec2(-TIME * 0.010, TIME * 0.014), float(WATER))).a;
		float lace = smoothstep(0.80, 0.985, n1) * 0.75 + smoothstep(0.86, 0.99, n2) * 0.55;
		// Brandung: Schaumlinien laufen aufs Ufer zu und werden dort breiter
		float roll = fract(depth * 5.2 + TIME * 0.085 + (b.r - 0.5) * 0.55), shallow = smoothstep(0.33, 0.03, depth);
		foam += shallow * (smoothstep(0.16, 0.03, roll) * (0.35 + 0.65 * smoothstep(0.55, 0.95, n1)) * 0.75 + smoothstep(0.75, 0.0, roll) * lace * 0.42);
		// Schaumkronen: nur wo der Wind gerade zupackt, und nur auf den höchsten Kämmen
		float squall = smoothstep(0.50, 0.63, texture(detail, vec3(p * 0.047 + vec2(-TIME * 0.004, TIME * 0.005), float(WATER))).r);
		float crest = smoothstep(0.60, 0.98, high + (b.r - 0.5) * 0.7);
		foam += crest * squall * lace * sea * 0.55;
	}
	else foam *= 0.45;                                // Teiche und Flüsse: nur ein schmaler heller Saum
	foam *= 1.0 - mud * 0.93;
	c = mix(c, vec3(0.66, 0.68, 0.63), clamp(foam, 0.0, 0.62));
	// Flach gesehen spiegelt sich der Himmel
	float sky = pow(1.0 - clamp(dot(normalize(NORMAL), normalize(VIEW)), 0.0, 1.0), 3.0) * smoothstep(0.25, 1.0, depth);
	c = mix(c, mix(vec3(0.42, 0.52, 0.60), vec3(0.05, 0.07, 0.13), night), sky * 0.55);
	c *= clouds(world, TIME);
	ALBEDO = c * seen;
	EMISSION = (lamplight(c, fog_at(world).b, world, TIME) + vec3(0.55, 0.68, 1.0) * night * mix(pow(a.a * b.a, 4.0) * 0.5, glint, salt)) * seen;
	float cover = mix(mix(0.45, 0.93, smoothstep(0.0, 0.7, d)), mix(0.30, 0.94, smoothstep(0.0, 0.95, wide)), salt);
	ALPHA = clamp(cover + foam * 0.5 + mud * 0.22 + sea * 0.07, 0.0, 1.0) * smoothstep(-0.004, 0.012, depth);
	NORMAL_MAP = vec3((a.gb + b.gb) * 0.5, 1.0);
	NORMAL_MAP_DEPTH = 0.55 + 0.35 * sea;
	ROUGHNESS = 0.09 + 0.09 * sea;
	SPECULAR = 0.7 * seen;
}
