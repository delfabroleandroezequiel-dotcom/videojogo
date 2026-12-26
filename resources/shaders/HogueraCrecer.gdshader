shader_type canvas_item;

// The flame growing out of the logs when a hoguera is lit: everything above `alto` (0 = nothing,
// 1 = the whole frame) is cut, with a ragged edge. Works on a horizontal sheet: only UV.y counts.
uniform float alto : hint_range(0.0, 1.2) = 1.2;

void fragment() {
	float columna = floor(UV.x / TEXTURE_PIXEL_SIZE.x);
	float borde = sin(columna * 1.7) * 0.02 + sin(columna * 0.6 + TIME * 20.0) * 0.03;
	if (1.0 - UV.y > alto + borde)
		discard;
}
