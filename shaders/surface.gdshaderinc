// Oberfläche von Gebäuden, Figuren und Zierrat: Gewebe, Verwitterung, Glas, Wasser, Silberglanz, Licht. Braucht world, id und foot aus dem Eckenteil.
// Jeder Zweig legt nur Farbe, Neigung, Leuchten und Glanz fest; geschrieben wird einmal am Schluss, und Ableitungen stehen vor allen Zweigen:
// Direct3D (Windows ohne passendes OpenGL) übersetzt das doppelt so schnell wie getrennte Wege. Bleiglas und Wasser gibt es nur mit GLASS, Silberadern nur mit ORE.
#ifdef ORE
// Gang im Gestein: ebene, leicht verworfene Platten im Abstand gap. An der Oberfläche erscheinen sie als kantige Linien, breit, wo der Fels flach angeschnitten ist
float seam(float q, float gap, float wide, float blur) {
	float k = floor(q), h = fract(sin(k * 127.1 + gap * 311.7) * 43758.55), w = wide * (0.35 + 1.4 * h * h);
	return (1.0 - smoothstep(w, w + blur, abs(q - k - 0.5 + (h - 0.5) * 0.5) * gap)) * min(1.0, 2.4 * w / blur);
}
// Silber: wenige kräftige Gänge, schräg dazu schmalere und haarfeine Risse, alle vielfach unterbrochen und körnig. n = Rauschen, span = Breite eines Bildpunkts
float lode(vec3 p, vec4 n, float span) {
	float blur = span * 0.7 + 0.002, broad = clamp((n.r - 0.49) * 4.0 + 0.5, 0.0, 1.0), warp = (n.g - 0.5) * 0.85 + (n.b - 0.5) * 0.30 + (n.a - 0.5) * 0.10;
	float main = seam(dot(p, vec3(0.620, 0.550, 0.559)) / 0.34 + warp, 0.34, 0.0032 + 0.0120 * n.b, blur) * smoothstep(0.38, 0.56, broad) * smoothstep(0.08, 0.42, n.b);
	float side = seam(dot(p, vec3(-0.702, 0.381, 0.602)) / 0.27 + warp * 1.2 + 0.3, 0.27, 0.0050, blur) * smoothstep(0.46, 0.62, 1.0 - broad);
	float hair = seam(dot(p, vec3(0.100, 0.861, -0.499)) / 0.15 + warp * 1.7, 0.15, 0.0018, blur) * smoothstep(0.44, 0.60, n.g);
	return clamp(max(main, max(side * 0.85, hair * 0.60)) * (0.50 + n.a), 0.0, 1.0);
}
#endif
void fragment() {
#ifdef SITE
	if (world.y > built_to(world, id)) discard;
#endif
	vec3 f = fog_at(world);
	float seen = f.r * f.r;
	vec3 own = COLOR.rgb * tint, c = own, shine = vec3(0.0);
	float gloss, metal = 0.0, rough = 0.96, spec = 0.28;
	float span = max(length(dFdx(world)), length(dFdy(world))), lod = log2(max(span, 1e-5) * 512.0);   // Breite eines Bildpunkts auf der Fläche und Verkleinerungsstufe dazu
	vec2 tilt = vec2(0.0);
	vec3 along = TANGENT, across = BINORMAL;
#ifdef FOLDS
	vec2 cx = dFdx(crease), cy = dFdy(crease);
#endif
	vec3 slope, grain = fabric(id, UV, slope, gloss);
	// Verwitterung in großen Flecken
	float age = texture(detail, vec3(world.xz * 0.21 + world.y * 0.13, NOISE)).r;
#ifndef FIGURE
	// Ein Griff ins Rauschen für alle: Moos auf Dächern, Algen auf dem Graben, Adern im Fels
	float much = id == WATER ? -1.6 : id == SILVER ? -1.0 : 0.4;
	vec4 speck = textureLod(detail, vec3((world.xz + world.y * vec2(0.54, 0.62)) * exp2(much), NOISE), lod + much);
#endif
#ifdef GLASS
	// Bleiverglasung aus Rauten, jede etwas anders geneigt: tagsüber dunkel mit dem Hof im Spiegel, abends scheint das Licht von innen heraus.
	// Gerechnet wird immer und ohne Verzweigung, das ist billiger, als Direct3D den Zweig auflösen zu lassen
	float pane = id == PANE ? 1.0 : 0.0, stir = 0.0;
	vec2 rhomb = vec2(UV.x + UV.y * 0.72, UV.x - UV.y * 0.72) * 15.0, cell = floor(rhomb), rim = abs(rhomb - cell - 0.5), fine = fwidth(UV);
	float blur = max((fine.x + fine.y * 0.72) * 15.0, 0.01), clear = 1.0 - smoothstep(0.35, 0.9, blur), lead = mix(0.20, smoothstep(0.445 - blur, 0.445 + blur, max(rim.x, rim.y)), clear);
	float h = fract(sin(dot(cell, vec2(12.99, 78.23))) * 43758.55), k = fract(h * 91.7), glassy = (1.0 - lead) * pane;
	tilt = vec2(h - 0.5, k - 0.5) * (0.26 * clear * pane);
	shine = (vec3(0.020, 0.027, 0.025) * ((0.6 + 1.1 * k) * (1.0 - night)) + own * (mix(0.075, 1.40, night) * (0.70 + 0.55 * h) * (0.95 + 0.05 * sin(TIME * 5.0 + world.x * 9.0)))) * glassy;
	c = mix(c, vec3(0.012 + 0.076 * lead), pane);
	rough = mix(rough, 0.24 + 0.51 * lead, pane);
	spec = mix(spec, 0.55, pane);
#endif
	if (id == GLOW) {
		c = vec3(0.0);
		shine = own * mix(0.62, 1.35, night) * (0.92 + 0.08 * sin(TIME * 7.0 + world.x * 9.0));
#ifdef SITE
		shine *= 0.05;   // im Rohbau brennt noch kein Licht
#endif
	}
#ifdef GLASS
	else if (id == WATER) {
		// Stehendes Wasser in Gräben, Brunnen und Trögen. Sehr dunkle Flächen sind Pech: zäh und fast ohne Wellen
		stir = smoothstep(0.03, 0.10, COLOR.g);
		vec2 p = world.xz, a = textureLod(detail, vec3(p * mix(0.17, 0.62, stir) + vec2(0.020, 0.013) * TIME * stir, RIPPLES), lod - mix(2.5, 0.7, stir)).gb * 2.0 - 1.0;
		vec2 b = textureLod(detail, vec3(vec2(0.8 * p.y - 0.6 * p.x, 0.6 * p.y + 0.8 * p.x) * mix(0.29, 1.15, stir) - vec2(0.017, 0.024) * TIME * stir, RIPPLES), lod - mix(1.8, -0.2, stir)).gb * 2.0 - 1.0;
		tilt = vec2(a.x - b.y, b.x - a.y) * mix(0.045, 0.12, stir);
		along = VIEW_MATRIX[0].xyz;      // Wellen laufen nach der Welt, nicht nach dem Netz
		across = VIEW_MATRIX[2].xyz;
		// Entengrütze treibt nur auf Wasser unter Bodenhöhe
		float scum = stir * smoothstep(0.50, 0.62, speck.r) * step(world.y, -0.1) * smoothstep(0.40, 0.58, textureLod(detail, vec3(p * 2.3 + tilt * 0.06, NOISE), lod + 1.2).r);
		c = mix(c * (0.55 + 0.9 * speck.r), vec3(0.10, 0.145, 0.04), scum * 0.8);
		glassy = mix(0.55, 1.0, stir) * (1.0 - 0.9 * scum);
		rough = mix(mix(0.24, 0.13, stir), 0.80, scum);
		spec = mix(0.20, 0.60, stir);
	}
#else
	else if (id == PANE) {
		// Laterne am Schiff, Fensterloch im Rohbau
		c = vec3(0.020, 0.024, 0.024);
		rough = 0.40;
#ifndef SITE
		shine = own * mix(0.075, 1.40, night);
#endif
	}
#endif
	else if (id != PANE) {
		if (id > 0) { c *= grain * 0.92; tilt = (slope.xy * 2.0 - 1.0) * BUMP[id]; } else gloss = 0.0;
#ifdef FOLDS
		if (crease.x > 0.5) {
			// Faltenwurf, Nähte und Gesichtszüge aus der Kleiderkammer liegen über dem Gewebe
			vec3 at = vec3(fract(crease.x), crease.y, floor(crease.x));
			vec4 r = textureGrad(hue, at, cx, cy);
			c *= r.rgb * r.rgb * 4.0;
			gloss = clamp(gloss + (r.a - 0.5) * 1.6, 0.0, 1.0);
			tilt = textureGrad(form, at, cx, cy).rg * 2.0 - 1.0 + tilt * 0.8;
			tilt /= max(length(tilt), 1.0);
		}
#endif
#ifdef FIGURE
		c *= mix(vec3(0.72, 0.68, 0.62), vec3(1.0), smoothstep(-0.03, 0.11, foot));   // staubige Füße
#else
		c *= mix(vec3(0.70, 0.67, 0.62), vec3(1.10, 1.09, 1.06), smoothstep(0.22, 0.72, age));
		if (id >= THATCH && id < PLANKS || id == SHAKE || id == CLAY) {
			// Moos und Flechten auf den Dächern, vor allem dort, wo es lange feucht bleibt
			float moss = smoothstep(0.50, 0.26, age) * smoothstep(0.42, 0.62, speck.r + 0.25 * (0.5 - age));
			c = mix(c, vec3(0.115, 0.125, 0.048) * (0.55 + 1.1 * speck.r), 0.62 * moss);
		}
		c *= mix(vec3(0.66, 0.62, 0.55), vec3(1.0), smoothstep(-0.12, 0.34, foot));   // Schmutz am Boden
#endif
		rough = 0.96 - gloss * 0.5;
		if (id == METAL || id == MAIL) { metal = 0.82 * (1.0 - 0.6 * night); rough = 0.72 - 0.48 * gloss + 0.22 * (1.0 - age); spec = 0.7; }
#ifdef ORE
		if (id == SILVER) {
			// Dunkles Gestein, durchzogen von feinen, körnigen Adern: darüber wandert ein weicher Glanz, einzelne Körner blitzen auf
			vec3 v = normalize(VIEW);
			float vein = lode(world, speck, span) * (0.35 + 0.65 * smoothstep(0.25, 0.85, dot(c, vec3(1.8)) / max(dot(own, vec3(1.8)), 0.01)));
			float sweep = pow(0.5 + 0.5 * sin(dot(world, vec3(2.3, 3.1, 1.6)) - TIME * 1.1 + dot(v, NORMAL) * 5.0), 7.0);
			vec2 lump = floor(UV * 150.0), q = fract(UV * 150.0) - 0.5;
			float luck = fract(sin(dot(lump, vec2(12.99, 78.23))) * 43758.55);
			float spark = step(0.80, luck) * smoothstep(0.42, 0.05, length(q)) * pow(max(0.0, sin(TIME * (1.1 + luck) + luck * 57.0 + v.x * 14.0 + v.y * 11.0)), 14.0);
			c = mix(c, vec3(0.40, 0.44, 0.50), vein * 0.8);
			shine = (vec3(0.62, 0.74, 0.95) * (0.22 + 0.80 * sweep) * vein * vein + vec3(1.0, 1.0, 0.96) * spark * (0.25 + vein) * 1.3) * mix(1.0, 0.6, night);
			rough = mix(0.9, 0.24, vein);
			spec = 0.28 + 0.6 * vein;
		}
#else
		if (id == SILVER) { c = mix(c, vec3(0.40, 0.44, 0.50), 0.45); rough = 0.45; spec = 0.7; }   // Brocken auf der Schulter: zu klein für Adern
#endif
	}
#ifdef SITE
	// Blick von oben hinein: bei Balken und massivem Mauerwerk die Schnittfläche, sonst die Innenwand im Schatten
	bool cut = !FRONT_FACING, wood = id == PLANKS || id == TIMBER, solid = wood || massive > 0.5;
	if (cut) { tilt = vec2(0.0); c *= wood ? 1.2 : solid ? 0.92 : 0.5; }
#endif
	vec3 n = normalize(NORMAL + (along * tilt.x + across * tilt.y) / sqrt(max(1.0 - dot(tilt, tilt), 0.1)));
#ifdef SITE
	if (cut && solid) n = normalize((VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz);
#endif
	vec3 up = (INV_VIEW_MATRIX * vec4(n, 0.0)).xyz;
	c *= clouds(world, TIME);
#ifdef GLASS
	// Himmel, Hof und Grabenwand im Spiegel
	vec3 eye = normalize((INV_VIEW_MATRIX * vec4(VIEW, 0.0)).xyz), beam = reflect(-eye, up), above = heaven(beam);
	float face = 1.0 - clamp(dot(up, eye), 0.0, 1.0);
	face *= face;
	float mirror = glassy * mix(0.04 + 0.06 * pane + 0.10 * stir, 1.0, face * face);   // Wasser spiegelt etwas kräftiger als in Wirklichkeit, sonst wirkt es von oben stumpf
	vec3 low = mix(dot(above, vec3(0.3333)) * vec3(0.52, 0.43, 0.34), vec3(0.17, 0.16, 0.11) * (0.35 + 1.3 * dot(sky_above, vec3(0.4))), pane);
	c *= 1.0 - mirror;
	shine += mix(low, above, mix(stir, smoothstep(-0.15, 0.15, beam.y), pane)) * mirror;
#endif
	NORMAL = n;
	ALBEDO = c * seen;
	EMISSION = (lamplight(c, f.b, world, TIME) + shine) * seen;
	METALLIC = metal * seen;
	ROUGHNESS = rough;
	SPECULAR = spec * seen;
	IRRADIANCE = dome(up);
#ifdef FIGURE
	IRRADIANCE.rgb *= 1.25;   // Figuren heben sich vom Boden ab
	BACKLIGHT = id == SKIN ? c * vec3(0.10, 0.042, 0.028) * seen : vec3(0.0);
#endif
}
