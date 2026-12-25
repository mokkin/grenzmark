// Oberfläche von Gebäuden, Figuren und Zierrat: Textur, Verwitterung, Silberglanz, Licht. Braucht world, id und foot aus dem Eckenteil.
void fragment() {
#ifdef SITE
	if (world.y > built_to(world, id)) discard;
#endif
	vec3 f = fog_at(world);
	float seen = f.r * f.r;
	vec4 t = texture(detail, vec3(UV * SCALE[id], float(id)));
	vec3 c = COLOR.rgb * tint;
	if (id == GLOW) {
		ALBEDO = vec3(0.0);
		EMISSION = c * seen * mix(0.62, 1.35, night) * (0.92 + 0.08 * sin(TIME * 7.0 + world.x * 9.0));
#ifdef SITE
		EMISSION *= 0.05;   // im Rohbau brennt noch kein Licht
#endif
	} else {
		if (id > 0) {
			c *= 0.12 + t.r * 1.76;
			// Feinstruktur für die Nähe, unregelmäßig genug, dass nichts nach Plastik aussieht
			vec4 g = texture(detail, vec3(UV.yx * SCALE[id] * 3.7 + 0.31, float(id)));
			c *= 0.70 + g.r * 0.62;
			t.gb = mix(t.gb, g.gb, 0.3);
			NORMAL_MAP = vec3(t.gb, 1.0);
			NORMAL_MAP_DEPTH = BUMP[id];
		}
		// Verwitterung in großen Flecken, Schmutz am Boden
		float age = texture(detail, vec3(world.xz * 0.21 + world.y * 0.13, float(GRASS))).r;
		c *= mix(vec3(0.70, 0.67, 0.62), vec3(1.10, 1.09, 1.06), smoothstep(0.22, 0.72, age));
		c *= mix(vec3(0.66, 0.62, 0.55), vec3(1.0), smoothstep(-0.12, 0.34, foot));
		float vein = 0.0;
		vec3 shine = vec3(0.0);
		if (id == SILVER) {
			// Adern: hell und blank, darüber wandert ein weicher Glanz, einzelne Körner blitzen auf
			vein = t.a;
			vec3 v = normalize(VIEW);
			float sweep = pow(0.5 + 0.5 * sin(dot(world, vec3(2.3, 3.1, 1.6)) - TIME * 1.1 + dot(v, NORMAL) * 5.0), 7.0);
			vec2 cell = floor(UV * 46.0);
			float h = fract(sin(dot(cell, vec2(12.99, 78.23))) * 43758.55);
			vec2 q = fract(UV * 46.0) - 0.5;
			float spark = step(0.80, h) * smoothstep(0.42, 0.05, length(q)) * pow(max(0.0, sin(TIME * (1.1 + h) + h * 57.0 + v.x * 14.0 + v.y * 11.0)), 14.0);
			c = mix(c, vec3(0.80, 0.86, 0.95), vein * 0.85);
			shine = (vec3(0.62, 0.74, 0.95) * (0.22 + 0.80 * sweep) * vein * vein + vec3(1.0, 1.0, 0.96) * spark * (0.25 + vein) * 1.3) * mix(1.0, 0.6, night);
		}
#ifdef SITE
		if (!FRONT_FACING) {
			// Blick von oben hinein: bei Balken und massivem Mauerwerk die Schnittfläche, sonst die Innenwand im Schatten
			NORMAL_MAP = vec3(0.5, 0.5, 1.0);
			if (id == PLANKS || massive > 0.5) { NORMAL = normalize((VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz); c *= id == PLANKS ? 1.2 : 0.92; } else c *= 0.5;
		}
#endif
		c *= clouds(world, TIME);
		ALBEDO = c * seen;
		EMISSION = (lamplight(c, f.b, world, TIME) + shine) * seen;
		METALLIC = id == METAL ? 0.82 * (1.0 - 0.6 * night) * seen : 0.0;
		if (id == SKIN) BACKLIGHT = c * seen * vec3(0.22, 0.07, 0.04);
		ROUGHNESS = id == METAL ? 0.30 + 0.32 * (1.0 - age) + 0.2 * (0.5 - t.r) : id == SILVER ? mix(0.9, 0.24, vein) : 0.92 - (id > 0 ? t.a * 0.5 : 0.0);
		SPECULAR = (id == METAL ? 0.7 : id == SILVER ? 0.28 + 0.6 * vein : 0.28) * seen;
	}
}
