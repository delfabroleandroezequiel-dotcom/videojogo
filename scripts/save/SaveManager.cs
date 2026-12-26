using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;
using Metroidvania.Quests;
using Metroidvania.Shared;

namespace Metroidvania.Save;

public partial class SaveManager : Node
{
	public const int SlotCount = 5;

	// Bump this whenever a saved field's meaning changes, and add the corresponding
	// upgrade step to MigrateSaveData. Legacy saves written before this existed load as 0.
	public const int CurrentSaveVersion = 1;

	public static SaveManager Instance { get; private set; }
	public int CurrentSlot { get; set; }
	public string CurrentCharacterName { get; set; } = "Héroe";
	public SaveData PendingLoad { get; private set; }
	public Vector2? PendingSpawnPosition { get; set; }
	// Where to put the player back when a UseStoredReturnPosition transition leads to a scene,
	// keyed by THAT scene's path (recorded by a RememberOriginForReturn transition leaving it).
	// Per-scene rather than a single slot: a single slot got overwritten by any other remembering
	// transition in between (e.g. going Cueva1 → Cueva2 → Cueva1 replaced the forest door with a
	// cave coordinate, so exiting to BosqueLobos1 dropped the player at the top of the map).
	public Dictionary<string, Vector2> ReturnPositions { get; } = new();
	// Set by a LevelTransition with SpawnOnLadder: the player arrives already hanging on the
	// ladder at PendingSpawnPosition instead of dropping off it.
	public bool PendingSpawnOnLadder { get; set; }

	// Carrera de vagoneta: último punto de control alcanzado (índice en esa escena; -1 = ninguno).
	// Solo vive en la sesión, no se guarda en disco. Morir en esa escena con uno marcado reaparece
	// ahí (CarreraReaparecer) en vez de en la hoguera; CarreraVagoneta lo consume y lo limpia al llegar.
	public string CarreraEscena { get; set; }
	public int CarreraPuntoControl { get; set; } = -1;
	public bool CarreraSerpienteVista { get; set; } // el prota ya gritó al verla
	public bool CarreraReaparecer { get; set; }

	public void LimpiarCarrera()
	{
		CarreraEscena = null;
		CarreraPuntoControl = -1;
		CarreraSerpienteVista = false;
		CarreraReaparecer = false;
	}

	// Current HP/heal-charge count carried between scenes within the same play session.
	// Null means "no cached value" — Stats/HealFlask keep their fresh full-refill default.
	// Cleared on rest and on respawn, since those are the only moments meant to fully refill.
	public int? SessionCurrentHealth { get; set; }
	public int? SessionHealCharges { get; set; }

	// Same idea, for the fire transformation and the torch — both are pure Player-instance
	// state today (no signal to piggyback on like Health/HealCharges), so Player writes
	// these directly wherever SetElement/the torch toggle mutate them.
	public DamageElement? SessionElement { get; set; }
	// Seconds left on the resin behind SessionElement (Player counts it down while unpaused).
	public float SessionImbueTimeLeft { get; set; }
	public bool? SessionTorchEquipped { get; set; }
	// Shadow essence (Player.ShadowEssence) carried across map changes; null = start empty.
	public float? SessionShadowEssence { get; set; }
	// Selected tornado variant (Player.TornadoVariant as int), so the choice survives map changes.
	public int? SessionTornadoVariant { get; set; }

	private readonly HashSet<string> _defeatedBosses = new();
	private readonly HashSet<string> _defeatedCommonEnemies = new();
	private readonly HashSet<string> _litSavePoints = new();
	private readonly HashSet<string> _visitedScenes = new();
	private readonly HashSet<string> _unlockedAbilities = new();
	private readonly HashSet<string> _collectedItems = new();
	private readonly HashSet<string> _collectedPickups = new();
	private readonly HashSet<string> _playedCutscenes = new();
	private readonly HashSet<string> _openedGates = new();
	private readonly HashSet<string> _brokenWalls = new();
	private readonly List<string> _equippedRings = new();
	private readonly Dictionary<string, int> _itemCounts = new();
	private readonly Dictionary<string, int> _shopPurchases = new();

	[Signal] public delegate void GoldChangedEventHandler(int gold);

	public int Gold { get; private set; }

	// Decided once when the player creates a New Game (see MainMenu.OnNameConfirmed) and fixed
	// for that save's whole lifetime — reloading the same save always reproduces the same
	// enemy shuffle, but every new save gets its own fresh seed.
	public bool EnemyRandomizerEnabled { get; set; }
	public int RandomizerSeed { get; private set; }

	public void RollNewRandomizerSeed()
	{
		RandomizerSeed = (int)GD.Randi();
	}

	public void AddGold(int amount)
	{
		if (amount <= 0)
			return;

		Gold += amount;
		EmitSignal(SignalName.GoldChanged, Gold);
	}

	public bool SpendGold(int amount)
	{
		if (amount <= 0 || Gold < amount)
			return false;

		Gold -= amount;
		EmitSignal(SignalName.GoldChanged, Gold);
		return true;
	}

	// Ecos: earned by killing enemies, spent at lit save points on stat levels (LevelUpUI). Dying
	// drops all of them where the player last stood on the floor; reaching that spot recovers them,
	// dying again first loses them for good (souls-style). Persisted at checkpoints like Gold.
	[Signal] public delegate void EcosChangedEventHandler(int ecos);

	public int Ecos { get; private set; }
	public int DroppedEcos { get; private set; }
	public string DroppedEcosScene { get; private set; } = "";
	public Vector2 DroppedEcosPosition { get; private set; }
	private readonly Dictionary<string, int> _statLevels = new();

	public void AddEcos(int amount)
	{
		if (amount <= 0)
			return;
		Ecos += amount;
		EmitSignal(SignalName.EcosChanged, Ecos);
	}

	public bool SpendEcos(int amount)
	{
		if (amount <= 0 || Ecos < amount)
			return false;
		Ecos -= amount;
		EmitSignal(SignalName.EcosChanged, Ecos);
		return true;
	}

	// Replaces any earlier unrecovered drop (that one is lost).
	public void DropEcosOnDeath(string scenePath, Vector2 position)
	{
		DroppedEcos = Ecos;
		DroppedEcosScene = Ecos > 0 ? scenePath : "";
		DroppedEcosPosition = position;
		Ecos = 0;
		EmitSignal(SignalName.EcosChanged, Ecos);
	}

	public void RecoverDroppedEcos()
	{
		int amount = DroppedEcos;
		DroppedEcos = 0;
		DroppedEcosScene = "";
		AddEcos(amount);
	}

	public int GetStatLevel(string statId) => _statLevels.GetValueOrDefault(statId);
	public IReadOnlyDictionary<string, int> GetStatLevels() => _statLevels;

	public int TotalStatLevel
	{
		get
		{
			int total = 0;
			foreach (int level in _statLevels.Values)
				total += level;
			return total;
		}
	}

	// Pays for one level of statId at the current price; false when short of Ecos.
	public bool BuyStatLevel(string statId)
	{
		if (!SpendEcos(LevelingConfig.Get().CostForTotalLevel(TotalStatLevel)))
			return false;
		_statLevels[statId] = GetStatLevel(statId) + 1;
		return true;
	}

	// Quick slot: a single HUD square that rotates through the heal flask (always there, HealQuickSlot)
	// and up to QuickSlotCount consumables the player adds from the inventory. The heal key uses
	// whatever is selected; the wheel / quick-cycle key moves to the next filled one (see Player,
	// QuickSlotHud).
	public const int QuickSlotCount = 5;
	public const int HealQuickSlot = -1;
	private readonly string[] _quickSlots = { "", "", "", "", "" };
	public int SelectedQuickSlot { get; private set; } = HealQuickSlot;
	[Signal] public delegate void QuickSlotsChangedEventHandler();

	public string GetQuickSlot(int index) => index >= 0 && index < QuickSlotCount ? _quickSlots[index] : "";
	public int FindQuickSlot(string itemId) => System.Array.IndexOf(_quickSlots, itemId);
	public bool HealQuickSelected => SelectedQuickSlot == HealQuickSlot;
	public string SelectedQuickItem => GetQuickSlot(SelectedQuickSlot);

	// Into the first empty slot; false when all are taken or it's already in.
	public bool AssignQuickSlot(string itemId)
	{
		if (FindQuickSlot(itemId) >= 0)
			return false;
		int free = System.Array.IndexOf(_quickSlots, "");
		if (free < 0)
			return false;
		_quickSlots[free] = itemId;
		EmitSignal(SignalName.QuickSlotsChanged);
		return true;
	}

	public void ClearQuickSlot(string itemId)
	{
		int index = FindQuickSlot(itemId);
		if (index < 0)
			return;
		_quickSlots[index] = "";
		if (SelectedQuickSlot == index)
			SelectedQuickSlot = HealQuickSlot;
		EmitSignal(SignalName.QuickSlotsChanged);
	}

	// The slot `direction` (1 or -1) steps away in the rotation, skipping empty ones. With no items
	// it's the heal flask itself.
	public int NextQuickSlot(int direction)
	{
		const int total = QuickSlotCount + 1;
		int position = SelectedQuickSlot - HealQuickSlot;
		for (int step = 1; step <= total; step++)
		{
			int slot = Mathf.PosMod(position + step * direction, total) + HealQuickSlot;
			if (slot == HealQuickSlot || _quickSlots[slot] != "")
				return slot;
		}
		return HealQuickSlot;
	}

	public void CycleQuickSlot(int direction = 1)
	{
		SelectedQuickSlot = NextQuickSlot(direction);
		EmitSignal(SignalName.QuickSlotsChanged);
	}

	private void RestoreQuickSlots(List<string> slots, int selected)
	{
		for (int i = 0; i < QuickSlotCount; i++)
			_quickSlots[i] = slots is not null && i < slots.Count ? slots[i] ?? "" : "";
		SelectedQuickSlot = GetQuickSlot(selected) == "" ? HealQuickSlot : selected;
		EmitSignal(SignalName.QuickSlotsChanged);
	}

	public bool IsPickupCollected(string id) => _collectedPickups.Contains(id);
	public void MarkPickupCollected(string id) => _collectedPickups.Add(id);
	public IReadOnlyCollection<string> GetCollectedPickups() => _collectedPickups;

	public const int MaxHealChargeCap = 5;
	private int _maxHealCharges = 1;

	public int StoryStage { get; private set; }

	public void SetStoryStage(int stage)
	{
		if (stage <= StoryStage)
			return;

		StoryStage = stage;
		GameConfig.Instance.Achievements.CheckTriggers();
	}

	public int Reputation { get; private set; }

	// Whether the dog companion has been recruited — a plain persisted flag rather than an
	// autoload of its own (see the project's autoload policy): LevelBootstrap reads this on every
	// map's _Ready() and spawns CompanionDog.tscn near the player if true, instead of the actual
	// node surviving a scene change on its own.
	// TEMP: defaults to true for dev testing via F5/F6 (which never call LoadGame, so the JSON
	// save's flag never gets read) — flip back to false before shipping.
	public bool CompanionRecruited { get; set; } = true;

	public void AddReputation(int amount)
	{
		Reputation = Mathf.Clamp(Reputation + amount, GameConfig.ReputationMin, GameConfig.ReputationMax);
	}

	public ReputationTier GetReputationTier()
	{
		if (Reputation >= GameConfig.ReputationLoveThreshold)
			return ReputationTier.Love;

		return Reputation <= GameConfig.ReputationHateThreshold ? ReputationTier.Hate : ReputationTier.Normal;
	}

	public override void _Ready()
	{
		Instance = this;
	}

	public bool IsCommonEnemyDefeated(string id) => _defeatedCommonEnemies.Contains(id);
	public void MarkCommonEnemyDefeated(string id) => _defeatedCommonEnemies.Add(id);
	public void ClearCommonEnemyDefeats() => _defeatedCommonEnemies.Clear();
	public int GetDefeatedCommonEnemyCount() => _defeatedCommonEnemies.Count;

	public bool IsBossDefeated(string id) => _defeatedBosses.Contains(id);
	public IReadOnlyCollection<string> GetDefeatedBosses() => _defeatedBosses;

	public void MarkBossDefeated(string id)
	{
		_defeatedBosses.Add(id);
		GameConfig.Instance.Achievements.CheckTriggers();
	}

	public bool IsSavePointLit(string id) => _litSavePoints.Contains(id);
	public void MarkSavePointLit(string id) => _litSavePoints.Add(id);
	public IReadOnlyCollection<string> GetLitSavePoints() => _litSavePoints;

	// World map: a room appears whole the first time you walk in (marked by LevelBootstrap).
	public bool IsSceneVisited(string scenePath) => _visitedScenes.Contains(scenePath);
	public void MarkSceneVisited(string scenePath) { if (!string.IsNullOrEmpty(scenePath)) _visitedScenes.Add(scenePath); }
	public IReadOnlyCollection<string> GetVisitedScenes() => _visitedScenes;

	// Permanent, unlike common-enemy defeats — once a cutscene plays it never plays again for
	// this save, even after resting/reloading (same lifetime as LitSavePoints/DefeatedBosses).
	public bool IsCutscenePlayed(string id) => _playedCutscenes.Contains(id);
	public void MarkCutscenePlayed(string id) => _playedCutscenes.Add(id);
	public IReadOnlyCollection<string> GetPlayedCutscenes() => _playedCutscenes;

	// Permanent, same lifetime as LitSavePoints/DefeatedBosses — once a shortcut gate opens it
	// stays open forever for this save, from both sides (see Gate.cs).
	// Bastón: summon slots — up to MaxShadowSlots enemy types (key = the enemy's scene path), each
	// with an unlimited, farmable number of uses (+1 per shadow essence taken from a corpse). A slot
	// at 0 uses stays until discarded. Spent to summon a one-attack shadow (Player.CastShadowSummon).
	public const int MaxShadowSlots = 5;
	private readonly Dictionary<string, int> _shadowUses = new();
	// Stable slot order (a type keeps its HUD square; new types take the next free one).
	private readonly List<string> _shadowSlotOrder = new();
	public IReadOnlyList<string> GetShadowSlotKeys() => _shadowSlotOrder;
	[Signal] public delegate void ShadowUsesChangedEventHandler();

	public int GetShadowUses(string key) => _shadowUses.TryGetValue(key, out int count) ? count : 0;
	public bool HasShadowSlot(string key) => _shadowUses.ContainsKey(key);
	public bool ShadowSlotsFull => _shadowUses.Count >= MaxShadowSlots;
	public IReadOnlyDictionary<string, int> GetAllShadowUses() => _shadowUses;

	// +1 use: always for a type already slotted; a new type only if a slot is free.
	public bool AddShadowUse(string key)
	{
		if (string.IsNullOrEmpty(key) || (!_shadowUses.ContainsKey(key) && ShadowSlotsFull))
			return false;
		if (!_shadowUses.ContainsKey(key))
			_shadowSlotOrder.Add(key);
		_shadowUses[key] = GetShadowUses(key) + 1;
		EmitSignal(SignalName.ShadowUsesChanged);
		return true;
	}

	public bool SpendShadowUse(string key)
	{
		int count = GetShadowUses(key);
		if (count <= 0)
			return false;
		_shadowUses[key] = count - 1;
		EmitSignal(SignalName.ShadowUsesChanged);
		return true;
	}

	public void DiscardShadowSlot(string key)
	{
		if (_shadowUses.Remove(key))
		{
			_shadowSlotOrder.Remove(key);
			EmitSignal(SignalName.ShadowUsesChanged);
		}
	}

	public bool IsGateOpened(string id) => _openedGates.Contains(id);
	public void MarkGateOpened(string id) => _openedGates.Add(id);
	public IReadOnlyCollection<string> GetOpenedGates() => _openedGates;

	// Permanent, same lifetime as OpenedGates/PlayedCutscenes — a SecretWall that has been broken
	// stays gone for this save (see SecretWall.cs), committed to disk at the next checkpoint.
	public bool IsWallBroken(string id) => _brokenWalls.Contains(id);
	public void MarkWallBroken(string id) => _brokenWalls.Add(id);
	public IReadOnlyCollection<string> GetBrokenWalls() => _brokenWalls;

	public bool HasAbility(string id) => _unlockedAbilities.Contains(id);
	public void UnlockAbility(string id) => _unlockedAbilities.Add(id);
	public void LockAbility(string id) => _unlockedAbilities.Remove(id);
	public IReadOnlyCollection<string> GetUnlockedAbilities() => _unlockedAbilities;

	public const int MaxEquippedRings = 2;

	public bool HasItem(string id) => _collectedItems.Contains(id) || GetItemCount(id) > 0;
	public IReadOnlyCollection<string> GetCollectedItems() => _collectedItems;

	// Stackable items (Item.Stackable) — counted instead of collected once.
	public int GetItemCount(string id) => _itemCounts.GetValueOrDefault(id);
	public IReadOnlyDictionary<string, int> GetItemCounts() => _itemCounts;

	public void AddItemCount(string id, int amount)
	{
		_itemCounts[id] = GetItemCount(id) + amount;
		GameConfig.Instance.Achievements.CheckTriggers();
	}

	// Uses up one of a stackable item; false (and nothing changes) when none are held.
	public bool ConsumeItem(string id)
	{
		int count = GetItemCount(id);
		if (count <= 0)
			return false;

		if (count == 1)
			_itemCounts.Remove(id);
		else
			_itemCounts[id] = count - 1;
		return true;
	}

	// How many of a shop's limited stock of an item have already been bought.
	public int GetShopPurchased(string shopId, string itemId) => _shopPurchases.GetValueOrDefault($"{shopId}|{itemId}");
	public void AddShopPurchase(string shopId, string itemId) => _shopPurchases[$"{shopId}|{itemId}"] = GetShopPurchased(shopId, itemId) + 1;
	public IReadOnlyDictionary<string, int> GetShopPurchases() => _shopPurchases;

	public void CollectItem(string id)
	{
		_collectedItems.Add(id);
		GameConfig.Instance.Achievements.CheckTriggers();
	}

	// Takes an item away for good (the wooden sword once Arthur's replaces it), stackable or not.
	public void RemoveItem(string id)
	{
		_collectedItems.Remove(id);
		_itemCounts.Remove(id);
		_equippedRings.Remove(id);
	}

	public IReadOnlyList<string> GetEquippedRings() => _equippedRings;

	public bool EquipRing(string id)
	{
		if (_equippedRings.Contains(id) || _equippedRings.Count >= MaxEquippedRings)
			return false;

		_equippedRings.Add(id);
		return true;
	}

	public void UnequipRing(string id) => _equippedRings.Remove(id);

	public int GetMaxHealCharges() => _maxHealCharges;

	// Dev menu (F2): set the progression count directly, within the same bounds a load allows.
	public void SetMaxHealCharges(int value) => _maxHealCharges = Mathf.Clamp(value, 1, MaxHealChargeCap);

	public bool UnlockHealCharge()
	{
		if (_maxHealCharges >= MaxHealChargeCap)
			return false;

		_maxHealCharges++;
		return true;
	}

	public void ResetProgressState()
	{
		_defeatedBosses.Clear();
		_defeatedCommonEnemies.Clear();
		_litSavePoints.Clear();
		_visitedScenes.Clear();
		_unlockedAbilities.Clear();
		_collectedItems.Clear();
		_equippedRings.Clear();
		_collectedPickups.Clear();
		_playedCutscenes.Clear();
		_openedGates.Clear();
		_brokenWalls.Clear();
		_itemCounts.Clear();
		_shopPurchases.Clear();
		_shadowUses.Clear();
		_shadowSlotOrder.Clear();
		_maxHealCharges = 1;
		StoryStage = 0;
		Gold = 0;
		Ecos = 0;
		DroppedEcos = 0;
		DroppedEcosScene = "";
		_statLevels.Clear();
		RestoreQuickSlots(null, 0);
		Reputation = 0;
		CompanionRecruited = false;
		SessionCurrentHealth = null;
		SessionHealCharges = null;
		EnemyRandomizerEnabled = false;
		RollNewRandomizerSeed();
		QuestManager.Instance.ResetProgressState();
	}

	// Upgrades an older SaveData in place, one version step at a time, before it's used.
	// No steps exist yet — this is the hook for the day a saved field's meaning changes.
	// Example once needed:
	// if (data.SaveVersion < 2) { ... adjust data for the v1 -> v2 change ... }
	private static void MigrateSaveData(SaveData data)
	{
		data.SaveVersion = CurrentSaveVersion;
	}

	private static string GetPath(int slot) => $"user://savegame_slot_{slot}.json";

	public bool HasSaveFile(int slot) => FileAccess.FileExists(GetPath(slot));

	// A corrupted or partially-written save file (crash mid-write, disk issue, hand-edited
	// JSON) should never crash the game on load — treated the same as "no save file" by every
	// caller instead of letting the exception propagate.
	private static SaveData TryReadSaveFile(int slot)
	{
		try
		{
			using FileAccess file = FileAccess.Open(GetPath(slot), FileAccess.ModeFlags.Read);
			SaveData data = JsonSerializer.Deserialize<SaveData>(file.GetAsText());

			// A save's ScenePath can go stale if the referenced scene was since moved/renamed/
			// removed on disk (e.g. a scenes/world/ reorg) — falling back to the default start
			// scene keeps that the same "never crash on load" contract as the JsonException case
			// below, instead of every caller's ChangeSceneToFile blowing up on a dead path.
			if (data is not null && !ResourceLoader.Exists(data.ScenePath))
			{
				GD.PushError($"Save slot {slot}'s ScenePath '{data.ScenePath}' no longer exists — falling back to the default start scene.");
				data.ScenePath = GameConfig.Instance.DefaultStartScenePath;
				// The saved PositionX/Y belonged to the scene that just vanished — carrying it
				// over would drop the player at those leftover coordinates inside the fallback
				// scene instead, which can land them out of bounds or inside geometry.
				data.PositionX = GameConfig.Instance.DefaultStartPosition.X;
				data.PositionY = GameConfig.Instance.DefaultStartPosition.Y;
			}

			return data;
		}
		catch (JsonException)
		{
			GD.PushError($"Save slot {slot} is corrupted — ignoring it.");
			return null;
		}
	}

	public void SaveGame(int slot, SaveData data)
	{
		data.SaveVersion = CurrentSaveVersion;
		string json = JsonSerializer.Serialize(data);
		using FileAccess file = FileAccess.Open(GetPath(slot), FileAccess.ModeFlags.Write);
		file.StoreString(json);
	}

	public SaveData LoadGame(int slot)
	{
		if (!HasSaveFile(slot))
			return null;

		SaveData data = TryReadSaveFile(slot);
		if (data is null)
			return null;

		PendingLoad = data;
		MigrateSaveData(PendingLoad);
		CurrentCharacterName = PendingLoad.CharacterName;

		_defeatedCommonEnemies.Clear();
		_defeatedBosses.Clear();
		foreach (string bossId in PendingLoad.DefeatedBosses)
			_defeatedBosses.Add(bossId);

		_litSavePoints.Clear();
		foreach (string savePointId in PendingLoad.LitSavePoints)
			_litSavePoints.Add(savePointId);

		_visitedScenes.Clear();
		foreach (string scenePath in PendingLoad.VisitedScenes ?? new())
			_visitedScenes.Add(scenePath);

		_playedCutscenes.Clear();
		foreach (string cutsceneId in PendingLoad.PlayedCutscenes)
			_playedCutscenes.Add(cutsceneId);

		_openedGates.Clear();
		foreach (string gateId in PendingLoad.OpenedGates)
			_openedGates.Add(gateId);

		_brokenWalls.Clear();
		foreach (string wallId in PendingLoad.BrokenWalls)
			_brokenWalls.Add(wallId);

		_itemCounts.Clear();
		if (PendingLoad.ItemCounts is not null)
			foreach (KeyValuePair<string, int> entry in PendingLoad.ItemCounts)
				_itemCounts[entry.Key] = entry.Value;

		_shopPurchases.Clear();
		if (PendingLoad.ShopPurchases is not null)
			foreach (KeyValuePair<string, int> entry in PendingLoad.ShopPurchases)
				_shopPurchases[entry.Key] = entry.Value;

		_unlockedAbilities.Clear();
		foreach (string abilityId in PendingLoad.UnlockedAbilities)
			_unlockedAbilities.Add(abilityId);

		QuestManager.Instance.RestoreState(PendingLoad.ActiveQuests, PendingLoad.CompletedQuests, PendingLoad.QuestProgress);

		_collectedItems.Clear();
		foreach (string itemId in PendingLoad.CollectedItems)
			_collectedItems.Add(itemId);

		_equippedRings.Clear();
		_equippedRings.AddRange(PendingLoad.EquippedRings);

		_collectedPickups.Clear();
		foreach (string pickupId in PendingLoad.CollectedPickups)
			_collectedPickups.Add(pickupId);

		_maxHealCharges = Mathf.Clamp(PendingLoad.MaxHealCharges, 1, MaxHealChargeCap);
		StoryStage = PendingLoad.StoryStage;
		Gold = PendingLoad.Gold;
		_shadowUses.Clear();
		_shadowSlotOrder.Clear();
		if (PendingLoad.ShadowUses is not null)
			foreach (KeyValuePair<string, int> entry in PendingLoad.ShadowUses)
			{
				_shadowUses[entry.Key] = entry.Value;
				_shadowSlotOrder.Add(entry.Key);
			}
		EmitSignal(SignalName.ShadowUsesChanged);
		Reputation = PendingLoad.Reputation;
		CompanionRecruited = PendingLoad.CompanionRecruited;
		EmitSignal(SignalName.GoldChanged, Gold);
		Ecos = PendingLoad.Ecos;
		DroppedEcos = PendingLoad.DroppedEcos;
		DroppedEcosScene = PendingLoad.DroppedEcosScene ?? "";
		DroppedEcosPosition = new Vector2(PendingLoad.DroppedEcosX, PendingLoad.DroppedEcosY);
		_statLevels.Clear();
		if (PendingLoad.StatLevels is not null)
			foreach (KeyValuePair<string, int> entry in PendingLoad.StatLevels)
				_statLevels[entry.Key] = entry.Value;
		EmitSignal(SignalName.EcosChanged, Ecos);
		RestoreQuickSlots(PendingLoad.QuickSlots, PendingLoad.SelectedQuickSlot);
		EnemyRandomizerEnabled = PendingLoad.EnemyRandomizerEnabled;
		RandomizerSeed = PendingLoad.RandomizerSeed;

		return PendingLoad;
	}

	public SaveData PeekSave(int slot)
	{
		if (!HasSaveFile(slot))
			return null;

		PendingLoad = TryReadSaveFile(slot);
		return PendingLoad;
	}

	public string GetCharacterName(int slot)
	{
		if (!HasSaveFile(slot))
			return null;

		return TryReadSaveFile(slot)?.CharacterName;
	}

	public void DeleteSave(int slot)
	{
		if (HasSaveFile(slot))
			DirAccess.RemoveAbsolute(GetPath(slot));
	}

	public void ClearPendingLoad() => PendingLoad = null;

	public int FindMostRecentSlot()
	{
		int bestSlot = -1;
		DateTime bestTime = DateTime.MinValue;

		for (int slot = 0; slot < SlotCount; slot++)
		{
			if (!HasSaveFile(slot))
				continue;

			string globalPath = ProjectSettings.GlobalizePath(GetPath(slot));
			DateTime modifiedTime = System.IO.File.GetLastWriteTimeUtc(globalPath);
			if (modifiedTime > bestTime)
			{
				bestTime = modifiedTime;
				bestSlot = slot;
			}
		}

		return bestSlot;
	}
}
