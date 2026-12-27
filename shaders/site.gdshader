// Gebäude im Bau: gezeichnet wird nur, was schon steht. Sonst wie lit.gdshader.
shader_type spatial;
render_mode diffuse_lambert, specular_schlick_ggx, cull_disabled;
#define SITE
#include "common.gdshaderinc"
varying vec3 world;
varying flat int id;
varying float foot;
uniform float reach = 1000.0;   // so hoch ist gemauert (Welthöhe)
uniform float massive = 0.0;    // 1 = durch und durch gemauert, 0 = Haus mit Innenraum

void vertex() {
	id = int(COLOR.a * 255.0 / 4.0 + 0.25);
	foot = VERTEX.y;
	if (id == FLAG) flutter(VERTEX, NORMAL, TANGENT, BINORMAL, UV, MODEL_MATRIX, 0.0);
	world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}
// Mauern wachsen Schicht um Schicht, Pfosten und Balken stehen voraus, Dächer werden von der Traufe her gedeckt
float built_to(vec3 w, int m) {
	vec2 cell = floor(w.xz * 4.2 + 0.07);
	float h = fract(sin(dot(cell, vec2(12.99, 78.23))) * 43758.55);
	if (m == PLANKS || m == TIMBER) return reach + 0.32 + 0.08 * h;
	float course = m == MASONRY || m == ROCK || m == HEWN ? 0.13 : 0.08;
	return floor((reach + 0.17 * h) / course) * course;
}

#include "surface.gdshaderinc"
