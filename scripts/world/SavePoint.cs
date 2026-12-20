using Godot;
using Metroidvania.Save;
using Metroidvania.UI;

namespace Metroidvania.World;

public partial class SavePoint : Area2D
{
	[Export] public Vector2 RespawnOffset = new(-50, 0);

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
	}

	private void Rest()
	{
		if (GetTree().CurrentScene is LevelBootstrap level)
		{
			Vector2 punto = PuntoDeReaparicion();
			RestScreen.Instance.Show("UI_RESTSCREEN_TEXT", () => level.SaveAtCheckpoint(punto));
		}
	}

	// Al jugador se lo ubica por el centro del cuerpo, pero la hoguera está casi a ras del suelo: usar
	// su altura tal cual lo hacía reaparecer con las piernas metidas en el piso (el frame siguiente la
	// física lo empujaba para arriba). Busca el piso debajo del punto y apoya ahí los pies.
	private const float BusquedaPisoArriba = 48f;
	private const float BusquedaPisoAbajo = 160f;

	private Vector2 PuntoDeReaparicion()
	{
		Vector2 punto = GlobalPosition + RespawnOffset;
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
