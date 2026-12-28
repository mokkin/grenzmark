shader_type spatial;
render_mode diffuse_lambert, specular_schlick_ggx;
#include "common.gdshaderinc"
varying vec3 world;
varying flat int id;
varying float foot;
// Lage in der Faltenkarte: ganzer Teil von x = Stofflage, 0 = keine
varying vec2 crease;
#define FOLDS
#define GLASS
#define ORE
uniform float calm = 0.0;    // 1 = Symbolbild, Fahnen stehen fest
uniform float decor = 0.0;   // 1 = Zierrat, verschwindet auf bebautem Boden

void vertex() {
	crease = CUSTOM0.xy;
	id = int(COLOR.a * 255.0 / 4.0 + 0.25);
	foot = VERTEX.y;
	vec3 base = MODEL_MATRIX[3].xyz;
	if (decor > 0.0) VERTEX *= 1.0 - smoothstep(0.1, 0.45, fog_at(base).g);
	if (id == FLAG) flutter(VERTEX, NORMAL, TANGENT, BINORMAL, UV, MODEL_MATRIX, calm);
	world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

#include "surface.gdshaderinc"
