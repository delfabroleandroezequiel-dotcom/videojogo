using Godot;

namespace Metroidvania.World;

// Punto de control de la carrera de vagoneta: hijo de CarreraVagoneta, puesto sobre la vía. Cuando la
// vagoneta lo pasa queda marcado; morir después reaparece acá, ya andando. Solo marca la x: la altura
// sale de la vía. Es un puntal con un farol apagado que se enciende al pasar (arte del kit de la mina).
[Tool]
public partial class PuntoControlVagoneta : Node2D
{
	private const string Kit = "res://assets/sprites/deco/MinaKit/";
	private static readonly Vector2 Farol = new(16f, -128f);

	private bool _alcanzado;
	private Texture2D _puntal, _farolPrendido;
	private PointLight2D _luz;

	public bool Alcanzado
	{
		get => _alcanzado;
		set
		{
			_alcanzado = value;
			Actualizar();
		}
	}

	public override void _Ready()
	{
		_puntal = GD.Load<Texture2D>(Kit + "PuntalMadera.png");
		_farolPrendido = GD.Load<Texture2D>(Kit + "FarolPared.png");
		ZIndex = -3; // detrás de la vía y la vagoneta, delante de los marcos del fondo
		if (!Engine.IsEditorHint())
		{
			_luz = new PointLight2D
			{
				Texture = GD.Load<Texture2D>("res://resources/lighting/PointLightGradient.tres"),
				Color = new Color(1f, 0.75f, 0.4f), TextureScale = 3f, Position = Farol,
			};
			AddChild(_luz);
		}
		Actualizar();
	}

	private void Actualizar()
	{
		if (_luz != null)
			_luz.Energy = _alcanzado ? 1.5f : 0.35f; // apagado igual se adivina en lo oscuro
		QueueRedraw();
	}

	public override void _Draw()
	{
		if (_puntal == null)
			return;
		DrawTextureRect(_puntal, new Rect2(-22f, -176f, 44f, 176f), false);
		Vector2 t = _farolPrendido.GetSize() * 1.25f;
		DrawTextureRect(_farolPrendido, new Rect2(Farol - t / 2f, t), false, _alcanzado ? Colors.White : new Color(0.28f, 0.3f, 0.38f));
	}
}
