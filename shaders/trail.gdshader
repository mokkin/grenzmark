// Weg vom Gebäude zum Sammelpunkt: Pfeilspitzen laufen zum Ziel. UV.x = Strecke in Feldern, UV.y quer, UV2.x = Rest bis zum Ziel.
shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, depth_draw_never;
uniform vec4 paint : source_color = vec4(1.0);

void fragment() {
	float side = abs(UV.y * 2.0 - 1.0);
	float u = (UV.x - TIME * 0.8) * 1.45 + side * 0.34;
	float soft = clamp(fwidth(u) * 1.2, 0.02, 0.5), s = fract(u);
	float mark = smoothstep(0.0, soft, s) * (1.0 - smoothstep(0.46, 0.46 + soft, s));
	float ends = smoothstep(0.0, 0.7, UV.x) * smoothstep(0.35, 1.0, UV2.x);
	float rim = 1.0 - smoothstep(0.80, 1.0, side);
	ALBEDO = mix(paint.rgb * 0.45, paint.rgb, smoothstep(0.95, 0.55, side));
	ALPHA = paint.a * mark * ends * rim;
}
