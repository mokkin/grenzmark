shader_type spatial;
render_mode diffuse_lambert, specular_schlick_ggx;
#include "common.gdshaderinc"
varying vec3 world;
varying flat int id;
varying float foot;
uniform float decor = 0.0;   // 1 = Zierrat, verschwindet auf bebautem Boden

void vertex() {
	id = int(COLOR.a * 255.0 / 8.0 + 0.5);
	foot = VERTEX.y;
	vec3 base = MODEL_MATRIX[3].xyz;
	if (decor > 0.0) VERTEX *= 1.0 - smoothstep(0.1, 0.45, fog_at(base).g);
	if (id == FLAG) {
		float k = UV.x;
		VERTEX.z += sin(TIME * 5.0 - k * 6.0 + base.x * 1.7 + UV.y) * 0.075 * k;
		VERTEX.y += sin(TIME * 3.1 - k * 4.0 + base.z) * 0.03 * k;
	}
	world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

#include "surface.gdshaderinc"
