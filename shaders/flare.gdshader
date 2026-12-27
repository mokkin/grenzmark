// Lichtsäule über einem Zeichen: unten hell, nach oben verlaufend, an den Rändern weich; darin steigen Schlieren auf. UV.x = einmal rundum, UV.y = Höhe.
shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, shadows_disabled, depth_draw_never;
uniform vec4 paint : source_color = vec4(1.0);
uniform float power = 1.0;

void fragment() {
	float face = abs(dot(normalize(NORMAL), normalize(VIEW)));
	float veil = 0.72 + 0.28 * sin(UV.x * 18.85 + 5.0 * sin(UV.y * 5.0 - TIME * 1.7)) * sin(UV.y * 21.0 - TIME * 4.2);
	float up = pow(1.0 - UV.y, 1.6) * smoothstep(0.0, 0.012, UV.y);
	ALBEDO = mix(paint.rgb, vec3(1.0), 0.35 * exp(-UV.y * 7.0)) * (pow(face, 1.7) * up * veil * power);
	ALPHA = 0.62;
}
