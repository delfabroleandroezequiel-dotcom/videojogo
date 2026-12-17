using Godot;

namespace Metroidvania.World;

// Black screen that clears as the player drops: fully black above YNegro, clear below YClaro,
// in between it follows the player's height. For pits that hide an art change on the way down
// (InteriorCueva7's old cave art → AntesalaArana's mine art). Never comes back once cleared,
// so climbing or jumping in the gallery doesn't flicker it.
public partial class FundidoPorAltura : Node
{
	[Export] public float YNegro = -800f;
	[Export] public float YClaro = -200f;
	[Export] public Color ColorFondo = Colors.Black;

	private ColorRect _velo;
	private Node2D _jugador;
	private float _minAlfa = 1f;

	public override void _Ready()
	{
		var capa = new CanvasLayer { Layer = 50 };
		AddChild(capa);
		_velo = new ColorRect { Color = ColorFondo, MouseFilter = Control.MouseFilterEnum.Ignore };
		_velo.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		capa.AddChild(_velo);
	}

	public override void _Process(double delta)
	{
		_jugador ??= GetTree().GetFirstNodeInGroup("player") as Node2D;
		if (_jugador is null || !IsInstanceValid(_jugador))
			return;
		float t = Mathf.Clamp((_jugador.GlobalPosition.Y - YNegro) / (YClaro - YNegro), 0f, 1f);
		_minAlfa = Mathf.Min(_minAlfa, 1f - t * t);
		_velo.Color = new Color(ColorFondo, _minAlfa);
		if (_minAlfa <= 0f)
			SetProcess(false);
	}
}
