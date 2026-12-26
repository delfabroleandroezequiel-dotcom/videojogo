shader_type canvas_item;

// A glint that sweeps across the crystal faces. Only the green facets answer: the rock base keeps
// still. Driven from CristalesVivos.cs (paso: 0 = not started, 1 = gone past the far corner).
uniform float paso = 0.0;
uniform float fuerza = 1.0;
uniform float ancho = 0.16;
uniform float latido = 0.0; // slow inner glow, 0..1

void fragment() {
	vec4 c = COLOR;
	vec3 t = texture(TEXTURE, UV).rgb; // linear here (hdr_2d)
	// Crystal = almost no red (dark facets) or far more green than red (lit ones); moss is neither.
	float cristal = max(smoothstep(3.5, 5.0, t.g / max(t.r, 0.002)) * smoothstep(0.05, 0.08, t.g - t.r), smoothstep(0.28, 0.36, t.g - t.r));
	// Whole texture pixels, so the band has the same stair-step as the art.
	vec2 p = (floor(UV / TEXTURE_PIXEL_SIZE) + 0.5) * TEXTURE_PIXEL_SIZE;
	float eje = (p.x + (1.0 - p.y) * 0.45) / 1.45;
	float centro = mix(-ancho, 1.0 + ancho, paso);
	float franja = floor(max(0.0, 1.0 - abs(eje - centro) / ancho) * 3.0 + 0.5) / 3.0;
	c.rgb *= 1.0 + cristal * latido * 0.35;
	// Towards white: the green channel is already near its top, so adding more green shows nothing.
	c.rgb += cristal * franja * fuerza * vec3(0.30, 0.24, 0.24) * (0.15 + t.g) * c.a;
	COLOR = c;
}
