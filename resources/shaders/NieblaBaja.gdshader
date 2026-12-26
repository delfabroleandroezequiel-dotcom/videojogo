shader_type canvas_item;
render_mode unshaded;
// Thin mist lying on the ground. "alturas" holds the floor height per column (r) and how much mist it gets (g), so it follows slopes;
// "huecos" are the openings left by whoever runs through it (x, y, radius, strength).
uniform sampler2D ruido_tex : repeat_enable, filter_linear;
uniform sampler2D alturas : filter_linear, repeat_disable;
uniform vec4 tinte : source_color = vec4(0.42, 0.55, 0.48, 1.0);
uniform float densidad = 0.35;
uniform float espesor = 46.0;
uniform vec2 tamano = vec2(400.0, 200.0);
uniform vec4 huecos[12];

void fragment() {
	vec2 px = (floor(UV * tamano / 2.0) + 0.5) * 2.0;
	vec2 suelo = texture(alturas, vec2(px.x / tamano.x, 0.5)).rg;
	float piso = suelo.r;
	vec2 q = px / 420.0;
	float a = texture(ruido_tex, q * vec2(1.0, 2.2) + vec2(TIME * 0.012, 0.0)).r;
	float b = texture(ruido_tex, q * vec2(1.9, 3.6) - vec2(TIME * 0.02, 0.1)).r;
	float n = a * 0.6 + b * 0.4;
	float h = (piso + 4.0 - px.y) / (espesor * (0.55 + 0.9 * n));
	float capa = smoothstep(0.0, 0.14, h) * suelo.g * (1.0 - smoothstep(0.15, 1.0, h));
	float abierto = 0.0;
	for (int i = 0; i < 12; i++) {
		float d = distance(px, huecos[i].xy) / max(huecos[i].z, 1.0);
		d += (b - 0.5) * 0.7; // ragged edge, never a clean circle
		abierto = max(abierto, huecos[i].w * (1.0 - smoothstep(0.45, 1.0, d)));
	}
	float lados = smoothstep(0.0, 60.0, px.x) * smoothstep(0.0, 60.0, tamano.x - px.x);
	float existe = step(piso, tamano.y - 1.0);
	COLOR = vec4(tinte.rgb, capa * smoothstep(0.2, 0.65, n) * (1.0 - abierto) * lados * existe * densidad);
}
