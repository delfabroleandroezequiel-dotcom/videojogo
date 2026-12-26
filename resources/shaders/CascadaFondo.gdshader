// Cascada lejana, para el fondo: hilos de agua irregulares que caen lento, con bruma en el pie.
// Es unshaded: las salas de cueva tienen un CanvasModulate casi negro y con luz normal no se veria.
// El brillo sale entonces solo de los colores y de "opacidad". La usa CascadaFondo.cs.
shader_type canvas_item;
render_mode unshaded;

uniform vec2 tamano = vec2(240.0, 600.0); // px del rectangulo entero
uniform float ancho_agua = 90.0;          // px del chorro, centrado en el rectangulo
uniform float alto_bruma = 110.0;
uniform vec4 color_agua : source_color = vec4(0.30, 0.46, 0.40, 1.0);
uniform vec4 color_brillo : source_color = vec4(0.62, 0.80, 0.70, 1.0);
uniform float opacidad = 0.6;
uniform float bruma = 0.5;
uniform float velocidad = 90.0;           // px por segundo
uniform float pixel = 2.0;
uniform float semilla = 0.0;

float azar(vec2 p) {
	vec3 q = fract(vec3(p.xyx) * 0.1031);
	q += dot(q, q.yzx + 33.33);
	return fract((q.x + q.y) * q.z);
}

float ruido(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(azar(i), azar(i + vec2(1.0, 0.0)), f.x),
			mix(azar(i + vec2(0.0, 1.0)), azar(i + vec2(1.0, 1.0)), f.x), f.y);
}

void fragment() {
	vec2 p = (floor(UV * tamano / pixel) + 0.5) * pixel;
	float x = p.x - tamano.x * 0.5;
	float s = semilla * 17.3;
	float pie = tamano.y - alto_bruma * 0.35;

	// Contorno: el chorro se abre un poco al caer y cada borde serpentea por su lado.
	float medio = ancho_agua * 0.5 * mix(0.72, 1.0, p.y / tamano.y);
	float izq = -medio + (ruido(vec2(p.y * 0.012, s)) - 0.5) * ancho_agua * 0.35;
	float der = medio + (ruido(vec2(p.y * 0.012, s + 40.0)) - 0.5) * ancho_agua * 0.35;
	float borde = min(x - izq, der - x);
	float cuerpo = smoothstep(0.0, ancho_agua * 0.16, borde);

	// Hilos: cada columna cae a su velocidad, con el dibujo muy estirado hacia abajo.
	float t = TIME * velocidad;
	float hilo_ancho = ruido(vec2(x * 0.09 + s, (p.y - t) * 0.006));
	float hilo_fino = ruido(vec2(x * 0.33 + s, (p.y - t * 1.35) * 0.014));
	float agua = hilo_ancho * 0.6 + hilo_fino * 0.4;
	float a_agua = cuerpo * smoothstep(0.24, 0.62, agua);
	float destello = cuerpo * smoothstep(0.62, 0.78, agua);
	a_agua *= 1.0 - smoothstep(pie - alto_bruma * 0.7, pie, p.y);

	// Bruma del pie: sube despacio y se deshace hacia los costados.
	vec2 c = vec2(x / (tamano.x * 0.5), (p.y - (tamano.y - alto_bruma * 0.5)) / (alto_bruma * 0.5));
	float mancha = 1.0 - smoothstep(0.1, 1.0, length(c));
	float nube = ruido(vec2(x * 0.022 + s, (p.y + TIME * 9.0) * 0.03)) * 0.6
			+ ruido(vec2(x * 0.05 - TIME * 0.12, (p.y + TIME * 14.0) * 0.06 + s)) * 0.4;
	float a_bruma = mancha * smoothstep(0.2, 0.75, nube) * bruma;

	vec3 rgb = mix(color_agua.rgb, color_brillo.rgb, destello * 0.7);
	float a = a_agua * (0.55 + 0.45 * destello);
	float total = a + a_bruma * (1.0 - a);
	rgb = mix(color_agua.rgb, rgb, total > 0.0 ? a / total : 0.0);
	// arriba nace de a poco, por si el techo no la tapa
	total *= smoothstep(0.0, 40.0, p.y);
	COLOR = vec4(rgb, total * opacidad);
}
