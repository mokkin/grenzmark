// Rand eines bewachten Gebiets: wandernde Striche, nach innen ein weicher Schein. UV.x = Strich entlang des Randes, UV.y = Abstand vom Rand nach innen in Feldern.
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, depth_draw_never;
uniform vec4 paint : source_color = vec4(1.0);

void fragment() {
	float u = fract(UV.x - TIME * 0.22), wu = clamp(fwidth(UV.x) * 1.3, 0.01, 0.4), wv = max(fwidth(UV.y), 0.004);
	float dash = smoothstep(0.0, wu, u) * (1.0 - smoothstep(0.64, 0.64 + wu, u));
	float line = smoothstep(0.02, 0.02 + wv, UV.y) * (1.0 - smoothstep(0.17, 0.17 + wv, UV.y));
	float shine = smoothstep(0.0, 0.03, UV.y) * exp(-UV.y * 2.6) * (1.0 - smoothstep(0.9, 1.3, UV.y));
	ALBEDO = mix(paint.rgb, vec3(1.0), 0.25 * line);
	ALPHA = paint.a * max(line * mix(0.28, 1.0, dash), shine * 0.34);
}
