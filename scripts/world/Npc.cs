using Godot;
using Metroidvania.Quests;
using Metroidvania.Save;
using Metroidvania.Shared;
using Metroidvania.UI;

namespace Metroidvania.World;

public partial class Npc : CharacterBody2D
{
	[Export] public string NpcName = "NPC_DEFAULT_NAME";
	[Export] public string[] DialogueLines = { "NPC_DEFAULT_LINE" };
	[Export] public string[] InProgressDialogueLines = { "NPC_DEFAULT_IN_PROGRESS" };
	[Export] public string[] CompletedDialogueLines = { "NPC_DEFAULT_COMPLETED" };
	// Said on later visits, once the quest was already handed in (empty = repeat CompletedDialogueLines):
	// the thanks and the reward are a one-time moment, not something to hear every time.
	[Export] public string[] AfterCompletedDialogueLines = { };
	[Export] public NpcDialogueStage[] StageDialogues = { };

	// Only meaningful on an ambient NPC (Quest left empty) — takes priority over StageDialogues
	// when the world reputation tier matches and the array isn't empty. Leave either empty to
	// just fall back to the normal story-stage/default line at that tier.
	[Export] public string[] LoveDialogueLines = { };
	[Export] public string[] HateDialogueLines = { };

	// Ambient NPC whose small talk changes once some other quest wraps up (Tobías talks about the
	// frightened wolves after "El carro de Morlok"). Checked after reputation, before story stage.
	[Export] public string AfterQuestId = "";
	[Export] public string[] AfterQuestDialogueLines = { };

	// Small talk that changes once the player holds some item (the villagers after Arthur's sword:
	// the road is closed, Tobías remembers the miners' cave). Checked before the quest logic, so it
	// also overrides a finished quest's after-lines; a still-running quest of this NPC wins.
	[Export] public string AfterItemId = "";
	[Export] public string[] AfterItemDialogueLines = { };

	// Hands GiftItem over the first time the player talks here (once per save) and says GiftLines
	// (Alathea giving her grandfather's hunting horn in Capulino's room).
	[Export] public Metroidvania.Items.Item GiftItem;
	[Export] public string[] GiftLines = { };
	// Gone on later visits once the gift was handed over (she's already off with Capulino).
	[Export] public bool DisappearAfterGift;

	// Handed out when this NPC's Quest is completed by talking to them (the ring back to Capulino).
	[Export] public Metroidvania.Items.Item QuestCompleteGivesItem;
	[Export] public int QuestCompleteGold;

	[Export] public Quest Quest;
	[Export] public bool GrantsOwnObjective = true;
	// Handed to the player the moment this NPC starts its Quest (Arthur's fish for Bram).
	[Export] public Metroidvania.Items.Item QuestStartGivesItem;

	// A stop on someone else's quest (Bram taking Arthur's fish, Garrik handing over the net):
	// while QuestStepQuestId is active and this step isn't done yet, talking here takes
	// QuestStepTakesItem (only if the player has it), gives QuestStepGivesItem and QuestStepGold,
	// adds one progress to that quest and says QuestStepLines — once per save.
	[Export] public string QuestStepQuestId = "";
	[Export] public Metroidvania.Items.Item QuestStepTakesItem;
	[Export] public Metroidvania.Items.Item QuestStepGivesItem;
	[Export] public int QuestStepGold;
	[Export] public string[] QuestStepLines = { };

	// Off for NPCs busy with something in a fixed direction (Garrik at his anvil).
	[Export] public bool FacePlayerEnabled = true;

	// For an NPC that relocates once a quest wraps up (e.g. a rescued villager who leaves the
	// place you found them and turns up back home) -- set one of these on each of the two
	// placements instead of writing a one-off script per NPC that moves around.
	[Export] public string DisappearWhenQuestCompleted = "";
	[Export] public string AppearOnlyWhenQuestCompleted = "";
	// Away while this quest is running (started, not completed): she's out doing her part of it
	// somewhere else (Alathea on BosqueLobos1's watchtower during "El carro de Morlok").
	[Export] public string HideWhileQuestActive = "";
	// Only there once this boss is dead (Alathea turns up in Capulino's room after the spider).
	[Export] public string AppearOnlyWhenBossDefeated = "";

	// For an NPC that can be reached before the boss holding them is dead (a shortcut into their
	// room): while that boss is alive they say these lines instead and the quest logic is skipped
	// entirely, so talking to them can't start or complete it early. Both must be set to apply.
	[Export] public string BossAliveDialogueBossId = "";
	[Export] public string[] BossAliveDialogueLines = { };
	[Export] public float Gravity = 900f;
	[Export] public float ExplosionScale = 1f;
	[Export] public PackedScene ExplosionScene;
	[Export] public float KnockbackDuration = 0.2f;
	[Export] public SpriteFrames CustomSpriteFrames;
	[Export] public float CustomSpriteYOffset = 0f;
	[Export] public Vector2 CustomSpriteScale = new(1.4f, 1.4f);
	[Export] public Vector2 CollisionSize = new(32f, 64f);

	private Node2D _visual;
	private AnimatedSprite2D _characterSprite;
	private Label _interactPrompt;
	private SignoNpc _signo;
	private bool _playerInRange;
	private bool _isDead;
	private string _persistenceId;
	private float _knockbackTimer;
	private Vector2 _knockbackVelocity;

	public override void _Ready()
	{
		_persistenceId = GetPath().ToString();
		if (SaveManager.Instance.IsCommonEnemyDefeated(_persistenceId))
		{
			QueueFree();
			return;
		}

		if (!string.IsNullOrEmpty(DisappearWhenQuestCompleted) && QuestManager.Instance.IsCompleted(DisappearWhenQuestCompleted))
		{
			QueueFree();
			return;
		}

		if (!string.IsNullOrEmpty(AppearOnlyWhenQuestCompleted) && !QuestManager.Instance.IsCompleted(AppearOnlyWhenQuestCompleted))
		{
			QueueFree();
			return;
		}

		if (DisappearAfterGift && GiftItem is not null
			&& SaveManager.Instance.IsPickupCollected($"gift:{GiftItem.Id}:{_persistenceId}"))
		{
			QueueFree();
			return;
		}

		if (!string.IsNullOrEmpty(AppearOnlyWhenBossDefeated) && !SaveManager.Instance.IsBossDefeated(AppearOnlyWhenBossDefeated))
		{
			QueueFree();
			return;
		}

		if (!string.IsNullOrEmpty(HideWhileQuestActive) && QuestManager.Instance.IsActive(HideWhileQuestActive)
			&& !QuestManager.Instance.IsCompleted(HideWhileQuestActive))
		{
			QueueFree();
			return;
		}

		Stats stats = GetNode<Stats>("Stats");
		stats.Died += OnDied;

		StatBar healthBar = GetNode<StatBar>("HealthBar");
		StatBar staminaBar = GetNode<StatBar>("StaminaBar");
		healthBar.Visible = false;
		staminaBar.Visible = false;
		stats.HealthChanged += (current, max) => healthBar.SetRatio((float)current / max);
		stats.StaminaChanged += (current, max) => staminaBar.SetRatio((float)current / max);

		_visual = GetNode<Node2D>("Visual");
		_characterSprite = GetNode<AnimatedSprite2D>("Visual/CharacterSprite");
		if (CustomSpriteFrames is not null)
		{
			_characterSprite.SpriteFrames = CustomSpriteFrames;
			_characterSprite.Play("idle");
			_characterSprite.Scale = CustomSpriteScale;
			_characterSprite.Position += new Vector2(0, CustomSpriteYOffset);
		}

		// Every Npc instance shares this scene's CollisionShape2D resource by default — assigning a
		// fresh RectangleShape2D per instance (instead of editing the shared one in place) keeps
		// differently-sized character packs from resizing each other's hitboxes.
		GetNode<CollisionShape2D>("CollisionShape2D").Shape = new RectangleShape2D { Size = CollisionSize };

		_interactPrompt = GetNode<Label>("InteractPrompt");
		_interactPrompt.Visible = false;

		Area2D interactArea = GetNode<Area2D>("InteractArea");
		interactArea.BodyEntered += OnInteractAreaEntered;
		interactArea.BodyExited += OnInteractAreaExited;

		if (Quest is not null)
			QuestManager.Instance.RegisterQuest(Quest);

		_signo = SignoNpc.Poner(this, _characterSprite, SignoActual, () => _isDead);
	}

	// What the sign over the head should say. Follows the same order as Interact, so the sign never
	// promises something other than what talking would do.
	protected virtual TipoSigno SignoActual()
	{
		if (!string.IsNullOrEmpty(BossAliveDialogueBossId) && BossAliveDialogueLines.Length > 0
			&& !SaveManager.Instance.IsBossDefeated(BossAliveDialogueBossId))
			return SignoDeCharla(BossAliveDialogueLines);
		if (QuestStepPending() && (QuestStepTakesItem is null || SaveManager.Instance.HasItem(QuestStepTakesItem.Id)))
			return TipoSigno.Mision;
		if (GiftItem is not null && !SaveManager.Instance.IsPickupCollected(GiftKey))
			return TipoSigno.Mision;

		bool completed = Quest is not null && QuestManager.Instance.IsCompleted(Quest.Id);
		bool running = Quest is not null && !completed && QuestManager.Instance.IsActive(Quest.Id);
		if (running)
			return QuestManager.Instance.IsObjectiveMet(Quest) ? TipoSigno.Mision : TipoSigno.Ninguno;
		if (!string.IsNullOrEmpty(AfterItemId) && AfterItemDialogueLines.Length > 0 && SaveManager.Instance.HasItem(AfterItemId))
			return SignoDeCharla(AfterItemDialogueLines);
		if (Quest is null)
			return SignoDeCharla(GetCurrentDialogueLines());
		return completed ? TipoSigno.Ninguno : TipoSigno.Mision;
	}

	// Comments are only flagged until heard; new lines (story moves on) light the sign again.
	protected TipoSigno SignoDeCharla(string[] lines) =>
		lines.Length == 0 || SaveManager.Instance.IsPickupCollected(HeardKey(lines)) ? TipoSigno.Ninguno : TipoSigno.Charla;

	protected void MarcarOida(string[] lines)
	{
		if (lines.Length > 0)
			SaveManager.Instance.MarkPickupCollected(HeardKey(lines));
	}

	private string HeardKey(string[] lines) => $"oido:{_persistenceId}:{lines[0]}";

	private void Decir(string[] lines)
	{
		MarcarOida(lines);
		DialogueBox.Instance.Show(NpcName, lines, null, this);
	}

	public override void _PhysicsProcess(double delta)
	{
		if (_isDead)
			return;

		// The sign over the head already says "talk to me": the key prompt is only for those without one.
		_interactPrompt.Visible = _playerInRange && _signo.Tipo == TipoSigno.Ninguno && !DialogueBox.Instance.IsOpen;

		Vector2 velocity = Velocity;

		if (_knockbackTimer > 0)
		{
			_knockbackTimer -= (float)delta;
			velocity.X = _knockbackVelocity.X;
			velocity.Y = IsOnFloor() ? 0 : velocity.Y + Gravity * (float)delta;
		}
		else
		{
			velocity.X = CinematicControl ? CinematicVelocityX : 0;
			velocity.Y = IsOnFloor() ? 0 : velocity.Y + Gravity * (float)delta;
		}

		Velocity = velocity;
		MoveAndSlide();

		if (!CinematicControl && FacePlayerEnabled)
			FacePlayer();
	}

	// A Cinematic drives this NPC: it walks at CinematicVelocityX and faces wherever it's told,
	// instead of standing still and tracking the player.
	public bool CinematicControl { get; set; }
	public float CinematicVelocityX { get; set; }

	private void FacePlayer()
	{
		if (_visual is null)
			return;
		if (GetTree().GetFirstNodeInGroup("player") is not Node2D player)
			return;

		float facingX = player.GlobalPosition.X - GlobalPosition.X;
		if (Mathf.Abs(facingX) > 0.01f)
			_visual.Scale = new Vector2(facingX >= 0 ? 1 : -1, 1);
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (_isDead || !_playerInRange || DialogueBox.Instance.IsOpen || Cinematic.Playing)
			return;

		if (@event.IsActionPressed("interact"))
		{
			Interact();
			GetViewport().SetInputAsHandled();
		}
	}

	private void OnInteractAreaEntered(Node2D body)
	{
		if (!body.IsInGroup("player"))
			return;

		_playerInRange = true;
	}

	private void OnInteractAreaExited(Node2D body)
	{
		if (!body.IsInGroup("player"))
			return;

		_playerInRange = false;
		_interactPrompt.Visible = false;
	}

	protected virtual void Interact()
	{
		if (!string.IsNullOrEmpty(BossAliveDialogueBossId) && BossAliveDialogueLines.Length > 0
			&& !SaveManager.Instance.IsBossDefeated(BossAliveDialogueBossId))
		{
			Decir(BossAliveDialogueLines);
			return;
		}

		if (TryQuestStep())
			return;

		if (TryGift())
			return;

		bool questRunning = Quest is not null && QuestManager.Instance.IsActive(Quest.Id)
			&& !QuestManager.Instance.IsCompleted(Quest.Id);
		if (!questRunning && !string.IsNullOrEmpty(AfterItemId) && AfterItemDialogueLines.Length > 0
			&& SaveManager.Instance.HasItem(AfterItemId))
		{
			Decir(AfterItemDialogueLines);
			return;
		}

		if (Quest is null)
		{
			Decir(GetCurrentDialogueLines());
			return;
		}

		if (QuestManager.Instance.IsCompleted(Quest.Id))
		{
			Decir(AfterCompletedDialogueLines.Length > 0 ? AfterCompletedDialogueLines : CompletedDialogueLines);
			return;
		}

		if (QuestManager.Instance.IsActive(Quest.Id))
		{
			if (QuestManager.Instance.IsObjectiveMet(Quest))
			{
				CompleteOwnQuest();
				Decir(CompletedDialogueLines);
			}
			else
			{
				Decir(InProgressDialogueLines);
			}

			return;
		}

		QuestManager.Instance.StartQuest(Quest);
		if (QuestStartGivesItem is not null)
			GetPlayerInventory()?.CollectItem(QuestStartGivesItem);
		if (GrantsOwnObjective)
			QuestManager.Instance.AddProgress(Quest.Id);

		if (QuestManager.Instance.IsObjectiveMet(Quest))
		{
			CompleteOwnQuest();
			Decir(CompletedDialogueLines);
		}
		else
		{
			Decir(DialogueLines);
		}
	}

	private void CompleteOwnQuest()
	{
		QuestManager.Instance.CompleteQuest(Quest.Id);
		if (QuestCompleteGivesItem is not null)
			GetPlayerInventory()?.CollectItem(QuestCompleteGivesItem);
		if (QuestCompleteGold > 0)
			SaveManager.Instance.AddGold(QuestCompleteGold);
	}

	private bool TryGift()
	{
		if (GiftItem is null)
			return false;
		if (SaveManager.Instance.IsPickupCollected(GiftKey))
			return false;
		GetPlayerInventory()?.CollectItem(GiftItem);
		SaveManager.Instance.MarkPickupCollected(GiftKey);
		if (GiftItem.Type == Metroidvania.Items.ItemType.Consumable)
			SaveManager.Instance.AssignQuickSlot(GiftItem.Id);
		Decir(GiftLines);
		return true;
	}

	private Metroidvania.Items.PlayerInventory GetPlayerInventory() =>
		(GetTree().GetFirstNodeInGroup("player") as Node)?.GetNodeOrNull<Metroidvania.Items.PlayerInventory>("Inventory");

	private string GiftKey => $"gift:{GiftItem.Id}:{_persistenceId}";
	private string QuestStepKey => $"queststep:{QuestStepQuestId}:{_persistenceId}";

	private bool QuestStepPending() => !string.IsNullOrEmpty(QuestStepQuestId)
		&& QuestManager.Instance.IsActive(QuestStepQuestId) && !SaveManager.Instance.IsPickupCollected(QuestStepKey);

	private bool TryQuestStep()
	{
		if (!QuestStepPending())
			return false;
		if (QuestStepTakesItem is not null && !TakeQuestStepItem(QuestStepTakesItem))
			return false;

		if (QuestStepGivesItem is not null)
			GetPlayerInventory()?.CollectItem(QuestStepGivesItem);
		if (QuestStepGold > 0)
			SaveManager.Instance.AddGold(QuestStepGold);
		SaveManager.Instance.MarkPickupCollected(QuestStepKey);
		QuestManager.Instance.AddProgress(QuestStepQuestId);
		Decir(QuestStepLines);
		return true;
	}

	// ConsumeItem only counts stackables (Bram's fish); a one-off item like Arthur's net is
	// collected once, so it's checked with HasItem and taken with RemoveItem instead.
	private static bool TakeQuestStepItem(Metroidvania.Items.Item item)
	{
		if (item.Stackable)
			return SaveManager.Instance.ConsumeItem(item.Id);
		if (!SaveManager.Instance.HasItem(item.Id))
			return false;
		SaveManager.Instance.RemoveItem(item.Id);
		return true;
	}

	private string[] GetCurrentDialogueLines()
	{
		ReputationTier tier = SaveManager.Instance.GetReputationTier();
		if (tier == ReputationTier.Love && LoveDialogueLines.Length > 0)
			return LoveDialogueLines;
		if (tier == ReputationTier.Hate && HateDialogueLines.Length > 0)
			return HateDialogueLines;

		if (!string.IsNullOrEmpty(AfterQuestId) && AfterQuestDialogueLines.Length > 0
			&& QuestManager.Instance.IsCompleted(AfterQuestId))
			return AfterQuestDialogueLines;

		if (StageDialogues is null || StageDialogues.Length == 0)
			return DialogueLines;

		int currentStage = SaveManager.Instance.StoryStage;
		NpcDialogueStage best = null;

		foreach (NpcDialogueStage stage in StageDialogues)
		{
			if (stage.MinStage <= currentStage && (best is null || stage.MinStage > best.MinStage))
				best = stage;
		}

		return best?.Lines ?? DialogueLines;
	}

	public void ApplyKnockback(Vector2 direction, float force)
	{
		_knockbackVelocity = direction * force;
		_knockbackTimer = KnockbackDuration;
	}

	private void OnDied()
	{
		_isDead = true;
		_interactPrompt.Visible = false;
		SaveManager.Instance.MarkCommonEnemyDefeated(_persistenceId);

		// Reputation only reacts to ambient NPCs — killing a quest giver has its own
		// consequences (the quest itself breaks) without also souring the whole world.
		if (Quest is null)
			SaveManager.Instance.AddReputation(-GameConfig.ReputationPerNpcKilled);

		if (ExplosionScene is not null)
		{
			Node explosionNode = ExplosionScene.Instantiate();
			if (explosionNode is Explosion explosion)
				explosion.TargetScale = ExplosionScale;

			GetTree().CurrentScene.AddChild(explosionNode);
			((Node2D)explosionNode).GlobalPosition = GlobalPosition;
		}

		QueueFree();
	}
}
