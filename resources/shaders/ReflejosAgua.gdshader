shader_type canvas_item;
render_mode unshaded, blend_add;
// Light bounced off water. It multiplies what is already on screen, so it dances on rock, grass and
// characters instead of hanging in the empty air like an overlay.
uniform sampler2D pantalla : hint_screen_texture, filter_nearest;
uniform vec4 tinte : source_color = vec4(0.55, 0.95, 0.9, 1.0);
uniform float intensidad = 1.0;
uniform vec2 tamano = vec2(400.0, 300.0);
uniform float velocidad = 1.0;

float azar(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float ruido(vec2 p) {
	vec2 i = floor(p);
	vec2 f = smoothstep(0.0, 1.0, fract(p));
	return mix(mix(azar(i), azar(i + vec2(1, 0)), f.x), mix(azar(i + vec2(0, 1)), azar(i + vec2(1, 1)), f.x), f.y);
}
float venas(vec2 p) { return pow(1.0 - abs(2.0 * ruido(p) - 1.0), 5.0); }

void fragment() {
	vec2 px = (floor(UV * tamano / 2.0) + 0.5) * 2.0;
	float t = TIME * velocidad;
	vec2 p = px / vec2(46.0, 26.0);
	p += 0.6 * vec2(ruido(p * 0.7 + t * 0.25), ruido(p * 0.7 - t * 0.2 + 9.0));
	float luz = venas(p + vec2(t * 0.22, t * 0.1)) * 0.6 + venas(p * 1.4 + vec2(-t * 0.18, t * 0.16) + 5.0) * 0.6;
	// Strongest next to the water, gone at the top and at the sides.
	float altura = pow(px.y / tamano.y, 1.3);
	float lados = smoothstep(0.0, 0.08, UV.x) * smoothstep(1.0, 0.92, UV.x);
	vec3 fondo = texture(pantalla, SCREEN_UV).rgb;
	COLOR = vec4(tinte.rgb * (fondo * 5.0 + 0.006) * luz * altura * lados * intensidad, 1.0);
}
