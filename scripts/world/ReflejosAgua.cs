using Godot;

namespace Metroidvania.World;

// Ripples of light thrown by water or acid onto whatever is above it. Place the node on the left end
// of the water SURFACE; it covers Ancho to the right and Alto upwards. Decoration only.
[Tool]
[GlobalClass]
public partial class ReflejosAgua : Node2D
{
	private float _ancho = 400f;
	private float _alto = 260f;
	private float _intensidad = 1f;
	private float _velocidad = 1f;
	private Color _tinte = new(0.55f, 0.95f, 0.9f);

	[Export] public float Ancho { get => _ancho; set { _ancho = value; Actualizar(); } }
	[Export] public float Alto { get => _alto; set { _alto = value; Actualizar(); } }
	[Export(PropertyHint.Range, "0,3,0.05")] public float Intensidad { get => _intensidad; set { _intensidad = value; Actualizar(); } }
	[Export(PropertyHint.Range, "0,3,0.05")] public float Velocidad { get => _velocidad; set { _velocidad = value; Actualizar(); } }
	[Export] public Color Tinte { get => _tinte; set { _tinte = value; Actualizar(); } }

	public override void _Ready() => Actualizar();

	private void Actualizar()
	{
		if (!IsNodeReady())
			return;
		var luz = GetNode<ColorRect>("Luz");
		luz.Size = new Vector2(_ancho, _alto);
		luz.Position = new Vector2(0f, -_alto);
		var material = (ShaderMaterial)luz.Material;
		material.SetShaderParameter("tamano", luz.Size);
		material.SetShaderParameter("intensidad", _intensidad);
		material.SetShaderParameter("velocidad", _velocidad);
		material.SetShaderParameter("tinte", _tinte);
	}
}
