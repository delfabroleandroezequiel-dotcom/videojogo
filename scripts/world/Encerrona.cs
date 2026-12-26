using System.Collections.Generic;
using Godot;
using Metroidvania.Save;

namespace Metroidvania.World;

// A locked-room fight in waves. The player steps into this Area2D: the gates slam shut, and every
// Node2D child that holds enemies is one wave, in tree order. The next wave comes in when the last
// enemy of the current one dies; after the last wave the gates open for good (saved by Id).
// Waves are authored by hand in the scene: drag enemies into a wave and place them where they
// should appear (up near the ceiling = they drop in).
public partial class Encerrona : Area2D
{
	// Gates to shut. They should have StartsOpen on.
	[Export] public NodePath[] Rejas = [];
	// Saved once beaten, so the room never locks again. Empty = every visit.
	[Export] public string Id = "";
	[Export] public float EsperaInicial = 0.9f;
	[Export] public float EsperaEntreOleadas = 1.1f;
	// Dust shows where each enemy will come in, this long before it does.
	[Export] public float Aviso = 1f;
	[Export] public float Aparicion = 0.3f;

	// A line the player says when a given wave comes in (0 = the first). Once per session, so
	// retrying the fight does not repeat it.
	[Export] public string FraseKey = "";
	[Export] public int FraseOleada;
	[Export] public float FraseEspera = 0.6f;

	private static readonly HashSet<string> FrasesDichas = [];
	private const float AlertaSegundos = 600f;

	private readonly List<Node2D> _oleadas = [];
	private readonly HashSet<Enemy> _vivos = [];
	private int _actual = -1;
	private bool _empezada;

	// Taken out before the children enter the tree, so the enemies' own _Ready runs when they appear.
	public override void _EnterTree()
	{
		if (_empezada || _oleadas.Count > 0)
			return;
		foreach (Node child in GetChildren())
		{
			if (child is not Node2D oleada || child is CollisionShape2D)
				continue;
			RemoveChild(oleada);
			_oleadas.Add(oleada);
		}
	}

	public override void _ExitTree()
	{
		foreach (Node2D oleada in _oleadas)
			if (IsInstanceValid(oleada) && oleada.GetParent() is null)
				oleada.QueueFree();
	}

	public override void _Ready()
	{
		if (!string.IsNullOrEmpty(Id) && SaveManager.Instance.IsGateOpened(Id))
			return;
		BodyEntered += OnBodyEntered;
	}

	private void OnBodyEntered(Node2D body)
	{
		if (_empezada || !body.IsInGroup("player"))
			return;
		_empezada = true;
		foreach (NodePath ruta in Rejas)
			GetNodeOrNull<Door>(ruta)?.Close();
		Esperar(EsperaInicial);
	}

	// A tween bound to this node: it dies with the room instead of firing after a scene change.
	private void Esperar(float segundos)
	{
		Tween espera = CreateTween();
		espera.TweenInterval(segundos);
		espera.TweenCallback(Callable.From(SiguienteOleada));
	}

	private void SiguienteOleada()
	{
		_actual++;
		if (_actual >= _oleadas.Count)
		{
			Terminar();
			return;
		}

		Node2D oleada = _oleadas[_actual];
		foreach (Node child in oleada.GetChildren())
			if (child is Enemy enemigo)
				AvisoAparicion.Crear(this, GlobalTransform * (oleada.Transform * enemigo.Position), Aviso);
		Tween aviso = CreateTween();
		aviso.TweenInterval(Aviso);
		aviso.TweenCallback(Callable.From(() => Soltar(oleada)));
	}

	private void Soltar(Node2D oleada)
	{
		AddChild(oleada);
		foreach (Node child in oleada.GetChildren())
		{
			// Already beaten in this save (no rest since): it removed itself.
			if (child is not Enemy enemigo || enemigo.IsQueuedForDeletion())
				continue;
			_vivos.Add(enemigo);
			enemigo.Stats.Died += () => Cayo(enemigo);
			enemigo.TreeExited += () => Cayo(enemigo);
			enemigo.Alert(AlertaSegundos);

			enemigo.Modulate = new Color(0f, 0f, 0f, 0f);
			enemigo.CreateTween().TweenProperty(enemigo, "modulate", Colors.White, Aparicion);
		}
		if (_vivos.Count == 0)
			Esperar(EsperaEntreOleadas);
		else if (_actual == FraseOleada && !string.IsNullOrEmpty(FraseKey) && FrasesDichas.Add(FraseKey))
		{
			Tween frase = CreateTween();
			frase.TweenInterval(FraseEspera);
			frase.TweenCallback(Callable.From(() =>
				(GetTree().GetFirstNodeInGroup("player") as Metroidvania.Player.Player)?.SayThought([FraseKey], ignoreCooldown: true)));
		}
	}

	private void Cayo(Enemy enemigo)
	{
		if (!_vivos.Remove(enemigo) || _vivos.Count > 0 || !IsInsideTree())
			return;
		Esperar(EsperaEntreOleadas);
	}

	private void Terminar()
	{
		if (!string.IsNullOrEmpty(Id))
			SaveManager.Instance.MarkGateOpened(Id);
		foreach (NodePath ruta in Rejas)
			GetNodeOrNull<Door>(ruta)?.Open();
	}
}
