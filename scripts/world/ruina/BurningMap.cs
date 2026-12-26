using Godot;
using Metroidvania.Player;
using Metroidvania.Save;
using Metroidvania.Shared;

namespace Metroidvania.World;

// Turns an existing map into its burning "near future" version (the opening's escape run) without
// copying it: the Llamas_* scenes inherit the original map and add this node. On start it
//   * empties the map of life (NPCs, animals, enemies, coins, triggers),
//   * points the exits of the escape route at their burning versions and closes the rest,
//   * paints the disaster: red light, ash in the air, fires along the ground, a rumbling camera
//     and a meteor/rock shower aimed at where the player is heading,
//   * gives future Delfrad his double jump and dash (scene only, not saved),
//   * and turns death into "back to the start of this map" (held at 1 HP, fade, reload).
// The look itself (desaturated, ember-tinted) comes from the "Llamas_" lacquer preset.
public partial class BurningMap : Node
{
	[ExportGroup("Route")]
	// Pairs "original scene file -> burning scene file" for the exits that stay open.
	[Export] public Godot.Collections.Dictionary<string, string> ExitRemap = new()
	{
		{ "res://scenes/world/Mapas/BosqueLobos2.tscn", "res://scenes/world/Mapas/Llamas/Llamas_BosqueLobos2.tscn" },
		{ "res://scenes/world/Mapas/BosqueLobos1.tscn", "res://scenes/world/Mapas/Llamas/Llamas_BosqueLobos1.tscn" },
		{ "res://scenes/world/Mapas/Nix.tscn", "res://scenes/world/Mapas/Llamas/Llamas_Nix.tscn" },
		// The house burns too: its cinematic is the jump back to the present (the memory).
		{ "res://scenes/world/Mapas/Casa1.tscn", "res://scenes/world/Mapas/Llamas/Llamas_Casa1.tscn" },
	};
	// Exits left exactly as they are (none by default: every open exit leads to a burning map).
	[Export] public string[] KeepExits = System.Array.Empty<string>();
	// Instanced scenes removed from the map: the living world that's gone.
	[Export] public string[] RemoveScenes =
	{
		"res://scenes/world/Npc.tscn", "res://scenes/world/Coin.tscn", "res://scenes/world/Crow.tscn",
		"res://scenes/world/Gaviota.tscn", "res://scenes/world/GaviotaVoladora.tscn",
		"res://scenes/world/DialogueTrigger.tscn", "res://scenes/world/TrainingDummy.tscn",
		"res://scenes/world/Rehusables/Akita.tscn", "res://scenes/world/Rehusables/GoldenRetriever.tscn",
		"res://scenes/world/Rehusables/Schnauzer.tscn", "res://scenes/world/Rehusables/SiberianHusky.tscn",
		"res://scenes/world/Rehusables/CatOrange.tscn", "res://scenes/world/WeatherOverlay.tscn",
		"res://scenes/world/MosquitoEnemy.tscn", "res://scenes/world/NpcAmbiente/PuebloNix.tscn",
	};

	[ExportGroup("Look")]
	[Export] public Color LightTint = new(1f, 0.62f, 0.5f, 1f);
	[Export] public PackedScene WeatherScene;
	// WeatherOverlay's index for drifting ash.
	[Export] public int AshWeatherIndex = 3;
	[Export] public PackedScene FireScene;
	[Export] public float FireSpacing = 230f;
	[Export] public Vector2 FireScale = new(1.7f, 1.7f);
	// No set-dressing fire this close (in x) to where the player arrives and respawns.
	[Export] public float FireClearance = 160f;
	// Damage per tick of the ground fires (0 = set dressing only, as they were until 2026-11-06).
	[Export] public int FireTickDamage = 4;
	// Closed exits get a column of black smoke so the dead end reads from afar.
	[Export] public bool SmokeOnClosedExits = true;

	[ExportGroup("Disaster")]
	[Export] public float MeteorIntervalMin = 1.3f;
	[Export] public float MeteorIntervalMax = 2.6f;
	// Share of the falls that are plain rocks (smaller, no fire left behind).
	[Export] public float RockChance = 0.35f;
	[Export] public int MeteorDamage = 18;
	[Export] public float RumbleIntervalMin = 2.5f;
	[Export] public float RumbleIntervalMax = 5.5f;
	[Export] public bool GrantFutureKit = true;

	[ExportGroup("Fire wall")]
	// The wall of smoke and fire that chases the player to the left. Empty = no wall.
	[Export] public PackedScene FireWallScene = GD.Load<PackedScene>("res://scenes/world/Rehusables/MuroDeFuego.tscn");
	// How far to the right of the arrival point it starts (half the view is 384).
	[Export] public float FireWallStartDistance = 520f;
	// It stops this far short of the way out, so the door or edge can always be reached.
	[Export] public float FireWallExitClearance = 130f;

	private static readonly RandomNumberGenerator Rng = new();
	private Metroidvania.Player.Player _player;
	private float _meteorTimer = 2f;
	private float _rumbleTimer = 1.5f;
	private bool _reloading;
	// Where the player entered this map: deaths send them back here, not to the scene's authored spot.
	private Vector2 _arrival;
	private readonly System.Collections.Generic.List<(Vector2 Position, bool Wall)> _closedExits = new();
	private readonly System.Collections.Generic.List<float> _openExits = new();

	static BurningMap() => Rng.Randomize();

	public override void _Ready()
	{
		AddToGroup(GroupName);
		StartEscapeMusic();
		Callable.From(Setup).CallDeferred();
	}

	// ── Escape music ──
	// One track across the whole run (Llamas_BosqueLobos2 → BosqueLobos1 → Nix): the player lives
	// under the root, not in a map, so walking between burning maps never restarts it. Each map's own
	// music (Nix's calm theme, inherited) is silenced. It fades out once the new scene has no burning
	// map — the burning house (Llamas_Casa1) keeps the cinematic's silence.
	[Export] public AudioStream EscapeMusic;
	[Export] public float EscapeMusicDb = -4f;
	private const string GroupName = "burning_map";
	private const string DefaultEscapeMusic = "res://assets/audio/Musica/Llamas/HuidaLlamas.mp3";
	private static AudioStreamPlayer _escapePlayer;

	private void StartEscapeMusic()
	{
		if (GetTree().CurrentScene?.GetNodeOrNull<AudioStreamPlayer>("Music") is { } mapMusic)
			mapMusic.QueueFree();
		Node sceneRoot = GetParent();
		if (sceneRoot?.GetNodeOrNull<AudioStreamPlayer>("Music") is { } ownMusic)
			ownMusic.QueueFree();

		AudioStream stream = EscapeMusic ?? GD.Load<AudioStream>(DefaultEscapeMusic);
		if (stream is null)
			return;
		if (IsInstanceValid(_escapePlayer) && _escapePlayer.Stream == stream)
			return;
		if (stream is AudioStreamMP3 mp3)
			mp3.Loop = true;
		// Deferred: when the game boots straight into this map the root is still adding its children
		// and refuses add_child ("Parent node is busy setting up children"), so the music never started.
		var player = new AudioStreamPlayer { Stream = stream, VolumeDb = -40f, Bus = "Master", ProcessMode = ProcessModeEnum.Always, Autoplay = true };
		float targetDb = EscapeMusicDb;
		player.TreeEntered += () => player.CreateTween().TweenProperty(player, "volume_db", targetDb, 1.5f);
		_escapePlayer = player;
		GetTree().Root.CallDeferred(Node.MethodName.AddChild, player);
	}

	public override void _ExitTree()
	{
		if (!IsInstanceValid(_escapePlayer))
			return;
		SceneTree tree = GetTree();
		AudioStreamPlayer player = _escapePlayer;
		tree.CreateTimer(0.4f).Timeout += () =>
		{
			if (!IsInstanceValid(player) || tree.GetNodesInGroup(GroupName).Count > 0)
				return;
			Tween fade = player.CreateTween();
			fade.TweenProperty(player, "volume_db", -60f, 1.2f);
			fade.TweenCallback(Callable.From(player.QueueFree));
		};
	}

	private Node Map => GetParent();

	private void Setup()
	{
		_player = GetTree().GetFirstNodeInGroup("player") as Metroidvania.Player.Player;
		if (_player is not null)
			_arrival = _player.GlobalPosition;
		EmptyTheMap(Map);
		foreach (Node enemy in GetTree().GetNodesInGroup("enemy"))
			enemy.QueueFree();
		foreach (Node npc in GetTree().GetNodesInGroup("npc"))
			npc.QueueFree();
		RewireExits(Map);
		RaiseFireWall();

		// Recursive: some maps keep it inside a shared atmosphere scene (AtmosferaBosqueLobos).
		if (Map.FindChild("CanvasModulate", true, false) is CanvasModulate modulate)
			modulate.Color = LightTint;
		else
			Map.AddChild(new CanvasModulate { Color = LightTint });

		if (WeatherScene?.Instantiate() is Node weather)
		{
			weather.Set("ForceWeatherIndex", AshWeatherIndex);
			Map.AddChild(weather);
		}
		LightFiresWhenPhysicsIsUp();

		if (_player is not null)
		{
			if (GrantFutureKit)
			{
				var abilities = _player.GetNode<PlayerAbilities>("Abilities");
				abilities.GrantForScene(PlayerAbilities.DoubleJump);
				abilities.GrantForScene(PlayerAbilities.Dash);
			}
			var stats = _player.GetNode<Stats>("Stats");
			stats.MinHealth = 1;
			// Hit on the doorstep of the previous map: don't start this one already "dead".
			if (stats.CurrentHealth <= 1)
				stats.SetCurrentHealth(stats.MaxHealth);
			stats.HealthChanged += (current, _) =>
			{
				// Mid-door or mid-cinematic the player can't act: hold at 1 HP instead of reloading
				// under the transition or a cutscene.
				if (current <= 1 && !SceneFader.IsChangingScene && !Cinematic.Playing)
					RestartMap();
			};
		}
	}

	private void RaiseFireWall()
	{
		if (_player is null || FireWallScene?.Instantiate() is not MuroDeFuego wall)
			return;
		// The way out is the nearest open exit to the left of where the player came in.
		float exitX = float.MinValue;
		foreach (float x in _openExits)
			if (x < _arrival.X)
				exitX = Mathf.Max(exitX, x);
		if (exitX > float.MinValue)
			wall.LimiteX = exitX + FireWallExitClearance;
		wall.Position = _arrival + new Vector2(FireWallStartDistance, 0f);
		Map.AddChild(wall);
	}

	private void EmptyTheMap(Node node)
	{
		foreach (Node child in node.GetChildren())
		{
			if (child == this)
				continue;
			// Townsfolk and their voices by type too: new ones get added to the living map all the time.
			if (System.Array.IndexOf(RemoveScenes, child.SceneFilePath) >= 0
				|| child is Paseante or CharlaAldeano or VozAmbiente or MusicaBardo)
			{
				child.QueueFree();
				continue;
			}
			EmptyTheMap(child);
		}
	}

	private void RewireExits(Node node)
	{
		foreach (Node child in node.GetChildren())
		{
			if (child is LevelTransition exit)
			{
				if (ExitRemap.TryGetValue(exit.TargetScenePath, out string burning))
				{
					exit.TargetScenePath = burning;
					_openExits.Add(exit.GlobalPosition.X);
				}
				else if (System.Array.IndexOf(KeepExits, exit.TargetScenePath) < 0)
				{
					// Edge exits get a wall too; a door you'd press Interact on just disappears.
					_closedExits.Add((exit.GlobalPosition, !exit.RequireInteract));
					exit.QueueFree();
				}
				continue;
			}
			RewireExits(child);
		}
	}

	// The floor bodies only answer ray casts after the first physics step.
	private async void LightFiresWhenPhysicsIsUp()
	{
		await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
		await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
		if (!IsInstanceValid(this))
			return;
		LightFires();
		RaiseSmoke();
	}

	private void RaiseSmoke()
	{
		if (!SmokeOnClosedExits || _player is null)
			return;
		foreach ((Vector2 position, bool wall) in _closedExits)
		{
			// The exit the player just came through (Llamas_Casa1's door) stays clear.
			if (position.DistanceTo(_arrival) < FireClearance)
				continue;
			Vector2 ground = GroundBelow(_player, position + new Vector2(0f, -200f)) ?? position;
			var smoke = new HumoNegro { BlockPassage = wall };
			Map.AddChild(smoke);
			smoke.GlobalPosition = ground;
		}
	}

	// Fires along the ground every FireSpacing (found by casting down), harmless set dressing.
	private void LightFires()
	{
		// The map root's C# class (LevelBootstrap) isn't a Node2D type even on a Node2D, so the
		// player stands in for the 2D world when casting rays.
		if (FireScene is null || _player is null || Map.Get("CameraLimitLeft").VariantType == Variant.Type.Nil)
			return;
		Node2D world = _player;
		float left = Map.Get("CameraLimitLeft").AsInt32();
		float right = Map.Get("CameraLimitRight").AsInt32();
		float top = Map.Get("CameraLimitTop").AsInt32();
		if (top < -100000)
			top = -400f;
		for (float x = left + FireSpacing * 0.5f; x < right; x += FireSpacing * Rng.RandfRange(0.7f, 1.3f))
		{
			if (Mathf.Abs(x - _arrival.X) < FireClearance)
				continue;
			Vector2? ground = GroundBelow(world, new Vector2(x, top));
			if (ground is null || FireScene.Instantiate() is not Node2D fire)
				continue;
			fire.Set("TickDamage", FireTickDamage);
			fire.Set("HoldDuration", 99999f);
			fire.Scale = FireScale * Rng.RandfRange(0.8f, 1.25f);
			Map.AddChild(fire);
			fire.GlobalPosition = ground.Value;
		}
	}

	public static Vector2? GroundBelow(Node2D context, Vector2 from, float depth = 2500f)
	{
		var query = PhysicsRayQueryParameters2D.Create(from, from + new Vector2(0f, depth), 1);
		var hit = context.GetWorld2D().DirectSpaceState.IntersectRay(query);
		return hit.Count > 0 ? hit["position"].AsVector2() : null;
	}

	public override void _PhysicsProcess(double delta)
	{
		if (_player is null || !IsInstanceValid(_player) || Cinematic.Playing)
			return;
		float dt = (float)delta;
		_rumbleTimer -= dt;
		if (_rumbleTimer <= 0f)
		{
			_rumbleTimer = Rng.RandfRange(RumbleIntervalMin, RumbleIntervalMax);
			_player.ShakeCamera(Rng.RandfRange(1.5f, 3.5f), Rng.RandfRange(0.4f, 0.9f));
		}
		_meteorTimer -= dt;
		if (_meteorTimer <= 0f)
		{
			_meteorTimer = Rng.RandfRange(MeteorIntervalMin, MeteorIntervalMax);
			DropMeteor();
		}
	}

	// Aimed a little ahead of where the player is going, so running doesn't outpace it and
	// standing still doesn't make it trivial; sometimes right on top of them.
	private void DropMeteor()
	{
		float facing = Mathf.Abs(_player.Velocity.X) > 20f ? Mathf.Sign(_player.Velocity.X) : (_player.IsFacingRight ? 1f : -1f);
		float x = _player.GlobalPosition.X + _player.Velocity.X * 0.9f + facing * Rng.RandfRange(-60f, 200f);
		Vector2? ground = GroundBelow(_player, new Vector2(x, _player.GlobalPosition.Y - 500f));
		if (ground is null)
			return;
		bool rock = Rng.Randf() < RockChance;
		var meteor = new Meteor
		{
			Target = ground.Value,
			IsRock = rock,
			Damage = rock ? MeteorDamage / 2 : MeteorDamage,
			FireScene = rock ? null : FireScene,
			FromRight = Rng.Randf() < 0.5f,
		};
		Map.AddChild(meteor);
	}

	private async void RestartMap()
	{
		if (_reloading)
			return;
		_reloading = true;
		_player.GetNode<Stats>("Stats").GodMode = true;
		_player.HoldForCutscene(true);
		var layer = new CanvasLayer { Layer = 60 };
		var black = new ColorRect { Color = new Color(0f, 0f, 0f, 0f), MouseFilter = Control.MouseFilterEnum.Ignore };
		black.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		layer.AddChild(black);
		AddChild(layer);
		Tween tween = black.CreateTween();
		tween.TweenProperty(black, "color:a", 1f, 0.8f);
		await ToSignal(tween, Tween.SignalName.Finished);
		if (!IsInsideTree() || SceneFader.IsChangingScene)
			return;
		// Back where they entered this map (the scene's own Player spot can be anywhere, Nix's is up
		// a tree), with full health rather than the 1 HP they died on.
		SaveManager.Instance.PendingSpawnPosition = _arrival;
		SaveManager.Instance.SessionCurrentHealth = null;
		GetTree().ReloadCurrentScene();
	}
}
