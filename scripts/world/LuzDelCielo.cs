using Godot;

namespace Metroidvania.World;

// Daylight slipping in through a crack in the ceiling: subtle strands, a little floating dust and a
// soft light where it lands. Place the node ON the ceiling; it falls Largo pixels, leaning Inclinacion.
// It only decorates: no collision, and it sits behind the characters.
[Tool]
[GlobalClass]
public partial class LuzDelCielo : Node2D
{
	private float _largo = 400f;
	private float _ancho = 190f;
	private float _inclinacion = 70f;
	private float _intensidad = 0.14f;
	private float _luzPiso = 0.6f;
	private Color _tinte = new(0.72f, 0.95f, 0.78f);

	[Export] public float Largo { get => _largo; set { _largo = value; Actualizar(); } }
	[Export] public float Ancho { get => _ancho; set { _ancho = value; Actualizar(); } }
	// Sideways shift of the foot, in pixels (negative = leans left).
	[Export] public float Inclinacion { get => _inclinacion; set { _inclinacion = value; Actualizar(); } }
	[Export(PropertyHint.Range, "0,1,0.01")] public float Intensidad { get => _intensidad; set { _intensidad = value; Actualizar(); } }
	// Energy of the light on the floor: this is what makes the ground readable. 0 = only the beam.
	[Export(PropertyHint.Range, "0,2,0.05")] public float LuzPiso { get => _luzPiso; set { _luzPiso = value; Actualizar(); } }
	[Export] public Color Tinte { get => _tinte; set { _tinte = value; Actualizar(); } }

	public override void _Ready() => Actualizar();

	private void Actualizar()
	{
		if (!IsNodeReady())
			return;
		var haz = GetNode<ColorRect>("Haz");
		haz.Size = new Vector2(_ancho, _largo);
		haz.Position = new Vector2(-_ancho * 0.5f, 0f);
		var material = (ShaderMaterial)haz.Material;
		material.SetShaderParameter("tinte", _tinte);
		material.SetShaderParameter("intensidad", _intensidad);
		material.SetShaderParameter("inclinacion", _inclinacion);
		material.SetShaderParameter("tamano", new Vector2(_ancho, _largo));
		material.SetShaderParameter("semilla", Mathf.PosMod(GlobalPosition.X * 0.013f, 10f));

		var luz = GetNode<PointLight2D>("LuzPiso");
		luz.Position = new Vector2(_inclinacion * 0.9f, _largo * 0.88f);
		luz.Energy = _luzPiso;
		luz.Color = _tinte;
		luz.TextureScale = _ancho / 70f;

		var polvo = GetNode<CpuParticles2D>("Polvo");
		polvo.Position = new Vector2(_inclinacion * 0.5f, _largo * 0.5f);
		polvo.EmissionRectExtents = new Vector2(_ancho * 0.35f, _largo * 0.4f);
		polvo.Color = _tinte with { A = Mathf.Min(1f, _intensidad * 2.2f) };
	}
}
