using Godot;
using System.Collections.Generic;
using Metroidvania.Achievements;

namespace Metroidvania.Shared;

public partial class GameConfig : Node
{
	public static GameConfig Instance { get; private set; }

	[Export] public string DefaultStartScenePath = "res://scenes/world/Mapas/Casa1.tscn";
	// Matches the Player node's authored position in DefaultStartScenePath's own scene file —
	// used to reposition a save whose PositionX/Y belonged to a since-removed scene, so a stale
	// ScenePath fallback doesn't also drop the player at another scene's leftover coordinates.
	[Export] public Vector2 DefaultStartPosition = new(-312, 62);
	// Where a brand-new game opens (Arthur's training). DefaultStartScenePath stays the fallback for
	// respawns without a save and stale save paths, so those never replay the tutorial.
	[Export] public string NewGameScenePath = "res://scenes/world/Mapas/ArenaEntrenamiento.tscn";
	[Export] public string MainMenuScenePath ="res://scenes/ui/MainMenu.tscn";

	[Export] public PackedScene[] GroundEnemyPool = System.Array.Empty<PackedScene>();
	[Export] public PackedScene[] FlyingEnemyPool = System.Array.Empty<PackedScene>();

	public AchievementTracker Achievements { get; private set; }

	public static readonly string[] RemappableActions =
	{
		"move_left", "move_right", "move_up", "move_down", "jump", "attack", "dash", "sprint", "interact", "quest_log",
		"inventory", "heal", "companion_stance", "block", "charged_attack", "roll", "run_thrust", "spell", "spell_tornado",
		"spell_poison", "spell_fireball", "throw_sword", "quick_cycle", "equip_torch", "summon_cycle", "summon_cast", "summon_discard",
		"tornado_cycle", "wind_shield", "wind_hurricane",
	};

	private static readonly Dictionary<string, Key> DefaultBindings = new()
	{
		{ "move_left", Key.A },
		{ "move_right", Key.D },
		{ "move_up", Key.W },
		{ "move_down", Key.S },
		{ "jump", Key.Space },
		{ "attack", Key.J },
		{ "dash", Key.Shift },
		{ "sprint", Key.Shift },
		{ "interact", Key.E },
		{ "quest_log", Key.L },
		{ "inventory", Key.I },
		{ "heal", Key.R },
		{ "companion_stance", Key.P },
		{ "block", Key.K },
		{ "charged_attack", Key.H },
		{ "roll", Key.X },
		{ "run_thrust", Key.Ctrl },
		{ "spell", Key.Q },
		{ "spell_tornado", Key.Key1 },
		{ "spell_poison", Key.Key2 },
		{ "spell_fireball", Key.Key3 },
		{ "throw_sword", Key.G },
		{ "quick_cycle", Key.Z },
		{ "equip_torch", Key.V },
		{ "summon_cycle", Key.Key4 },
		{ "summon_cast", Key.Key5 },
		{ "summon_discard", Key.Key6 },
		{ "tornado_cycle", Key.O },
		{ "wind_shield", Key.Key7 },
		{ "wind_hurricane", Key.Key8 },
	};

	public static readonly Vector2I[] ResolutionPresets =
	{
		new(1152, 648),
		new(1280, 720),
		new(1600, 900),
		new(1920, 1080),
	};

	// The grey translucent Fill polygon on CorridorBlock/MiniCorridor/MiniRampa/MiniPared/
	// MiniPlataforma is only a greybox stand-in for tiles that aren't painted yet. It always shows
	// in the editor (so pieces stay visible while placing them), but while actually playing it stays
	// hidden unless this is flipped to true — set it when playtesting a bare greybox map and you want
	// to see the pieces. Per-instance ShowFill toggles still apply on top of this.
	public const bool ShowGreyboxFillAtRuntime = false;
	public static bool GreyboxFillVisible => Engine.IsEditorHint() || ShowGreyboxFillAtRuntime;

	// Default cross-axis size for CorridorBlock (corridor height when Lateral, width when
	// Vertical) — a sane starting point, not a lock; CrossSize/CrossPreset override it per
	// instance for narrow squeezes, wide boss arenas, etc.
	public const float CorridorStandardCrossSize = 288f;

	// Small/Medium/Large presets for CorridorBlock.Length, and Narrow/Standard/Wide presets for
	// CorridorBlock.CrossSize — picked from a dropdown instead of guessing a pixel count each
	// time; Custom still allows a free value on both.
	public static readonly float[] CorridorLengthPresets = { 384f, 768f, 1152f };
	public static readonly float[] CorridorCrossSizePresets = { 96f, 288f, 576f };

	// Physics-derived gap distances for MiniCorridorAccordion's jump-gap spacing — mirror Player's
	// defaults (Speed=200, JumpVelocity=-400, Gravity=900). Horizontal = distance covered in the
	// air time of a full jump arc while holding a direction; Vertical = max jump height. "Double"
	// approximates retriggering the second jump immediately (grants another full single-jump arc
	// on top) — a greybox starting point to calibrate against in playtest, not a guarantee the gap
	// is clearable with sloppy timing. Update these if Player's defaults change.
	private const float PlayerJumpAirTime = 2f * 400f / 900f;
	public const float JumpGapHorizontalSingle = 200f * PlayerJumpAirTime;
	public const float JumpGapHorizontalDouble = JumpGapHorizontalSingle * 2f;
	public const float JumpGapVerticalSingle = 400f * 400f / (2f * 900f);
	public const float JumpGapVerticalDouble = JumpGapVerticalSingle * 2f;

	// Same idea as JumpGap* above but for MiniParedAccordion's wall-jump ladder spacing — mirrors
	// Player's wall-jump defaults (WallJumpVelocityX=260, WallJumpVelocityY=-380, Gravity=900).
	// Horizontal = shaft width crossable in the kick's full air time (return to the same height);
	// Vertical = max height gained by the kick. No "double" variant — a wall-jump kick only fires
	// once per wall grab, there's no retrigger. Update these if Player's wall-jump defaults change.
	private const float PlayerWallJumpAirTime = 2f * 380f / 900f;
	public const float WallJumpGapHorizontal = 260f * PlayerWallJumpAirTime;
	public const float WallJumpGapVertical = 380f * 380f / (2f * 900f);

	// World reputation ("Amor/Normal/Odio"): completing a quest nudges it up, killing an
	// ambient (non-quest) NPC nudges it down — see QuestManager.CompleteQuest and Npc.OnDied.
	// Clamped in SaveManager.AddReputation so it can't run away in either direction over a long
	// playthrough; the thresholds below decide which of an ambient NPC's Love/Hate dialogue
	// lines (if any) it uses instead of its normal one.
	public const int ReputationPerQuestCompleted = 1;
	public const int ReputationPerNpcKilled = 1;
	public const int ReputationMin = -10;
	public const int ReputationMax = 10;
	public const int ReputationLoveThreshold = 3;
	public const int ReputationHateThreshold = -3;

	private const string ConfigPath = "user://settings.cfg";
	private const string ConfigSection = "input";
	private const string DisplaySection = "display";

	public override void _Ready()
	{
		Instance = this;
		Achievements = GetNode<AchievementTracker>("Achievements");
		EnsureRemappableActionsExist();
		AddQuickSlotCycling();
		LoadBindings();
		LoadDisplaySettings();
	}

	public bool IsFullscreen => DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen;

	public Vector2I GetWindowSize() => DisplayServer.WindowGetSize();

	// Display option "HUD: No" — hides the player's whole HUD (bars, quick slots, boss bar) for clean
	// recordings. The Player listens to HudHiddenChanged; a map's own LevelBootstrap.HideHud still applies.
	public bool HudHidden { get; private set; }
	public event System.Action HudHiddenChanged;

	public void SetHudHidden(bool hidden)
	{
		HudHidden = hidden;
		HudHiddenChanged?.Invoke();

		ConfigFile config = new();
		config.Load(ConfigPath);
		config.SetValue(DisplaySection, "hide_hud", hidden);
		config.Save(ConfigPath);
	}

	public void SetFullscreen(bool enabled)
	{
		DisplayServer.WindowSetMode(enabled ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);

		ConfigFile config = new();
		config.Load(ConfigPath);
		config.SetValue(DisplaySection, "fullscreen", enabled);
		config.Save(ConfigPath);
	}

	public void SetResolution(Vector2I size)
	{
		if (IsFullscreen)
			SetFullscreen(false);

		DisplayServer.WindowSetSize(size);
		CenterWindow();

		ConfigFile config = new();
		config.Load(ConfigPath);
		config.SetValue(DisplaySection, "width", size.X);
		config.SetValue(DisplaySection, "height", size.Y);
		config.Save(ConfigPath);
	}

	private static void CenterWindow()
	{
		Vector2I screenSize = DisplayServer.ScreenGetSize();
		Vector2I windowSize = DisplayServer.WindowGetSize();
		DisplayServer.WindowSetPosition((screenSize - windowSize) / 2);
	}

	private void LoadDisplaySettings()
	{
		ConfigFile config = new();
		if (config.Load(ConfigPath) != Error.Ok)
			return;

		int width = config.GetValue(DisplaySection, "width", ResolutionPresets[0].X).AsInt32();
		int height = config.GetValue(DisplaySection, "height", ResolutionPresets[0].Y).AsInt32();
		DisplayServer.WindowSetSize(new Vector2I(width, height));
		CenterWindow();

		if (config.GetValue(DisplaySection, "fullscreen", false).AsBool())
			DisplayServer.WindowSetMode(DisplayServer.WindowMode.Fullscreen);

		HudHidden = config.GetValue(DisplaySection, "hide_hud", false).AsBool();
	}

	// project.godot binds actions by physical_keycode (layout-independent), so remaps
	// have to write the same field or a rebound key silently stops matching keypresses.
	public Key GetBinding(string action)
	{
		foreach (InputEvent inputEvent in InputMap.ActionGetEvents(action))
			if (inputEvent is InputEventKey key)
				return key.PhysicalKeycode;

		return Key.None;
	}

	public void SetBinding(string action, Key keycode)
	{
		ApplyBinding(action, keycode);

		ConfigFile config = new();
		config.Load(ConfigPath);
		config.SetValue(ConfigSection, action, (int)keycode);
		config.Save(ConfigPath);
	}

	public void ResetBindingsToDefault()
	{
		ConfigFile config = new();
		config.Load(ConfigPath);

		foreach (string action in RemappableActions)
		{
			Key keycode = DefaultBindings[action];
			ApplyBinding(action, keycode);
			config.SetValue(ConfigSection, action, (int)keycode);
		}

		config.Save(ConfigPath);
	}

	// Only the keyboard binding is user-remappable here — erasing every event for the action
	// would also wipe the gamepad button/axis bindings set up in project.godot's input map, so
	// those get collected first and re-added after the reset.
	private static void ApplyBinding(string action, Key keycode)
	{
		List<InputEvent> nonKeyEvents = new();
		foreach (InputEvent inputEvent in InputMap.ActionGetEvents(action))
			if (inputEvent is not InputEventKey)
				nonKeyEvents.Add(inputEvent);

		InputMap.ActionEraseEvents(action);
		InputMap.ActionAddEvent(action, new InputEventKey { PhysicalKeycode = keycode });
		foreach (InputEvent preserved in nonKeyEvents)
			InputMap.ActionAddEvent(action, preserved);
	}

	// Actions added after project.godot's input map was authored (e.g. tornado_cycle) are
	// registered here with their default key, so a new remappable action needs no project.godot edit.
	private static void EnsureRemappableActionsExist()
	{
		foreach (string action in RemappableActions)
		{
			if (InputMap.HasAction(action))
				continue;
			InputMap.AddAction(action);
			ApplyBinding(action, DefaultBindings[action]);
		}
	}

	// The quick slot turns with the mouse wheel, d-pad down and the right stick (left / right), on top
	// of the remappable quick_cycle key.
	private static void AddQuickSlotCycling()
	{
		if (!InputMap.HasAction("quick_cycle_prev"))
			InputMap.AddAction("quick_cycle_prev", 0.5f);
		InputMap.ActionSetDeadzone("quick_cycle", 0.5f);
		InputMap.ActionAddEvent("quick_cycle", new InputEventMouseButton { ButtonIndex = MouseButton.WheelDown, Device = -1 });
		InputMap.ActionAddEvent("quick_cycle_prev", new InputEventMouseButton { ButtonIndex = MouseButton.WheelUp, Device = -1 });
		InputMap.ActionAddEvent("quick_cycle", new InputEventJoypadButton { ButtonIndex = JoyButton.DpadDown, Device = -1 });
		InputMap.ActionAddEvent("quick_cycle", new InputEventJoypadMotion { Axis = JoyAxis.RightX, AxisValue = 1f, Device = -1 });
		InputMap.ActionAddEvent("quick_cycle_prev", new InputEventJoypadMotion { Axis = JoyAxis.RightX, AxisValue = -1f, Device = -1 });
	}

	private void LoadBindings()
	{
		ConfigFile config = new();
		if (config.Load(ConfigPath) != Error.Ok)
			return;

		foreach (string action in RemappableActions)
		{
			if (!config.HasSectionKey(ConfigSection, action))
				continue;

			int keycode = config.GetValue(ConfigSection, action).AsInt32();
			ApplyBinding(action, (Key)keycode);
		}
	}
}
