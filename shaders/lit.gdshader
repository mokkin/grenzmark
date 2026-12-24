// Eckfarben mit weicher Beleuchtung; der Kriegsnebel wird über die Weltposition eingerechnet.
shader_type spatial;
render_mode diffuse_lambert, specular_disabled;

uniform sampler2D fog_map : filter_linear, repeat_disable;
uniform float fog_scale = 0.0;      // 0 = ohne Kriegsnebel
uniform vec3 tint = vec3(1.0);
varying vec3 world;

void vertex() {
	world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	float seen = 1.0;
	if (fog_scale > 0.0) {
		seen = texture(fog_map, vec2(world.x, -world.z) * fog_scale).r;
	}
	ALBEDO = COLOR.rgb * tint * seen * seen;
	ROUGHNESS = 1.0;
	SPECULAR = 0.0;
}
