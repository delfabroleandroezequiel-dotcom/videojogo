using Godot;

namespace Metroidvania.World;

// Punto de control de la carrera de vagoneta: hijo de CarreraVagoneta, puesto sobre la vía. Cuando la
// vagoneta lo pasa queda marcado; morir después reaparece acá, ya andando. Solo marca la x: la altura
// sale de la vía. Greybox: un farol en un poste.
[Tool]
public partial class PuntoControlVagoneta : Node2D
{
	private bool _alcanzado;

	public bool Alcanzado
	{
		get => _alcanzado;
		set { _alcanzado = value; QueueRedraw(); }
	}

	public override void _Ready() => QueueRedraw();

	public override void _Draw()
	{
		DrawRect(new Rect2(-3f, -150f, 6f, 150f), new Color(0.35f, 0.25f, 0.15f));
		DrawCircle(new Vector2(0f, -158f), 10f, _alcanzado ? new Color(1f, 0.8f, 0.3f) : new Color(0.35f, 0.35f, 0.4f));
	}
}
