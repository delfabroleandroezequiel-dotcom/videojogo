shader_type canvas_item;
render_mode unshaded, blend_add;
// Soft daylight falling through a crack: uneven strands that drift and breathe slowly, frayed at the
// sides and fading out before the floor. Drawn in chunky pixels to sit with the pixel art.
uniform vec4 tinte : source_color = vec4(0.72, 0.95, 0.78, 1.0);
uniform float intensidad = 0.2;
uniform float inclinacion = 60.0; // px the foot is shifted sideways
uniform vec2 tamano = vec2(200.0, 400.0);
uniform float semilla = 0.0;

float azar(float n) { return fract(sin(n * 91.345 + semilla * 17.13) * 47453.5453); }
float ruido(float x) {
	float i = floor(x);
	return mix(azar(i), azar(i + 1.0), smoothstep(0.0, 1.0, fract(x)));
}

void vertex() {
	VERTEX.x += inclinacion * UV.y;
}

void fragment() {
	vec2 uv = (floor(UV * tamano / 2.0) + 0.5) * 2.0 / tamano;
	// It opens as it falls: narrow at the crack, full width at the foot.
	float ancho = mix(0.45, 1.0, uv.y);
	float x = (uv.x - 0.5) / ancho;
	float hebras = ruido(x * 7.0 + TIME * 0.05) * 0.6 + ruido(x * 17.0 - TIME * 0.08 + 40.0) * 0.4;
	hebras = smoothstep(0.25, 0.85, hebras);
	float borde = 0.5 - 0.16 * ruido(uv.y * 5.0 + x * 2.0);
	float lados = 1.0 - smoothstep(borde * 0.35, borde, abs(x));
	float caida = smoothstep(0.0, 0.05, uv.y) * pow(1.0 - uv.y, 0.9);
	float respira = 0.85 + 0.15 * sin(TIME * 0.35 + semilla);
	COLOR = vec4(tinte.rgb, lados * caida * (0.3 + 0.7 * hebras) * respira * intensidad);
}
