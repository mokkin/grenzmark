// Oberfläche von Gebäuden, Figuren und Zierrat: Textur, Verwitterung, Silberglanz, Licht. Braucht world, id und foot aus dem Eckenteil.
float mote(vec3 i) { return fract(sin(dot(i, vec3(127.1, 311.7, 74.7))) * 43758.545); }
float murk(vec3 p) {
	vec3 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(mix(mote(i), mote(i + vec3(1, 0, 0)), f.x), mix(mote(i + vec3(0, 1, 0)), mote(i + vec3(1, 1, 0)), f.x), f.y), mix(mix(mote(i + vec3(0, 0, 1)), mote(i + vec3(1, 0, 1)), f.x), mix(mote(i + vec3(0, 1, 1)), mote(i + vec3(1, 1, 1)), f.x), f.y), f.z);
}
// Gang im Gestein: ebene, leicht verworfene Platten im Abstand gap. An der Oberfläche erscheinen sie als kantige Linien, breit, wo der Fels flach angeschnitten ist
float seam(vec3 p, vec3 dir, float gap, float warp, float wide, float blur) {
	float q = dot(p, dir) / gap + warp, k = floor(q), h = fract(sin(k * 127.1 + gap * 311.7) * 43758.55), w = wide * (0.35 + 1.4 * h * h);
	return (1.0 - smoothstep(w, w + blur, abs(fract(q) - 0.5 + (h - 0.5) * 0.5) * gap)) * min(1.0, 2.4 * w / blur);
}
// Silber: wenige kräftige Gänge, schräg dazu schmalere und haarfeine Risse, alle vielfach unterbrochen und körnig
float lode(vec3 p) {
	float m = murk(p * 11.0), f = murk(p * 29.0), blur = max(length(dFdx(p)), length(dFdy(p))) * 0.7 + 0.002, warp = (murk(p * 3.1 + 3.0) - 0.5) * 0.85 + (m - 0.5) * 0.30 + (f - 0.5) * 0.10;
	float main = seam(p, vec3(0.620, 0.550, 0.559), 0.34, warp, 0.0100, blur) * smoothstep(0.38, 0.56, murk(p * 3.7 + 9.0));
	float side = seam(p, vec3(-0.702, 0.381, 0.602), 0.27, warp * 1.2 + 0.3, 0.0050, blur) * smoothstep(0.46, 0.62, murk(p * 4.3 + 21.0));
	float hair = seam(p, vec3(0.100, 0.861, -0.499), 0.15, warp * 1.7, 0.0018, blur) * smoothstep(0.44, 0.60, murk(p * 5.0 + 33.0));
	return clamp(max(main, max(side * 0.85, hair * 0.60)) * (0.50 + f), 0.0, 1.0);
}
void fragment() {
#ifdef SITE
	if (world.y > built_to(world, id)) discard;
#endif
	vec3 f = fog_at(world);
	float seen = f.r * f.r;
	vec3 c = COLOR.rgb * tint;
	if (id == GLOW) {
		ALBEDO = vec3(0.0);
		EMISSION = c * seen * mix(0.62, 1.35, night) * (0.92 + 0.08 * sin(TIME * 7.0 + world.x * 9.0));
#ifdef SITE
		EMISSION *= 0.05;   // im Rohbau brennt noch kein Licht
#endif
	} else if (id == PANE) {
		// Bleiverglasung aus Rauten, jede etwas anders geneigt: tagsüber dunkel mit dem Hof im Spiegel, abends scheint das Licht von innen heraus
		vec2 q = vec2(UV.x + UV.y * 0.72, UV.x - UV.y * 0.72) * 15.0, cell = floor(q), g = abs(fract(q) - 0.5), w = fwidth(q);
		float blur = max(max(w.x, w.y), 0.01), fine = 1.0 - smoothstep(0.35, 0.9, blur), lead = mix(0.20, smoothstep(0.445 - blur, 0.445 + blur, max(g.x, g.y)), fine);
		float h = fract(sin(dot(cell, vec2(12.99, 78.23))) * 43758.55), k = fract(h * 91.7);
		vec3 up = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz), eye = normalize((INV_VIEW_MATRIX * vec4(VIEW, 0.0)).xyz);
		up = normalize(up + (vec3(up.z, 0.0, -up.x) * (h - 0.5) + vec3(0.0, k - 0.5, 0.0)) * 0.26 * fine);
		vec3 beam = reflect(-eye, up), yard = mix(vec3(0.17, 0.16, 0.11) * (0.35 + 1.3 * dot(sky_above, vec3(0.4))), heaven(beam), smoothstep(-0.15, 0.15, beam.y));
		float mirror = 0.10 + 0.90 * pow(1.0 - clamp(dot(up, eye), 0.0, 1.0), 4.0);
		vec3 inside = vec3(0.020, 0.027, 0.025) * (0.6 + 1.1 * k), shine = c * mix(0.075, 1.40, night) * (0.70 + 0.55 * h) * (0.95 + 0.05 * sin(TIME * 5.0 + world.x * 9.0));
#ifdef SITE
		shine *= 0.0;
#endif
		ALBEDO = mix(vec3(0.012), vec3(0.085, 0.088, 0.092), lead) * seen;
		EMISSION = (1.0 - lead) * (inside * (1.0 - night) + shine + yard * mirror) * seen;
		NORMAL = normalize((VIEW_MATRIX * vec4(up, 0.0)).xyz);
		IRRADIANCE = dome(up);
		METALLIC = 0.0;
		ROUGHNESS = mix(0.24, 0.75, lead);
		SPECULAR = 0.55 * seen;
	} else if (id == WATER) {
		// Stehendes Wasser in Gräben, Brunnen und Trögen. Sehr dunkle Flächen sind Pech: zäh und fast ohne Wellen.
		vec2 p = world.xz;
		float stir = smoothstep(0.03, 0.10, COLOR.g);
		vec2 a = texture(detail, vec3(p * mix(0.17, 0.62, stir) + vec2(0.020, 0.013) * TIME * stir, RIPPLES)).gb * 2.0 - 1.0, b = texture(detail, vec3(mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8)) * p.yx * mix(0.29, 1.15, stir) - vec2(0.017, 0.024) * TIME * stir, RIPPLES)).gb * 2.0 - 1.0;
		vec2 tilt = vec2(a.x - b.y, b.x - a.y) * mix(0.045, 0.12, stir);
		vec3 up = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz + vec3(tilt.x, 0.0, tilt.y)), eye = normalize((INV_VIEW_MATRIX * vec4(VIEW, 0.0)).xyz);
		float mirror = (0.04 + 0.96 * pow(1.0 - clamp(dot(up, eye), 0.0, 1.0), 3.4)) * mix(0.55, 1.0, stir), scum = stir * smoothstep(0.50, 0.62, texture(detail, vec3(p * 0.33, NOISE)).r) * smoothstep(0.35, 0.60, texture(detail, vec3(p * 2.3, NOISE)).r) * step(world.y, -0.1);
		c = mix(c * (0.55 + 0.9 * texture(detail, vec3(p * 0.4, NOISE)).r), vec3(0.10, 0.145, 0.04), scum * 0.8) * clouds(world, TIME);
		mirror *= 1.0 - 0.9 * scum;
		ALBEDO = c * (1.0 - mirror) * seen;
		vec3 above = heaven(reflect(-eye, up));
		EMISSION = (lamplight(c, f.b, world, TIME) + mix(vec3(dot(above, vec3(0.3333))) * vec3(0.52, 0.43, 0.34), above, stir) * mirror) * seen;
		NORMAL = normalize((VIEW_MATRIX * vec4(up, 0.0)).xyz);
		IRRADIANCE = dome(up);
		METALLIC = 0.0;
		ROUGHNESS = mix(mix(0.24, 0.13, stir), 0.8, scum);
		SPECULAR = mix(0.20, 0.60, stir) * seen;
	} else {
		float gloss = 0.0;
		NORMAL_MAP = vec3(0.5, 0.5, 1.0);
		if (id > 0) {
			vec3 slope;
			c *= fabric(id, UV, slope, gloss) * 0.92;
			NORMAL_MAP = slope;
			NORMAL_MAP_DEPTH = BUMP[id];
		}
#ifdef FOLDS
		if (crease.x > 0.5) {
			// Faltenwurf, Nähte und Gesichtszüge aus der Kleiderkammer liegen über dem Gewebe
			vec3 at = vec3(fract(crease.x), crease.y, floor(crease.x));
			vec4 r = texture(hue, at);
			vec2 t = texture(form, at).rg * 2.0 - 1.0;
			c *= r.rgb * r.rgb * 4.0;
			gloss = clamp(gloss + (r.a - 0.5) * 1.6, 0.0, 1.0);
			t += id > 0 ? (NORMAL_MAP.rg * 2.0 - 1.0) * BUMP[id] * 0.8 : vec2(0.0);
			NORMAL_MAP = vec3(t / max(length(t), 1.0) * 0.5 + 0.5, 1.0);
			NORMAL_MAP_DEPTH = 1.0;
		}
#endif
		// Verwitterung in großen Flecken, Schmutz am Boden; Figuren haben nur staubige Füße
		float age = texture(detail, vec3(world.xz * 0.21 + world.y * 0.13, NOISE)).r;
#ifdef FIGURE
		c *= mix(vec3(0.72, 0.68, 0.62), vec3(1.0), smoothstep(-0.03, 0.11, foot));
#else
		c *= mix(vec3(0.70, 0.67, 0.62), vec3(1.10, 1.09, 1.06), smoothstep(0.22, 0.72, age));
		if (id >= THATCH && id < PLANKS || id == SHAKE || id == CLAY) {
			// Moos und Flechten auf den Dächern, vor allem dort, wo es lange feucht bleibt
			float damp = texture(detail, vec3(world.xz * 1.3 + world.y * 0.7, NOISE)).r;
			float moss = smoothstep(0.50, 0.26, age) * smoothstep(0.42, 0.62, damp + 0.25 * (0.5 - age));
			c = mix(c, vec3(0.115, 0.125, 0.048) * (0.55 + 1.1 * damp), 0.62 * moss);
		}
		c *= mix(vec3(0.66, 0.62, 0.55), vec3(1.0), smoothstep(-0.12, 0.34, foot));
#endif
		float vein = 0.0;
		vec3 shine = vec3(0.0);
		if (id == SILVER) {
			// Dunkles Gestein, durchzogen von feinen, körnigen Adern: darüber wandert ein weicher Glanz, einzelne Körner blitzen auf
			vec3 v = normalize(VIEW);
			vein = lode(world);
			vein *= 0.35 + 0.65 * smoothstep(0.25, 0.85, dot(c, vec3(1.8)) / max(dot(COLOR.rgb * tint, vec3(1.8)), 0.01));
			float sweep = pow(0.5 + 0.5 * sin(dot(world, vec3(2.3, 3.1, 1.6)) - TIME * 1.1 + dot(v, NORMAL) * 5.0), 7.0);
			vec2 cell = floor(UV * 150.0);
			float h = fract(sin(dot(cell, vec2(12.99, 78.23))) * 43758.55);
			vec2 q = fract(UV * 150.0) - 0.5;
			float spark = step(0.80, h) * smoothstep(0.42, 0.05, length(q)) * pow(max(0.0, sin(TIME * (1.1 + h) + h * 57.0 + v.x * 14.0 + v.y * 11.0)), 14.0);
			c = mix(c, vec3(0.40, 0.44, 0.50), vein * 0.8);
			shine = (vec3(0.62, 0.74, 0.95) * (0.22 + 0.80 * sweep) * vein * vein + vec3(1.0, 1.0, 0.96) * spark * (0.25 + vein) * 1.3) * mix(1.0, 0.6, night);
		}
#ifdef SITE
		if (!FRONT_FACING) {
			// Blick von oben hinein: bei Balken und massivem Mauerwerk die Schnittfläche, sonst die Innenwand im Schatten
			NORMAL_MAP = vec3(0.5, 0.5, 1.0);
			if (id == PLANKS || id == TIMBER || massive > 0.5) { NORMAL = normalize((VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz); c *= id == PLANKS || id == TIMBER ? 1.2 : 0.92; } else c *= 0.5;
		}
#endif
		c *= clouds(world, TIME);
		ALBEDO = c * seen;
		EMISSION = (lamplight(c, f.b, world, TIME) + shine) * seen;
		bool steel = id == METAL || id == MAIL;
		METALLIC = steel ? 0.82 * (1.0 - 0.6 * night) * seen : 0.0;
		if (id == SKIN) BACKLIGHT = c * seen * vec3(0.10, 0.042, 0.028);
		ROUGHNESS = steel ? 0.72 - 0.48 * gloss + 0.22 * (1.0 - age) : id == SILVER ? mix(0.9, 0.24, vein) : 0.96 - gloss * 0.5;
		SPECULAR = (steel ? 0.7 : id == SILVER ? 0.28 + 0.6 * vein : 0.28) * seen;
		// Auch im Schatten formen Falten, Fugen und Fell das Licht
		vec2 tilt = (NORMAL_MAP.rg * 2.0 - 1.0) * NORMAL_MAP_DEPTH;
		IRRADIANCE = dome((INV_VIEW_MATRIX * vec4(normalize(NORMAL + TANGENT * tilt.x + BINORMAL * tilt.y), 0.0)).xyz);
#ifdef FIGURE
		IRRADIANCE.rgb *= 1.25;   // Figuren heben sich vom Boden ab
#endif
	}
}
