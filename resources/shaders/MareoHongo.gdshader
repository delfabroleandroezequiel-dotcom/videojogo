shader_type canvas_item;

// Trance mushroom: the whole screen cycles through hues in slow rainbow bands, wobbles a little and
// pulses its saturation. `fuerza` (0..1) fades it in and out from Player.Marear.
uniform sampler2D pantalla : hint_screen_texture, filter_nearest;
uniform float fuerza : hint_range(0.0, 1.0) = 0.0;
uniform float velocidad = 0.35;
uniform float bandas = 2.5;
uniform float ondulacion = 0.004;

vec3 rotar_tono(vec3 c, float angulo) {
	// Rotation around the grey axis (YIQ), keeps brightness.
	const mat3 a_yiq = mat3(vec3(0.299, 0.596, 0.211), vec3(0.587, -0.274, -0.523), vec3(0.114, -0.322, 0.312));
	const mat3 a_rgb = mat3(vec3(1.0, 1.0, 1.0), vec3(0.956, -0.272, -1.106), vec3(0.621, -0.647, 1.703));
	vec3 yiq = a_yiq * c;
	float s = sin(angulo), co = cos(angulo);
	yiq.yz = vec2(yiq.y * co - yiq.z * s, yiq.y * s + yiq.z * co);
	return a_rgb * yiq;
}

void fragment() {
	vec2 uv = SCREEN_UV;
	uv.x += sin(uv.y * 18.0 + TIME * 2.3) * ondulacion * fuerza;
	uv.y += cos(uv.x * 14.0 + TIME * 1.7) * ondulacion * fuerza;
	vec3 base = texture(pantalla, uv).rgb;
	float angulo = (TIME * velocidad + (uv.x + uv.y) * bandas * 0.5) * 6.2831;
	vec3 tono = rotar_tono(base, angulo);
	float gris = dot(tono, vec3(0.299, 0.587, 0.114));
	float pulso = 1.4 + 0.4 * sin(TIME * 3.1);
	tono = max(mix(vec3(gris), tono, pulso), 0.0);
	COLOR = vec4(mix(base, tono, fuerza), 1.0);
}
