shader_type canvas_item;
render_mode unshaded;
// Rolling wall of smoke with fire inside, advancing to the left. Everything is computed in world pixels
// ("origen" = world position of the rect's corner), so the billows stay put in the world while the
// front eats its way through them.
uniform sampler2D ruido_tex : repeat_enable, filter_linear;
uniform vec2 origen = vec2(0.0);
uniform vec2 tamano = vec2(1700.0, 1000.0);
uniform float frente = 0.0; // world x of the front
uniform float piso = 0.0; // world y of the ground at the front
uniform vec4 humo_oscuro : source_color = vec4(0.09, 0.07, 0.075, 1.0);
uniform vec4 humo_claro : source_color = vec4(0.40, 0.29, 0.26, 1.0);
uniform vec4 brasa : source_color = vec4(0.62, 0.12, 0.04, 1.0);
uniform vec4 llama : source_color = vec4(0.98, 0.42, 0.06, 1.0);
uniform vec4 nucleo : source_color = vec4(1.0, 0.86, 0.42, 1.0);

float n(vec2 p) {
	return texture(ruido_tex, p).r;
}

void fragment() {
	vec2 w = floor((origen + UV * tamano) / 2.0) * 2.0;
	float t = TIME;
	// Height above the ground; the base is ragged so the fire never ends in a ruled line.
	float alto = piso + (n(vec2(w.x / 120.0, 0.37)) - 0.4) * 34.0 - w.y;

	// Billows: big slow lumps plus smaller ones, all rising and rolling toward the player.
	float g = n(w / 900.0 + vec2(t * 0.05, t * 0.06));
	float m = n(w / 380.0 + vec2(t * 0.09, t * 0.13) + g * 0.25);
	float f = n(w / 150.0 + vec2(t * 0.12, t * 0.3));
	float d = w.x - frente;
	// The top leans forward, like a wave about to break.
	float e = d + (g - 0.5) * 300.0 + (m - 0.5) * 170.0 + (f - 0.5) * 45.0 + clamp(alto / 420.0, 0.0, 1.0) * 70.0;

	float humo = smoothstep(-75.0, 10.0, e);
	float luz = smoothstep(0.3, 0.75, m * 0.65 + f * 0.35);
	vec3 col = mix(humo_oscuro.rgb, humo_claro.rgb, floor(luz * 5.0) / 5.0);

	// Fire glowing through the gaps of the smoke, stronger low down and near the front.
	float hondo = 1.0 - smoothstep(60.0, 620.0, e);
	float bajo = 1.0 - smoothstep(40.0, 430.0, alto);
	float grieta = smoothstep(0.5, 0.72, 1.0 - m + (f - 0.5) * 0.35) * (0.25 + 0.75 * bajo) * (0.35 + 0.65 * hondo);
	col = mix(col, brasa.rgb, floor(grieta * 5.0) / 5.0 * 0.6);

	// Tongues of flame climbing from the ground.
	float lengua = n(vec2(w.x / 210.0 + g * 0.2, w.y / 520.0 + t * 0.55)) * 0.65
		+ n(vec2(w.x / 85.0, w.y / 230.0 + t * 0.95)) * 0.35;
	float altura = 130.0 + 260.0 * g;
	float fuego = lengua * 1.75 - 0.25 - max(alto, 0.0) / altura;
	fuego *= smoothstep(-55.0, 70.0, e + (lengua - 0.5) * 160.0) * mix(0.72, 1.0, hondo);
	float nivel = floor(clamp(fuego * 1.5, 0.0, 1.0) * 6.0) / 6.0;
	vec3 color_fuego = mix(brasa.rgb, llama.rgb, smoothstep(0.1, 0.5, nivel));
	color_fuego = mix(color_fuego, nucleo.rgb, smoothstep(0.55, 1.0, nivel));
	float hay = step(0.12, nivel);
	col = mix(col, color_fuego, hay * step(-6.0, alto));

	float a = max(humo, hay * step(-6.0, alto));
	COLOR = vec4(col, a);
}
