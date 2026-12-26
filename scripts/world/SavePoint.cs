using Godot;
using Metroidvania.Save;
using Metroidvania.UI;

namespace Metroidvania.World;

public partial class SavePoint : Area2D
{
	[Export] public Vector2 RespawnOffset = new(-54, 0);

	private string _persistenceId;
	private bool _isLit;
	private bool _playerInRange;
	private Node2D _unlitVisual;
	private Node2D _litVisual;
	private Label _interactPrompt;

	public override void _Ready()
	{
		_persistenceId = GetPath().ToString();
		_unlitVisual = GetNode<Node2D>("UnlitVisual");
		_litVisual = GetNode<Node2D>("LitVisual");
		_interactPrompt = GetNode<Label>("InteractPrompt");
		_interactPrompt.Visible = false;

		// Sigue ardiendo mientras la pantalla de descanso funde con el juego en pausa.
		_litVisual.ProcessMode = ProcessModeEnum.Always;

		_isLit = SaveManager.Instance.IsSavePointLit(_persistenceId);
		UpdateVisual();

		BodyEntered += OnBodyEntered;
		BodyExited += OnBodyExited;
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (!_playerInRange)
			return;

		if (@event.IsActionPressed("interact"))
		{
			Interact();
			GetViewport().SetInputAsHandled();
		}
	}

	private void UpdateVisual()
	{
		_unlitVisual.Visible = !_isLit;
		_litVisual.Visible = _isLit;
	}

	private void OnBodyEntered(Node2D body)
	{
		if (!body.IsInGroup("player"))
			return;

		_playerInRange = true;
		_interactPrompt.Visible = true;
	}

	private void OnBodyExited(Node2D body)
	{
		if (!body.IsInGroup("player"))
			return;

		_playerInRange = false;
		_interactPrompt.Visible = false;
	}

	// Leveling up doesn't belong at every hoguera (user, 2026-11-05): only the ones with this on
	// open the level-up menu before resting. Where it goes is still to be decided.
	[Export] public bool PermiteSubirNivel = false;

	// No questions asked (user, 2026-11-05): an unlit hoguera lights on interact, a lit one rests.
	// Lighting doesn't rest by itself — the burst is its own moment; interact again to rest.
	private void Interact()
	{
		if (!_isLit)
			Light();
		else if (PermiteSubirNivel)
			LevelUpUI.Open(this, Rest);
		else
			Rest();
	}

	private void Light()
	{
		_isLit = true;
		SaveManager.Instance.MarkSavePointLit(_persistenceId);
		UpdateVisual();
		HogueraFx.Ignite(this);
		HogueraFx.CrecerLlama(_litVisual.GetNodeOrNull<CanvasItem>("AnimatedSprite2D"));
	}

	// Apretar E a mitad de un golpe o un salto no se pierde: se sienta apenas puede.
	private const double EsperaDescanso = 0.8;
	private double _descansoPendiente;

	private void Rest() => _descansoPendiente = EsperaDescanso;

	public override void _PhysicsProcess(double delta)
	{
		if (_descansoPendiente <= 0)
			return;
		_descansoPendiente -= delta;
		if (GetTree().CurrentScene is not LevelBootstrap level || PlayerReads.Find(this) is not Metroidvania.Player.Player jugador
			|| !jugador.CanRest)
			return;

		_descansoPendiente = 0;
		_interactPrompt.Visible = false;
		float asientoX = ElegirAsiento(jugador);
		int haciaElFuego = GlobalPosition.X >= asientoX ? 1 : -1;
		Vector2 punto = PuntoDeReaparicion(asientoX);
		jugador.StartRest(asientoX, GlobalPosition.X, () => RestScreen.Instance.Show("UI_RESTSCREEN_TEXT", () =>
		{
			Metroidvania.Player.Player.WakeByFireToward = haciaElFuego;
			level.SaveAtCheckpoint(punto);
		}));
	}

	// Se sienta del lado de RespawnOffset; si ahí hay una pared, un escalón o un pozo, del otro, o más
	// cerca del fuego. Si no hay lugar en ninguno, donde está parado.
	private const float DesnivelMaximo = 10f;

	private float ElegirAsiento(Metroidvania.Player.Player jugador)
	{
		if (jugador.GetNodeOrNull<CollisionShape2D>("CollisionShape2D") is not { Shape: RectangleShape2D cuerpo } forma)
			return jugador.GlobalPosition.X;
		Vector2 centro = forma.GlobalPosition;
		float pies = centro.Y + cuerpo.Size.Y * 0.5f;
		foreach (float cuanto in new[] { 1f, -1f, 0.75f, -0.75f })
		{
			float x = GlobalPosition.X + RespawnOffset.X * cuanto;
			float margen = Mathf.Sign(x - centro.X) * cuerpo.Size.X * 0.5f;
			if (Rayo(centro, new Vector2(x + margen, centro.Y), jugador) is null
				&& Rayo(new Vector2(x, centro.Y), new Vector2(x, pies + DesnivelMaximo), jugador) is { } piso
				&& Mathf.Abs(piso.Y - pies) <= DesnivelMaximo)
				return x;
		}
		return jugador.GlobalPosition.X;
	}

	private Vector2? Rayo(Vector2 desde, Vector2 hasta, CollisionObject2D jugador)
	{
		var rayo = PhysicsRayQueryParameters2D.Create(desde, hasta, jugador.CollisionMask, new() { jugador.GetRid() });
		rayo.CollideWithAreas = false;
		Godot.Collections.Dictionary choque = GetWorld2D().DirectSpaceState.IntersectRay(rayo);
		return choque.Count == 0 ? null : (Vector2)choque["position"];
	}

	// Al jugador se lo ubica por el centro del cuerpo, pero la hoguera está casi a ras del suelo: usar
	// su altura tal cual lo hacía reaparecer con las piernas metidas en el piso (el frame siguiente la
	// física lo empujaba para arriba). Busca el piso debajo del punto y apoya ahí los pies.
	private const float BusquedaPisoArriba = 48f;
	private const float BusquedaPisoAbajo = 160f;

	private Vector2 PuntoDeReaparicion(float asientoX)
	{
		Vector2 punto = new(asientoX, GlobalPosition.Y + RespawnOffset.Y);
		if (PlayerReads.Find(this) is not { } jugador
			|| jugador.GetNodeOrNull<CollisionShape2D>("CollisionShape2D") is not { Shape: RectangleShape2D cuerpo } forma)
			return punto;

		var rayo = PhysicsRayQueryParameters2D.Create(
			punto + new Vector2(0f, -BusquedaPisoArriba), punto + new Vector2(0f, BusquedaPisoAbajo), jugador.CollisionMask);
		rayo.CollideWithAreas = false;
		Godot.Collections.Dictionary choque = GetWorld2D().DirectSpaceState.IntersectRay(rayo);
		if (choque.Count == 0)
			return punto;

		float pisoY = ((Vector2)choque["position"]).Y;
		float centroAPies = forma.Position.Y + cuerpo.Size.Y * 0.5f;
		return new Vector2(punto.X, pisoY - centroAPies);
	}
}
