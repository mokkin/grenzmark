shader_type spatial;
render_mode diffuse_lambert, specular_schlick_ggx;
#include "common.gdshaderinc"
varying vec3 world;
varying flat int id;
varying float foot;
// Lage in der Faltenkarte: ganzer Teil von x = Stofflage, 0 = keine
varying vec2 crease;
#define FOLDS
#define FIGURE
// Knochenlagen: je Figur eine Zeile, je Knochen drei Bildpunkte (Zeilen einer 3x4-Matrix)
uniform sampler2D bones : filter_nearest, repeat_disable;

void vertex() {
	crease = CUSTOM0.xy;
	id = int(COLOR.a * 255.0 / 4.0 + 0.25);
	vec3 base = MODEL_MATRIX[3].xyz;
	if (id == FLAG) VERTEX.x += (sin(TIME * 6.0 - UV.x * 6.5 + base.x * 1.7 + UV.y) * 0.05 + sin(TIME * 3.7 - UV.x * 4.0 + base.z) * 0.02) * UV.x;
	// Stoffe in Spielerfarbe tragen im Netz nur ihre Helligkeit
	if ((int(COLOR.a * 255.0 + 0.5) & 3) == 1) COLOR.rgb = min(COLOR.rgb / 0.75 * INSTANCE_CUSTOM.yzw, vec3(1.0));
	int row = int(INSTANCE_CUSTOM.x + 0.5), both = int(UV2.x + 0.5), a = (both & 63) * 3, b = (both >> 6) * 3;
	float w = UV2.y;
	vec4 x = mix(texelFetch(bones, ivec2(a, row), 0), texelFetch(bones, ivec2(b, row), 0), w);
	vec4 y = mix(texelFetch(bones, ivec2(a + 1, row), 0), texelFetch(bones, ivec2(b + 1, row), 0), w);
	vec4 z = mix(texelFetch(bones, ivec2(a + 2, row), 0), texelFetch(bones, ivec2(b + 2, row), 0), w);
	vec4 p = vec4(VERTEX, 1.0);
	VERTEX = vec3(dot(x, p), dot(y, p), dot(z, p));
	NORMAL = normalize(vec3(dot(x.xyz, NORMAL), dot(y.xyz, NORMAL), dot(z.xyz, NORMAL)) + vec3(0.0, 1e-6, 0.0));
	TANGENT = normalize(vec3(dot(x.xyz, TANGENT), dot(y.xyz, TANGENT), dot(z.xyz, TANGENT)) + vec3(1e-6, 0.0, 0.0));
	BINORMAL = normalize(vec3(dot(x.xyz, BINORMAL), dot(y.xyz, BINORMAL), dot(z.xyz, BINORMAL)) + vec3(0.0, 0.0, 1e-6));
	foot = VERTEX.y;
	world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

#include "surface.gdshaderinc"
