using Godot;
using Metroidvania.Save;

namespace Metroidvania.World;

// [Tool] so Width/Height preview live in the editor — same "tune live" idea as Door's own Width.
[Tool]
public partial class LevelTransition : Area2D
{
	[Export] public string TargetScenePath = "";
	[Export] public Vector2 TargetSpawnPosition = Vector2.Zero;
	[Export] public bool RequireInteract = false;
	[Export] public bool RememberOriginForReturn = false;
	[Export] public bool UseStoredReturnPosition = false;
	[Export] public bool Iluminado = false;
	// Arrive already hanging on the ladder at TargetSpawnPosition (the spawn point must be inside
	// that ladder's zone) instead of falling off it until the player presses up.
	[Export] public bool SpawnOnLadder = false;

	// A path drawn in depth: AlFondo walks into the background (up), ALaCamara walks out of the
	// screen toward the viewer (down). Shows an arrow instead of the interact key, answers to that
	// direction too, and the player walks the path before the fade. Needs RequireInteract.
	public enum Profundidad { Ninguna, AlFondo, ALaCamara }
	[Export] public Profundidad Camino = Profundidad.Ninguna;
	// Where the walk ends, from this node: along the drawn path.
	[Export] public Vector2 CaminoDestino = Vector2.Zero;
	[Export] public float CaminoSegundos = 0.75f;

	private float _width = 32f;
	private float _height = 106f;

	// How wide/tall the trigger zone is — lets one instance span a wide open gap and another a
	// narrow corridor without hand-editing the shared CollisionShape2D (which would resize every
	// other LevelTransition instance still pointing at that same resource).
	[Export]
	public float Width
	{
		get => _width;
		set
		{
			_width = value;
			RefreshShape();
		}
	}

	[Export]
	public float Height
	{
		get => _height;
		set
		{
			_height = value;
			RefreshShape();
		}
	}

	private bool _triggered;
	private bool _playerInRange;
	private Node2D _playerBody;
	private Label _interactPrompt;
	private CollisionShape2D _collision;
	private Polygon2D _visual;
	private bool _initialized;

	public override void _Ready()
	{
		_collision = GetNode<CollisionShape2D>("CollisionShape2D");
		_visual = GetNode<Polygon2D>("Visual");
		_initialized = true;
		RefreshShape();

		var lightBeam = GetNodeOrNull<CanvasItem>("LightBeam");
		if (lightBeam is not null)
			lightBeam.Visible = Iluminado;

		if (Engine.IsEditorHint())
			return;

		BodyEntered += OnBodyEntered;
		BodyExited += OnBodyExited;
		_interactPrompt = GetNodeOrNull<Label>("InteractPrompt");
		if (_interactPrompt is not null)
			_interactPrompt.Visible = false;
		if (Camino != Profundidad.Ninguna)
			CreateArrow();
	}

	private Node2D _arrow;

	// Drawn, not a font glyph: a chevron nudging the way the path goes.
	private void CreateArrow()
	{
		float way = Camino == Profundidad.AlFondo ? -1f : 1f;
		_arrow = new Node2D { Position = new Vector2(0f, -96f), Visible = false, ZIndex = 20 };
		Vector2[] shape = { new(-8f, -4f * way), new(0f, 4f * way), new(8f, -4f * way) };
		var chevron = new Node2D();
		foreach ((Color color, float width) in new[] { (new Color(0f, 0f, 0f, 0.7f), 6f), (new Color(1f, 0.94f, 0.75f), 3f) })
			chevron.AddChild(new Line2D { Points = shape, Width = width, DefaultColor = color });
		_arrow.AddChild(chevron);
		AddChild(_arrow);
		Tween nudge = chevron.CreateTween().SetLoops();
		nudge.TweenProperty(chevron, "position:y", 5f * way, 0.4f).SetTrans(Tween.TransitionType.Sine);
		nudge.TweenProperty(chevron, "position:y", 0f, 0.4f).SetTrans(Tween.TransitionType.Sine);
	}

	private void ShowPrompt(bool show)
	{
		CanvasItem prompt = _arrow is not null ? _arrow : _interactPrompt;
		if (prompt is not null)
			prompt.Visible = show;
	}

	// New RectangleShape2D/polygon each call, never mutating the existing Shape2D in place — that
	// would resize it on every other LevelTransition instance still sharing the same resource.
	private void RefreshShape()
	{
		if (!_initialized)
			return;

		_collision.Shape = new RectangleShape2D { Size = new Vector2(_width, _height) };

		float halfWidth = _width / 2f;
		float halfHeight = _height / 2f;
		_visual.Scale = Vector2.One;
		_visual.Polygon = new[]
		{
			new Vector2(-halfWidth, -halfHeight), new Vector2(halfWidth, -halfHeight),
			new Vector2(halfWidth, halfHeight), new Vector2(-halfWidth, halfHeight),
		};
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (!RequireInteract || !_playerInRange || _triggered)
			return;

		string way = Camino switch
		{
			Profundidad.AlFondo => "move_up",
			Profundidad.ALaCamara => "move_down",
			_ => null,
		};
		bool alongPath = way is not null && @event.IsActionPressed(way) && !Input.IsActionPressed("attack");
		if (!alongPath && !@event.IsActionPressed("interact"))
			return;
		if (way is not null && _playerBody is Metroidvania.Player.Player player)
		{
			if (!player.IsOnFloor() || player.IsAttacking)
				return;
			GetViewport().SetInputAsHandled();
			WalkPath(player);
			return;
		}
		GetViewport().SetInputAsHandled();
		Trigger(_playerBody);
	}

	private void OnBodyEntered(Node2D body)
	{
		if (_triggered || !body.IsInGroup("player") || string.IsNullOrEmpty(TargetScenePath))
			return;

		if (RequireInteract)
		{
			_playerInRange = true;
			_playerBody = body;
			ShowPrompt(true);
			return;
		}

		Trigger(body);
	}

	private void OnBodyExited(Node2D body)
	{
		if (!body.IsInGroup("player"))
			return;

		_playerInRange = false;
		_playerBody = null;
		ShowPrompt(false);
	}

	// Only the drawing walks off: the body stays on the ground, held, until the scene changes.
	private async void WalkPath(Metroidvania.Player.Player player)
	{
		_triggered = true;
		ShowPrompt(false);
		player.WalkIntoDepth(ToGlobal(CaminoDestino), Camino == Profundidad.AlFondo, CaminoSegundos);
		// The fade starts over the last steps.
		await ToSignal(GetTree().CreateTimer(CaminoSegundos * 0.6f), SceneTreeTimer.SignalName.Timeout);
		if (IsInstanceValid(this) && IsInstanceValid(player))
			Trigger(player);
	}

	private void Trigger(Node2D body)
	{
		_triggered = true;

		var returnPositions = SaveManager.Instance.ReturnPositions;
		string currentScenePath = GetTree().CurrentScene?.SceneFilePath;
		if (RememberOriginForReturn && !string.IsNullOrEmpty(currentScenePath))
			returnPositions[currentScenePath] = GlobalPosition;

		SaveManager.Instance.PendingSpawnPosition =
			UseStoredReturnPosition && returnPositions.TryGetValue(TargetScenePath, out Vector2 stored)
				? stored
				: TargetSpawnPosition;
		SaveManager.Instance.PendingSpawnOnLadder = SpawnOnLadder;

		SceneFader.ChangeSceneWithFade(GetTree(), TargetScenePath);
	}
}
