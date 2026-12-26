using System.Collections.Generic;
using Godot;
using Metroidvania.Save;

namespace Metroidvania.World;

// A room that goes dark as the player walks in: its lights fade over the first steps, and what is left
// is Delfrad's own aura (Player.SmallAuraMaps) plus whatever wakes up next to him (HongosVivos). When it is fully
// dark he says one line, once per save. The dark never comes back up while he is in the room.
[GlobalClass]
public partial class OscuridadDeSala : Node2D
{
	[Export] public NodePath Ambiente = "../Oscuridad";
	[Export] public Color ColorOscuro = new(0.006f, 0.007f, 0.012f);
	// Everything under these nodes that is a PointLight2D is dimmed to Resto of its own energy.
	[Export] public Godot.Collections.Array<NodePath> Apagar = new();
	[Export(PropertyHint.Range, "0,1,0.01")] public float Resto = 0.03f;
	[Export] public NodePath Hongos = "../HongosVivos";
	[Export(PropertyHint.Range, "0,1,0.01")] public float RestoHongos = 0.05f;
	[Export] public NodePath Cristales = "../CristalesVivos";
	// Unlit decoration that has to fade with the room.
	[Export] public NodePath Telaranas = "../Telaranas";
	[Export(PropertyHint.Range, "0,1,0.01")] public float RestoTelaranas = 0.65f;
	[Export] public NodePath RayoDelCielo = "../LuzDelCielo1";
	[Export(PropertyHint.Range, "0,1,0.01")] public float RestoRayo = 0f;

	[ExportGroup("Entrada")]
	// Steps (px from the way in) at which the dark starts and is complete.
	[Export] public float Desde = 20f;
	[Export] public float Hasta = 130f;
	[Export] public string Frase = "PENSAR_OSCURIDAD";

	// Layers further back than this get no light in the dark: the backdrop goes black.
	[Export] public int FondoSinLuz = -4;

	private readonly List<(PointLight2D Luz, float Energia)> _luces = new();
	private readonly List<PointLight2D> _todas = new();
	private CanvasModulate _ambiente;
	private Color _colorOriginal;
	private HongosVivos _hongos;
	private CristalesVivos _cristales;
	private CanvasItem _telaranas;
	private LuzDelCielo _rayo;
	private float _rayoIntensidad;
	private float _rayoPiso;
	private Player.Player _jugador;
	private Vector2 _entrada;
	private float _oscuro;
	private float _meta;
	private bool _dicha;

	public override void _Ready()
	{
		_ambiente = GetNodeOrNull<CanvasModulate>(Ambiente);
		_colorOriginal = _ambiente?.Color ?? Colors.White;
		_hongos = GetNodeOrNull<HongosVivos>(Hongos);
		_cristales = GetNodeOrNull<CristalesVivos>(Cristales);
		_telaranas = GetNodeOrNull<CanvasItem>(Telaranas);
		_rayo = GetNodeOrNull<LuzDelCielo>(RayoDelCielo);
		_rayoIntensidad = _rayo?.Intensidad ?? 0f;
		_rayoPiso = _rayo?.LuzPiso ?? 0f;
		foreach (NodePath ruta in Apagar)
			if (GetNodeOrNull(ruta) is { } nodo)
				Juntar(nodo);

		_dicha = SaveManager.Instance.IsCutscenePlayed(Frase);
	}

	private void Juntar(Node nodo, bool propia = true)
	{
		// HongosVivos and CristalesVivos drive their own lights every frame: those are dimmed through them.
		string nombre = nodo.Name.ToString();
		if ((_hongos is not null && nombre.StartsWith(_hongos.Prefijo)) || (_cristales is not null && nombre.StartsWith(_cristales.Prefijo)))
			propia = false;
		if (nodo is PointLight2D luz)
		{
			_todas.Add(luz);
			if (propia)
				_luces.Add((luz, luz.Energy));
		}
		foreach (Node hijo in nodo.GetChildren())
			Juntar(hijo, propia);
	}

	public override void _PhysicsProcess(double delta)
	{
		if (!IsInstanceValid(_jugador))
		{
			_jugador = GetTree().GetFirstNodeInGroup("player") as Player.Player;
			if (_jugador is null)
				return;
			_entrada = _jugador.GlobalPosition;
		}

		if (_oscuro < 1f)
		{
			_meta = Mathf.Max(_meta, Mathf.SmoothStep(Desde, Hasta, _jugador.GlobalPosition.DistanceTo(_entrada)));
			float antes = _oscuro;
			_oscuro = Mathf.MoveToward(_oscuro, _meta, (float)delta * 1.1f);
			if (_oscuro != antes)
				Aplicar();
			return;
		}

		if (_dicha || !_jugador.IsOnFloor() || Shared.Sfx.IsVoicePlaying)
			return;
		_dicha = true;
		SaveManager.Instance.MarkCutscenePlayed(Frase);
		_jugador.SayThought(new[] { Frase }, ignoreCooldown: true);
	}

	private void Aplicar()
	{
		if (_ambiente is not null)
			_ambiente.Color = _colorOriginal.Lerp(ColorOscuro, _oscuro);
		foreach ((PointLight2D luz, float energia) in _luces)
			if (IsInstanceValid(luz))
				luz.Energy = energia * Mathf.Lerp(1f, Resto, _oscuro);
		if (_oscuro > 0.5f)
			foreach (PointLight2D luz in _todas)
				if (IsInstanceValid(luz))
					luz.RangeZMin = FondoSinLuz;
		if (_hongos is not null)
			_hongos.Dormidos = Mathf.Lerp(1f, RestoHongos, _oscuro);
		if (_cristales is not null)
			_cristales.Dormidos = Mathf.Lerp(1f, Resto, _oscuro);
		if (_telaranas is not null)
			_telaranas.Modulate = new Color(1f, 1f, 1f, Mathf.Lerp(1f, RestoTelaranas, _oscuro));
		if (_rayo is not null)
		{
			_rayo.Intensidad = _rayoIntensidad * Mathf.Lerp(1f, RestoRayo, _oscuro);
			_rayo.LuzPiso = _rayoPiso * Mathf.Lerp(1f, RestoRayo, _oscuro);
		}
	}
}
