shader_type canvas_item;
render_mode unshaded;

// Leaves only the saturated reds of a creature's own frame (eyes, markings) and ignores the room's
// light, so they are the one thing seen of it in the dark.
uniform float fuerza = 1.25;

void fragment() {
	vec4 c = texture(TEXTURE, UV);
	float rojo = step(0.42, c.r) * step(2.0 * max(c.g, c.b), c.r);
	COLOR = vec4(c.rgb * fuerza, c.a * rojo) * COLOR;
}
