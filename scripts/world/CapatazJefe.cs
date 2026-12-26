using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Metroidvania.Player;
using Metroidvania.Save;
using Metroidvania.Shared;

namespace Metroidvania.World;

// El Capataz, first boss of the new mine (MinaN10), with his war dog Roberto. Built 2026-12-11 from
// the user's design: a huge armoured bandit (Roberto from Sekiro is the reference; the dog is the
// one called Roberto), two health bars, untouchable in armour while the dog lives, and killing the
// dog makes him rip the armour off for a hard phase two (Bui stripping his armour against Hiei).
// Its own class (boss-uniqueness rule).
//  * Entrance (Diseno/Cinematicas.md, "El Capataz y Roberto"): he's sitting on his crate eating an
//    apple, Roberto asleep at his feet. Wide shot, Delfrad walks in, a crunch, close-up, a second
//    bite held in silence (he doesn't even look), "Psst... Roberto.", the dog wakes and growls (the drums
//    come in low), he tosses the core and stands, the battle cry, name, fight. Seen once per save;
//    after that a short version without lines or held control.
//  * Phase one (armour): every hit bounces off with sparks while Roberto lives (Stats interceptor).
//  * Phase two (Roberto dead, user's direction 2026-12-11): he screams "¡ROBERTOOOO!" with the
//    greatsword raised, drives it into the floor, rips off the helmet and the plates, and fights the
//    rest bare-fisted (bald, faceless, leather, red tail, iron gauntlets). The sword and the armour
//    stay in the room. Faster and closer: the double-fist hammer and the low iron hook.
//    Phase-two set (user, 2026-12-11; "este enemigo es un puntapié de lo que se viene"): every
//    double-fist hammer cracks the floor open and white lightning runs out along it and back in, in
//    accordion (OlaRayos), with him held down on his fists until it closes; the meteor (leaps out of
//    the top of the screen, a marker on the floor follows you, he comes down on it like a rock: same
//    lightning); and the shadow clone (he stands concentrating while a black copy of him with his
//    aura round the edge hunts you, the player's own shadow power turned on them; hit him to break it).
//  * Moves: PROVISIONAL (phase one only has the overhead slam). The real moveset is to be designed
//    with the user.
// The crate is a separate sprite left in the room (the cinematic frames have it baked in at the
// same spot, so the swap to the fight sprites doesn't pop).
public partial class CapatazJefe : Enemy, IJefeConCompanero
{
	[ExportGroup("Escena")]
	[Export] public NodePath RobertoPath;
	[Export] public Texture2D CajonTexture;
	[Export] public float SpriteScale = 1.2f;
	[Export] public AudioStream BossMusic;
	[Export] public float MusicVolumeDb = -6f;
	// The fight loops from here, not from the quiet intro the cinematic uses.
	[Export] public float MusicLoopOffset = 44f;
	// Optional sounds (Sonidos/<SonidosCategory>/...): "Mordisco", "Masticar". Silent until the files exist.
	[Export] public string SonidosCategory = "Voice/Capataz";

	[ExportGroup("Entrada")]
	[Export] public float EntranceRange = 720f;
	[Export] public float PlayerStopDistance = 430f;
	[Export] public string EntranceCinematicId = "cine_capataz_entrada";
	[Export] public string SpeakerKey = "NPC_CAPATAZ_NAME";
	[Export] public string[] EntranceLines = { "CIN_CAPATAZ_1" };
	[Export] public float AwakeDetectionRange = 3000f;
	// Where the camera looks (facing right; mirrored with him). Face for the close-up, a bit ahead of
	// him for look room; chest for the wide and medium shots.
	[Export] public Vector2 FocoCara = new(30f, -150f);
	[Export] public Vector2 FocoCuerpo = new(20f, -100f);

	[ExportGroup("Golpe (provisional)")]
	[Export] public float AttackRange = 175f;
	[Export] public float EngageDistance = 150f;
	[Export] public float AttackCooldown = 1.4f;
	// Frames of the 20-frame slam: wind-up 0-7 (the tell), swing 8-9, blade down 10-13, recovery 14-19.
	[Export] public float WindUpFps = 11f;
	[Export] public float SwingFps = 20f;
	[Export] public float RecoveryFps = 12f;
	// Measured off the sheet: the blade reaches ~150 px past his feet at scale 1.
	[Export] public float SlamReach = 150f;
	[Export] public float SlamHeight = 120f;
	[Export] public float ImpactShake = 7f;

	// Phase one (user, 2026-12-11): each armoured slam shakes the mine and stalactites come down in
	// a pattern that cycles, so it can be learned: even slots, odd slots (last time's safe spots are
	// now the dangerous ones), then a cascade of three from the player's spot outwards, away from him. The ceiling is
	// above the screen, so grit trickles down over each landing spot as the warning. Never right next to
	// him; they do hit Roberto (luring the dog under one is fair play) and break on the planks.
	[ExportGroup("Estalactitas (fase 1)")]
	[Export] public Texture2D[] EstalactitaTexturas = { };
	[Export] public float EstalactitaDesde = 480f;
	[Export] public float EstalactitaHasta = 1376f;
	[Export] public float EstalactitaPaso = 96f;
	[Export] public float EstalactitaAviso = 0.8f;
	[Export] public int EstalactitaDanio = 18;
	[Export] public float EstalactitaLejosDelJefe = 110f;
	[Export] public float EstalactitaCascada = 0.18f;
	[Export] public Color EstalactitaRoca = new(0.36f, 0.3f, 0.28f, 1f);
	[Export] public Color EstalactitaSombra = new(0.14f, 0.12f, 0.13f, 1f);
	[Export] public Color EstalactitaBrillo = new(0.76f, 0.65f, 0.58f, 1f);

	[ExportGroup("Fase 2")]
	[Export] public float PhaseTwoSpeedScale = 2.6f;
	[Export] public float PhaseTwoTempo = 1.35f;
	[Export] public float PhaseTwoCooldownScale = 0.6f;
	// Left in the room after the transformation (same canvas and spot as his sprite).
	[Export] public Texture2D EspadonClavadoTexture;
	[Export] public Texture2D ChatarraTexture;
	// The power the armour was holding in (Bui's battle aura, the user's reference): a neon copy of
	// his silhouette behind him, breathing, afterimages when he runs or strikes, and light around him.
	[Export] public Color AuraColor = new(1f, 0.36f, 0.12f, 1f);
	[Export] public float AuraIntensity = 1.5f;
	[Export] public float AuraAfterimageEvery = 0.07f;
	// He jumps after the player onto a plank (and drops back down through it when the player leaves).
	[Export] public float SaltoRango = 330f;
	[Export] public float SaltoAltoMinimo = 50f;
	[Export] public float SaltoMargen = 60f;
	[Export] public float SaltoCooldown = 1.2f;
	// Sprints: past this distance he commits to a charge, speeding up to SprintSpeed and sliding
	// to a stop (the user found the short stop-start runs odd).
	[Export] public float SprintDesde = 200f;
	[Export] public float SprintSpeed = 340f;
	[Export] public float SprintAceleracion = 900f;
	[Export] public float SprintFrenado = 1300f;
	// run2 plays at its own fps at this speed; faster or slower scales it.
	[Export] public float RunReferenceSpeed = 240f;
	[Export] public string GritoKey = "CIN_CAPATAZ_ROBERTO";
	// His drop: the first shadow spell, the Coraza, useless until the bandit leader's bracelet
	// (author, 2026-12-15).
	[Export] public Metroidvania.Items.Item CorazaDrop = GD.Load<Metroidvania.Items.Item>("res://resources/items/coraza_sombra.tres");
	[Export] public PackedScene PickupScene = GD.Load<PackedScene>("res://scenes/world/ItemPickup.tscn");
	// Delfrad's reactions (user, 2026-12-11): at the start of the fight, and when the aura lights.
	[Export] public string FraseEnormeKey = "PENSAR_CAPATAZ_ENORME";
	[Export] public float FraseEnormeDelay = 1.4f;
	[Export] public string FraseAuraKey = "PENSAR_CAPATAZ_AURA";
	[Export] public float FraseAuraDelay = 0.6f;
	[Export] public float GritoSeconds = 1.8f;
	// Bare fists: shorter reach than the sword, so he closes in more.
	[Export] public float PunchAttackRange = 110f;
	[Export] public float PunchEngageDistance = 95f;
	// Measured off the sheets (scale 1.2 already applied, from his origin): the hammer covers the
	// floor from just behind him to ~115 ahead; the low hook bends down to knee height, 30-100 ahead
	// (a chest-height straight went over Delfrad's head: he's that big).
	[Export] public Vector2 MartilloHitbox = new(135f, 90f);
	[Export] public float MartilloCentroX = 48f;
	[Export] public Vector2 GanchoHitbox = new(75f, 100f);
	[Export] public Vector2 GanchoCentro = new(62f, -50f);
	[Export] public float GanchoWindUpFps = 10f;
	[Export(PropertyHint.Range, "0,1")] public float GanchoChance = 0.5f;

	[ExportGroup("Fase 2: rayos, meteorito y clon")]
	// The lightning (OlaRayos): damage = AttackPower x this, minus the player's defence.
	[Export] public float RayoDanio = 0.8f;
	[Export] public Color RayoColor = new(0.66f, 0.76f, 1f, 1f);
	[Export] public float MeteoroCooldown = 11f;
	[Export] public float MeteoroPrimero = 6f;
	// Only from this far: it's how he closes on a player who keeps away.
	[Export] public float MeteoroDesde = 170f;
	[Export] public float MeteoroAviso = 1.0f;
	// The marker follows the player for this part of the warning, then stays put.
	[Export(PropertyHint.Range, "0,1")] public float MeteoroSigue = 0.6f;
	[Export] public float MeteoroCaida = 0.14f;
	[Export] public float MeteoroDanio = 1.3f;
	[Export] public float MeteoroCaeLargo = 1.4f;
	[Export] public float ClonCooldown = 16f;
	[Export] public float ClonPrimero = 12f;
	[Export] public float ClonDuracion = 6f;
	[Export] public int ClonAtaques = 5;
	// Whatever he does next waits at least this long after a meteor or a clone.
	[Export] public float GrandesSeparacion = 4f;

	// Last stand (user, 2026-12-15; reworked 2026-12-21): at this fraction of his health he screams
	// for Roberto again and goes into a trance with RombosFinal diamonds over his head, Roberto's
	// shadow hunting the player (his own clone no longer joins: both at once was unfair). He can't be
	// hurt; every hit breaks a diamond. With the last one the trance breaks, the dog's shadow comes
	// apart and he drops to his knees, open to be finished off. He grieves the dog in between.
	// Damage can't take him past the threshold before it starts, so a big hit can't skip it.
	[ExportGroup("Fase final")]
	[Export(PropertyHint.Range, "0,0.5")] public float FaseFinalUmbral = 0.1f;
	[Export] public float GritoFinalSeconds = 2.2f;
	[Export] public float FaseFinalAura = 2.8f;
	[Export] public float SombraPerroDanio = 0.7f;
	[Export] public int RombosFinal = 4;
	[Export] public float RombosAltura = 205f;
	// His only last-stand line (user, 2026-12-21), when he falls: he calls the dog and its shadow comes
	// to lie down at his side, crying. The rest of the trance is silent.
	[Export] public string LineaDerrota = "BARK_CAPATAZ_DERROTA";
	[Export] public float LineaDerrotaSegundos = 3f;
	[Export] public float PerroEchadoDistancia = 85f;
	// How long they stay there (him darkened, the dog crying) before both fade out.
	[Export] public float DueloSegundos = 4.5f;
	// How hard a landed punch shoves the player (the sword used 250).
	[Export] public float EmpujePunos = 520f;

	public Enemy Companero => _roberto;

	private RobertoPerro _roberto;
	private Sprite2D _cajon;
	private Hitbox _slam;
	private RectangleShape2D _slamShape;
	private MusicCrossfader _music;
	private readonly RandomNumberGenerator _rng = new();
	private bool _sitting = true;
	private bool _entering;
	private bool _busy = true;
	private bool _armoured = true;
	private bool _phaseTwo;
	private float _cooldown;
	private float _baseMoveSpeed;
	private int _abortSerial;
	private int _slamCount;
	// Soft glow: a few neon copies, each a bit bigger and fainter (one sharp copy read as a misprint).
	private AnimatedSprite2D[] _aura;
	private static readonly float[] AuraGrow = { 0.012f, 0.026f, 0.042f };
	private static readonly float[] AuraAlpha = { 0.30f, 0.16f, 0.07f };
	private PointLight2D _auraLight;
	private float _auraTime;
	private float _afterimageTimer;
	// Feet are this far below the sprite's centre (canvas 256 tall, feet at 250, scale applied):
	// the aura grows from the feet, not from the middle.
	private const float FeetBelowCentre = 122f;
	private bool _airborne;
	private bool _sprinting;
	private float _jumpCooldown;
	private float _meteoroCd;
	private float _clonCd;
	private bool _sinFisica;
	private bool _concentrado;
	private bool _concentracionRota;
	private SombraCapataz _clon;
	private SombraRoberto _sombraPerro;
	private bool _faseFinal;
	private bool _faseFinalPendiente;
	private int _umbralFinalHp;
	private bool _enTranceFinal;
	private int _rombos;
	private ulong _rombosCdMsec;
	private Node2D _rombosVisual;
	// Aura boost while he concentrates (1 = normal).
	private float _auraRefuerzo = 1f;

	public override void _Ready()
	{
		base._Ready();
		if (IsQueuedForRemoval)
			return;
		_rng.Randomize();
		_baseMoveSpeed = MoveSpeed;
		_roberto = RobertoPath is null || RobertoPath.IsEmpty ? null : GetNodeOrNull<RobertoPerro>(RobertoPath);
		if (_roberto is not null)
			_roberto.Muerto += () => _ = TearArmourOff();
		else
			_armoured = false;

		_slamShape = new RectangleShape2D { Size = new Vector2(SlamReach * SpriteScale, SlamHeight) };
		_slam = new Hitbox { Name = "EspadonHitbox", CollisionLayer = 0, CollisionMask = 2 };
		_slam.AddChild(new CollisionShape2D { Name = "CollisionShape2D", Shape = _slamShape, Disabled = true });
		AddChild(_slam);
		// The fists hit like a truck (TearArmourOff raises the shove); the sword's slam keeps the old one.
		GolpePesado.Conectar(_slam, () => _phaseTwo, EmpujePunos);
		_slam.KnockbackForce = 250f;

		// Camera focus points (Visual-space, so they flip with him and keep the look room on the
		// side he faces): the cinematic must never aim at his origin, which is at his feet.
		Visual.AddChild(new Marker2D { Name = "FocoCara", Position = FocoCara });
		Visual.AddChild(new Marker2D { Name = "FocoCuerpo", Position = FocoCuerpo });
		Stats.IncomingHitInterceptor = ArmourBlocks;
		Stats.HitTaken += _ => RomperConcentracion();
		Stats.HealthChanged += (actual, _) =>
		{
			if (_phaseTwo && !_faseFinal && _umbralFinalHp > 0 && actual <= _umbralFinalHp)
				_faseFinalPendiente = true;
		};
		Stats.ExternalInvulnerable = true;
		Callable.From(PlaceCrate).CallDeferred();
		Sprite?.Play("comer");
	}

	// The crate stays in the room when he gets up: same texture canvas and transform as his sprite,
	// parented to the room so it doesn't follow him.
	private void PlaceCrate()
	{
		if (CajonTexture is null || Sprite is null || !IsInsideTree())
			return;
		_cajon = new Sprite2D
		{
			Name = "CajonCapataz",
			Texture = CajonTexture,
			// Mirrored with him if he starts facing left (OrientacionInicial).
			Scale = new Vector2(Sprite.Scale.X * Visual.Scale.X, Sprite.Scale.Y),
			ZIndex = ZIndex - 1,
		};
		GetParent().AddChild(_cajon);
		_cajon.GlobalPosition = Sprite.GlobalPosition;
	}

	protected override bool IsDefeated() => SaveManager.Instance.IsBossDefeated(PersistenceId);
	protected override bool ContactDamageEnabled => false;
	protected override bool CanTurnToFacePlayer => !_busy;
	protected override bool CanChase => !_sitting;

	// ── Armour ──────────────────────────────────────────────────────────────────────────────

	private bool ArmourBlocks()
	{
		if (Enemy.DealingContactDamage)
			return false;
		// Last-stand trance: every hit breaks a diamond instead of taking health.
		if (_enTranceFinal)
		{
			RomperRombo();
			return true;
		}
		if (!_armoured)
			return false;
		var player = PlayerReads.Find(this);
		Sfx.PlayAt(this, "Combat/Sword", "Sword Blocked", 2000f);
		Sparks(GlobalPosition + new Vector2(player is not null && player.GlobalPosition.X < GlobalPosition.X ? -30f : 30f, -110f));
		if (player is not null && Mathf.Abs(player.GlobalPosition.X - GlobalPosition.X) < 220f)
		{
			float dir = Mathf.Sign(player.GlobalPosition.X - GlobalPosition.X);
			player.ApplyKnockback(new Vector2(dir == 0f ? -1f : dir, 0f), 140f);
		}
		return true;
	}

	// ── Entrance ────────────────────────────────────────────────────────────────────────────

	private async Task Entrance(Metroidvania.Player.Player player)
	{
		_entering = true;
		bool seen = !string.IsNullOrEmpty(EntranceCinematicId) && SaveManager.Instance.IsCutscenePlayed(EntranceCinematicId);
		if (seen)
		{
			// Back after dying: no lines, no held control. Up, the dog with him, fight.
			StartMusic();
			_ = _roberto?.Despertar();
			await StandUp(2f);
			StartFight(showName: false);
			return;
		}

		float side = Mathf.Sign(player.GlobalPosition.X - GlobalPosition.X);
		if (side == 0f)
			side = -1f;
		var scene = new Cinematic { Name = "EntradaCapataz", PlayOnce = true, PersistenceId = EntranceCinematicId };
		AddChild(scene);
		NodePath face = scene.GetPathTo(Visual.GetNode("FocoCara"));
		NodePath self = scene.GetPathTo(Visual.GetNode("FocoCuerpo"));
		NodePath dog = _roberto?.GetNodeOrNull("Visual/Foco") is { } dogFocus ? scene.GetPathTo(dogFocus) : self;
		// Wide: where we are and who's here. He's eating, the dog asleep; mine ambience only.
		scene.Steps.Add(new StepCamera { Target = self, Weight = 0.5f, Zoom = 0.85f, WaitSeconds = 1.4f });
		scene.Steps.Add(new StepMove { TargetX = GlobalPosition.X + side * PlayerStopDistance, Speed = 80f });
		// The crunch. He doesn't look up.
		scene.Steps.Add(new StepCode { Action = () => { Bite(); return Task.CompletedTask; } });
		scene.Steps.Add(new StepWait { Seconds = 1.1f });
		// Close-up: a second bite, slow, and the silence held (the contempt is the whole scene).
		scene.Steps.Add(new StepCamera { Target = face, Weight = 1f, Zoom = 1.6f, WaitSeconds = 0.6f });
		scene.Steps.Add(new StepCode { Action = () => { Bite(); return Task.CompletedTask; } });
		scene.Steps.Add(new StepWait { Seconds = 1.5f });
		scene.Steps.Add(new StepSay { SpeakerKeys = new[] { SpeakerKey }, LineKeys = EntranceLines, ExtraPauses = new[] { 0.6f } });
		// Reaction shot on the dog: it wakes and growls; the drums come in low, before the big moment.
		scene.Steps.Add(new StepCode { Action = () => { StartMusic(); _ = _roberto?.Despertar(); return Task.CompletedTask; } });
		scene.Steps.Add(new StepCamera { Target = dog, Weight = 1f, Zoom = 1.25f, WaitSeconds = 1.4f });
		// Medium on both: he tosses the core and gets up, then the battle cry.
		// Aimed at his face, not his chest, and wider: standing with the sword overhead he's ~210 px
		// tall and the letterbox eats the top of the frame (checked in render_cinematica, 2026-12-11).
		scene.Steps.Add(new StepCamera { Target = face, Weight = 0.5f, Zoom = 0.95f, WaitSeconds = 0.3f });
		scene.Steps.Add(new StepCode { Action = () => StandUp(1f) });
		scene.Steps.Add(new StepCode { Action = BattleCry });
		scene.Steps.Add(new StepCode { Action = () => { StartFight(showName: true); return Task.CompletedTask; } });
		scene.Steps.Add(new StepCamera { WaitSeconds = 0.4f });
		await scene.Play();
		if (IsInstanceValid(scene))
			scene.QueueFree();
		// Skipped: StepCode.Skip doesn't wait for the stand-up — make sure he's on his feet.
		if (IsInstanceValid(this) && _sitting)
		{
			_sitting = false;
			Sprite?.Play("idle");
			_roberto?.Pelear();
		}
	}

	private void SoltarCoraza()
	{
		if (CorazaDrop is null || PickupScene is null || SaveManager.Instance.HasItem(CorazaDrop.Id))
			return;
		var pickup = PickupScene.Instantiate<ItemPickup>();
		pickup.Item = CorazaDrop;
		GetParent()?.AddChild(pickup);
		pickup.GlobalPosition = GlobalPosition + new Vector2(0f, -16f);
	}

	private void Bite() => Sfx.PlayIfExistsAt(this, SonidosCategory, "Mordisco", 1600f);

	// Tosses the core and stands (levantarse), at `tempo` × normal speed.
	private async Task StandUp(float tempo)
	{
		if (Sprite is null)
			return;
		Sprite.SpeedScale = tempo;
		Sprite.Play("levantarse");
		await ToSignal(Sprite, AnimatedSprite2D.SignalName.AnimationFinished);
		if (!IsInstanceValid(this))
			return;
		Sprite.SpeedScale = 1f;
		_sitting = false;
		Sprite.Play("idle");
	}

	// Sword up, fist up, the roar: the room shakes on the peak of it.
	private async Task BattleCry()
	{
		if (Sprite is null)
			return;
		Sprite.Play("grito");
		var player = PlayerReads.Find(this);
		bool shook = false;
		while (IsInstanceValid(this) && Sprite.Animation == "grito" && Sprite.IsPlaying())
		{
			if (!shook && Sprite.Frame >= 6)
			{
				shook = true;
				player?.ShakeCamera(6f, 0.9f);
				Sfx.PlayIfExistsAt(this, VoiceCategory, "Ataque", 2400f);
				Dust(GlobalPosition, 1.4f);
			}
			await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
		}
		if (!IsInstanceValid(this))
			return;
		await ToSignal(GetTree().CreateTimer(0.35f), SceneTreeTimer.SignalName.Timeout);
		if (IsInstanceValid(this))
			Sprite.Play("idle");
	}

	private void StartMusic()
	{
		if (BossMusic is null || _music is not null)
			return;
		if (BossMusic is AudioStreamMP3 mp3)
		{
			mp3.Loop = true;
			mp3.LoopOffset = MusicLoopOffset;
		}
		_music = new MusicCrossfader { Name = "MusicaJefe", VolumeDb = MusicVolumeDb };
		AddChild(_music);
		_music.Play(BossMusic, 0.6f);
	}

	private void StartFight(bool showName)
	{
		if (IsInGroup("boss"))
			return;
		_sitting = false;
		StartMusic();
		AddToGroup("boss");
		DetectionRange = AwakeDetectionRange;
		// The armour is what protects him now (the interceptor), not invulnerability.
		Stats.ExternalInvulnerable = false;
		if (showName && !string.IsNullOrEmpty(BossNameKey))
			Metroidvania.UI.ZoneTitle.Instance?.Show(TranslationServer.Translate(BossNameKey));
		_roberto?.Pelear();
		_cooldown = 1.0f;
		_busy = false;
		DelfradDice(FraseEnormeKey, FraseEnormeDelay);
	}

	private void DelfradDice(string key, float delay)
	{
		if (string.IsNullOrEmpty(key))
			return;
		GetTree().CreateTimer(delay).Timeout += () =>
		{
			if (IsInstanceValid(this) && !IsQueuedForRemoval && PlayerReads.Find(this) is { } player)
				player.SayThought(new[] { key }, ignoreCooldown: true);
		};
	}

	// ── AI ──────────────────────────────────────────────────────────────────────────────────

	public override void _PhysicsProcess(double delta)
	{
		if (IsQueuedForRemoval)
			return;
		_cooldown -= (float)delta;
		_jumpCooldown -= (float)delta;
		if (_phaseTwo && !_busy)
		{
			_meteoroCd -= (float)delta;
			_clonCd -= (float)delta;
		}
		if (_sinFisica)
			return;
		if (_busy && !_sitting)
		{
			Vector2 v = Velocity;
			if (!_airborne)
				v.X = Mathf.MoveToward(v.X, 0f, 2000f * (float)delta);
			v.Y = IsOnFloor() && v.Y >= 0f ? 0f : v.Y + Gravity * (float)delta;
			Velocity = v;
			MoveAndSlide();
			return;
		}
		if (_sitting)
		{
			if (!_entering && PlayerReads.Find(this) is { } p
				&& Mathf.Abs(p.GlobalPosition.X - GlobalPosition.X) <= EntranceRange && p.IsOnFloor())
				_ = Entrance(p);
			return;
		}
		// He lets the move in hand finish, then goes into the last stand.
		if (_faseFinalPendiente && IsOnFloor())
		{
			_ = FaseFinal();
			return;
		}
		base._PhysicsProcess(delta);
		if (!PlayerDetected || !IsOnFloor())
			return;
		var player = PlayerReads.Find(this);
		if (player is null)
			return;
		float distance = Mathf.Abs(player.GlobalPosition.X - GlobalPosition.X);
		if (_phaseTwo && _jumpCooldown <= 0f && TryJumpOrDrop(player))
			return;
		if (_cooldown > 0f)
			return;
		if (!_phaseTwo)
		{
			if (distance <= AttackRange)
				_ = Slam();
		}
		else if (_clonCd <= 0f && player is Metroidvania.Player.Player)
			_ = Clon();
		else if (_meteoroCd <= 0f && distance >= MeteoroDesde && player is Metroidvania.Player.Player target)
			_ = Meteoro(target);
		else if (distance <= PunchAttackRange)
		{
			if (_rng.Randf() < GanchoChance)
				_ = Gancho();
			else
				_ = Martillazo();
		}
	}

	protected override float ComputeMoveX(Node2D player, float distanceX, float currentVelocityX, double delta)
	{
		if (_busy || _sitting)
			return 0f;
		float toward = Mathf.Sign(distanceX);
		float engage = _phaseTwo ? PunchEngageDistance : EngageDistance;
		float dt = (float)delta;
		if (_phaseTwo)
		{
			float far = Mathf.Abs(distanceX);
			if (far > SprintDesde)
				_sprinting = true;
			else if (far <= engage)
				_sprinting = false;
			if (far > engage && CanStepTo(toward))
			{
				float target = toward * (_sprinting ? SprintSpeed : MoveSpeed);
				return Mathf.MoveToward(currentVelocityX, target, SprintAceleracion * dt);
			}
			// Slides to a stop: a charge carries him.
			return Mathf.MoveToward(currentVelocityX, 0f, SprintFrenado * dt);
		}
		if (Mathf.Abs(distanceX) > engage && CanStepTo(toward))
			return toward * MoveSpeed;
		return Mathf.MoveToward(currentVelocityX, 0f, MoveSpeed);
	}

	protected override void UpdateAnimation(Vector2 velocity)
	{
		if (Sprite is null || _busy || _sitting)
			return;
		string anim = Mathf.Abs(velocity.X) > 5f ? (_phaseTwo ? "run2" : "walk") : (_phaseTwo ? "idle2" : "idle");
		if (Sprite.Animation != anim)
			Sprite.Play(anim);
		// Stride matches ground speed (no running on the spot while he speeds up or slides).
		Sprite.SpeedScale = anim == "run2" ? Mathf.Clamp(Mathf.Abs(velocity.X) / RunReferenceSpeed, 0.6f, 1.6f) : 1f;
	}

	// The overhead slam: a long wind-up (the tell), the greatsword comes down in front of him, the
	// floor jumps. The hit covers the blade's arc out to its measured reach.
	private async Task Slam()
	{
		if (Sprite is null)
			return;
		_busy = true;
		FaceTowardsPlayer();
		const float tempo = 1f;
		float dir = FacingRight ? 1f : -1f;
		if (!await PlayFrames("golpe", 0, 7, WindUpFps * tempo))
			return;
		float reach = SlamReach * SpriteScale;
		_slamShape.Size = new Vector2(reach, SlamHeight);
		_slam.Position = new Vector2(dir * reach * 0.5f, -SlamHeight * 0.5f);
		Sfx.PlayAt(this, "Combat/Sword", "Sword Attack", 2000f);
		_slam.Activate(Stats, ignorePostHitInvulnerability: true);
		if (!await PlayFrames("golpe", 8, 9, SwingFps * tempo))
			return;
		// Blade hits the floor.
		var player = PlayerReads.Find(this);
		player?.ShakeCamera(ImpactShake, 0.3f);
		Dust(GlobalPosition + new Vector2(dir * reach * 0.85f, 0f), 1f);
		Sfx.PlayIfExistsAt(this, "Footsteps/Stone", "Stone Chain Land", 2000f);
		if (_armoured)
			_ = StalactiteRain();
		if (!await PlayFrames("golpe", 10, 11, SwingFps * tempo))
			return;
		_slam.Deactivate();
		if (!await PlayFrames("golpe", 12, 19, RecoveryFps * tempo))
			return;
		Sprite.Play("idle");
		_cooldown = AttackCooldown;
		_busy = false;
	}

	// ── Stalactites (phase one) ─────────────────────────────────────────────────────────────

	private async Task StalactiteRain()
	{
		if (EstalactitaTexturas.Length == 0 || GetParent() is not Node2D room)
			return;
		var xs = new List<float>();
		for (float x = EstalactitaDesde; x <= EstalactitaHasta + 0.5f; x += EstalactitaPaso)
			xs.Add(x);
		int pattern = _slamCount++ % 3;
		var drops = new List<float>();
		if (pattern < 2)
		{
			for (int i = pattern; i < xs.Count; i += 2)
				drops.Add(xs[i]);
		}
		else if (PlayerReads.Find(this) is { } player)
		{
			// A cascade from the player's spot outwards, away from him: the first free slot on the
			// player's side (he's usually right in the Capataz's face when the slam lands), then the
			// next two further out. Back off and it follows you; step in or jump.
			float away = Mathf.Sign(player.GlobalPosition.X - GlobalPosition.X);
			if (away == 0f)
				away = FacingRight ? 1f : -1f;
			float start = away > 0f
				? Mathf.Max(player.GlobalPosition.X, GlobalPosition.X + EstalactitaLejosDelJefe)
				: Mathf.Min(player.GlobalPosition.X, GlobalPosition.X - EstalactitaLejosDelJefe);
			var side = xs.FindAll(x => (x - start) * away >= -EstalactitaPaso * 0.5f);
			side.Sort((a, b) => (a * away).CompareTo(b * away));
			for (int i = 0; i < side.Count && drops.Count < 3; i++)
				if (Mathf.Abs(side[i] - GlobalPosition.X) >= EstalactitaLejosDelJefe)
					drops.Add(side[i]);
		}
		int serial = _abortSerial;
		for (int i = 0; i < drops.Count; i++)
		{
			float x = drops[i];
			if (Mathf.Abs(x - GlobalPosition.X) < EstalactitaLejosDelJefe)
				continue;
			DropStalactite(room, x, i);
			if (pattern == 2 && i < drops.Count - 1)
			{
				await ToSignal(GetTree().CreateTimer(EstalactitaCascada), SceneTreeTimer.SignalName.Timeout);
				if (!IsInstanceValid(this) || serial != _abortSerial)
					return;
			}
		}
	}

	private void DropStalactite(Node2D room, float x, int index)
	{
		var space = GetWorld2D().DirectSpaceState;
		// The ceiling above this slot (planks don't count: it hangs from the rock).
		float from = GlobalPosition.Y - 20f;
		float ceiling = float.NaN;
		for (int tries = 0; tries < 4; tries++)
		{
			var up = PhysicsRayQueryParameters2D.Create(new Vector2(x, from), new Vector2(x, from - 3000f), 1u);
			var hit = space.IntersectRay(up);
			if (hit.Count == 0)
				break;
			if (hit["collider"].AsGodotObject() is CollisionObject2D body && (body.CollisionLayer & PhysicsLayers.OneWayPlatforms) != 0)
			{
				from = ((Vector2)hit["position"]).Y - 2f;
				continue;
			}
			ceiling = ((Vector2)hit["position"]).Y;
			break;
		}
		if (float.IsNaN(ceiling))
			return;
		Texture2D texture = EstalactitaTexturas[(index + _slamCount) % EstalactitaTexturas.Length];
		var rock = new FallingStalactite
		{
			Name = "EstalactitaCapataz",
			RockTexture = texture,
			Length = texture.GetHeight(),
			Width = texture.GetWidth(),
			RockColor = EstalactitaRoca,
			ShadowColor = EstalactitaSombra,
			HighlightColor = EstalactitaBrillo,
			Trigger = StalactiteTrigger.Manual,
			TelegraphDuration = EstalactitaAviso,
			Damage = EstalactitaDanio,
			HurtsEnemies = true,
			RespawnDelay = 0f,
			Drips = false,
			TipLightEnergy = 0.4f,
		};
		room.AddChild(rock);
		rock.GlobalPosition = new Vector2(x, ceiling);

		// Where it will land: grit trickles down over the spot until it hits (the ceiling is off
		// screen; the user found the grit a clear enough warning).
		var down = PhysicsRayQueryParameters2D.Create(new Vector2(x, ceiling + texture.GetHeight() + 4f), new Vector2(x, ceiling + 3000f), rock.FloorMask);
		var landing = space.IntersectRay(down);
		if (landing.Count > 0)
		{
			Vector2 at = (Vector2)landing["position"];
			float fall = Mathf.Sqrt(2f * (at.Y - ceiling - texture.GetHeight()) / Mathf.Max(1f, rock.FallGravity));
			room.AddChild(new CpuParticles2D
			{
				Name = "PolvoEstalactita",
				Texture = GD.Load<Texture2D>("res://resources/particles/SoftDotGradient.tres"),
				Amount = 10,
				Lifetime = 0.9f,
				OneShot = false,
				Position = new Vector2(x, at.Y - 300f),
				EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
				EmissionRectExtents = new Vector2(texture.GetWidth() * 0.3f, 4f),
				Direction = Vector2.Down,
				Spread = 6f,
				Gravity = new Vector2(0f, 500f),
				InitialVelocityMin = 40f,
				InitialVelocityMax = 90f,
				ScaleAmountMin = 0.03f,
				ScaleAmountMax = 0.07f,
				Color = EstalactitaBrillo with { A = 0.6f },
			});
			var grit = room.GetChild<CpuParticles2D>(room.GetChildCount() - 1);
			GetTree().CreateTimer(EstalactitaAviso + fall).Timeout += () =>
			{
				if (IsInstanceValid(grit))
				{
					grit.Emitting = false;
					GetTree().CreateTimer(1f).Timeout += () => { if (IsInstanceValid(grit)) grit.QueueFree(); };
				}
			};
		}
		rock.Shattered += () =>
		{
			GetTree().CreateTimer(2.5f).Timeout += () => { if (IsInstanceValid(rock)) rock.QueueFree(); };
		};
		// Its floor is measured after its first physics frame (FallingStalactite gotcha).
		GetTree().CreateTimer(0.05f).Timeout += () => { if (IsInstanceValid(rock)) rock.Drop(); };
	}

	// ── Phase two ───────────────────────────────────────────────────────────────────────────

	// Roberto died. Whatever he was doing stops; he raises the greatsword and screams the dog's name
	// (the player keeps control: the warning is played, not watched), drives the blade into the
	// floor, tears the armour off and comes on with his fists. Untouchable while it lasts.
	private async Task TearArmourOff()
	{
		if (!_armoured || IsQueuedForRemoval || Sprite is null)
			return;
		_abortSerial++;
		_slam.Deactivate();
		_busy = true;
		await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
		if (!IsInstanceValid(this) || IsQueuedForRemoval)
			return;
		Stats.ExternalInvulnerable = true;
		Velocity = Vector2.Zero;
		// He looks at the dog's body.
		if (IsInstanceValid(_roberto))
		{
			FacingRight = _roberto.GlobalPosition.X >= GlobalPosition.X;
			Visual.Scale = new Vector2(FacingRight ? 1 : -1, 1);
		}
		var player = PlayerReads.Find(this);
		if (!await PlayFrames("clavar", 0, 4, 10f))
			return;

		// The scream, sword overhead, shaking harder and harder.
		Sfx.PlayIfExistsAt(this, SonidosCategory, "Roberto", 3000f);
		var grito = FloatingSubtitle.Show(this, GritoKey, GritoSeconds, 260f);
		if (grito is not null)
		{
			grito.AddThemeFontSizeOverride("font_size", 22);
			grito.AddThemeColorOverride("font_color", new Color(1f, 0.82f, 0.72f));
		}
		player?.ShakeCamera(6f, GritoSeconds);
		int serial = _abortSerial;
		float t = 0f;
		Vector2 basePos = Sprite.Position;
		while (t < GritoSeconds)
		{
			await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
			if (!IsInstanceValid(this) || IsQueuedForRemoval || serial != _abortSerial)
				return;
			t += (float)GetPhysicsProcessDeltaTime();
			float a = Mathf.Lerp(0.5f, 3.5f, t / GritoSeconds);
			Sprite.Position = basePos + new Vector2((float)GD.RandRange(-a, a), (float)GD.RandRange(-a * 0.5f, a * 0.5f));
		}
		Sprite.Position = basePos;

		// The blade goes into the floor.
		if (!await PlayFrames("clavar", 5, 5, 12f))
			return;
		float dir = FacingRight ? 1f : -1f;
		player?.ShakeCamera(ImpactShake + 3f, 0.4f);
		Dust(GlobalPosition + new Vector2(dir * 40f, 0f), 1.3f);
		Sfx.PlayIfExistsAt(this, "Footsteps/Stone", "Stone Chain Land", 2400f);
		Sfx.PlayAt(this, "Combat/Sword", "Sword Blocked", 2400f);
		if (!await PlayFrames("clavar", 6, 16, 12f))
			return;

		// Helmet off (frame ~4), plates torn off (~8-12), pieces hit the floor.
		_armoured = false;
		_phaseTwo = true;
		if (!await PlayFrames("quitarse", 0, 4, 10f))
			return;
		Sfx.PlayIfExistsAt(this, VoiceCategory, "Ataque", 2400f);
		if (!await PlayFrames("quitarse", 5, 11, 10f))
			return;
		Sfx.PlayAt(this, "Combat/Sword", "Sword Blocked", 2400f);
		Dust(GlobalPosition + new Vector2(-dir * 50f, 0f), 0.8f);
		if (!await PlayFrames("quitarse", 12, 16, 9f))
			return;
		LeaveInRoom(EspadonClavadoTexture, "EspadonClavado");
		LeaveInRoom(ChatarraTexture, "ChatarraCapataz");
		IgniteAura();
		DelfradDice(FraseAuraKey, FraseAuraDelay);
		player?.ShakeCamera(8f, 0.4f);

		MoveSpeed = _baseMoveSpeed * PhaseTwoSpeedScale;
		_slam.KnockbackForce = EmpujePunos;
		_umbralFinalHp = Mathf.Max(1, Mathf.CeilToInt(Stats.MaxHealth * FaseFinalUmbral));
		if (FaseFinalUmbral > 0f)
			Stats.MinHealth = _umbralFinalHp;
		Stats.ExternalInvulnerable = false;
		_meteoroCd = MeteoroPrimero;
		_clonCd = ClonPrimero;
		Sprite.Play("idle2");
		await ToSignal(GetTree().CreateTimer(0.35f), SceneTreeTimer.SignalName.Timeout);
		if (!IsInstanceValid(this) || IsQueuedForRemoval)
			return;
		_cooldown = 0.4f;
		_busy = false;
	}

	// The sword and the armour stay where he left them (his sprite's canvas, spot and facing), behind
	// him so he walks in front of them.
	private void LeaveInRoom(Texture2D texture, string name)
	{
		if (texture is null || Sprite is null || GetParent() is not Node parent)
			return;
		var piece = new Sprite2D
		{
			Name = name,
			Texture = texture,
			Scale = new Vector2(Sprite.Scale.X * Visual.Scale.X, Sprite.Scale.Y),
			ZIndex = ZIndex - 1,
		};
		parent.AddChild(piece);
		piece.GlobalPosition = Sprite.GlobalPosition;
	}

	private void IgniteAura()
	{
		if (Sprite is null || _aura is not null)
			return;
		_aura = new AnimatedSprite2D[AuraGrow.Length];
		for (int l = 0; l < _aura.Length; l++)
		{
			_aura[l] = new AnimatedSprite2D
			{
				Name = $"Aura{l}",
				SpriteFrames = Sprite.SpriteFrames,
				Material = NeonSilhouette.CreateMaterial(AuraColor, AuraIntensity),
				ZIndex = -1,
			};
			Visual.AddChild(_aura[l]);
			Visual.MoveChild(_aura[l], 0);
		}
		// Embers rising off him.
		AddChild(new CpuParticles2D
		{
			Name = "Brasas",
			Texture = GD.Load<Texture2D>("res://resources/particles/SoftDotGradient.tres"),
			Amount = 22,
			Lifetime = 1.1f,
			Position = new Vector2(0f, -100f),
			EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
			EmissionRectExtents = new Vector2(38f, 90f),
			Direction = Vector2.Up,
			Spread = 20f,
			Gravity = new Vector2(0f, -40f),
			InitialVelocityMin = 20f,
			InitialVelocityMax = 55f,
			ScaleAmountMin = 0.05f,
			ScaleAmountMax = 0.12f,
			Color = AuraColor with { A = 0.8f },
			ColorRamp = new Gradient { Colors = new[] { AuraColor with { A = 0f }, AuraColor, AuraColor with { A = 0f } }, Offsets = new[] { 0f, 0.2f, 1f } },
			LocalCoords = false,
			ZIndex = 1,
		});
		_auraLight = new PointLight2D
		{
			Name = "LuzAura",
			Texture = GD.Load<Texture2D>("res://resources/particles/SoftDotGradient.tres"),
			TextureScale = 4f,
			Color = AuraColor,
			Energy = 0f,
			Position = new Vector2(0f, -110f),
		};
		AddChild(_auraLight);
		_auraLight.CreateTween().TweenProperty(_auraLight, "energy", 0.9f, 0.4f);
		Sfx.PlayIfExistsAt(this, "Magic", "Firebuff", 2400f);
	}

	public override void _Process(double delta)
	{
		base._Process(delta);
		if (_aura is null || Sprite is null)
			return;
		_auraTime += (float)delta;
		// Breathing, a little ragged.
		float breath = 1f + 0.35f * Mathf.Sin(_auraTime * 6f) + 0.12f * Mathf.Sin(_auraTime * 19f);
		for (int l = 0; l < _aura.Length; l++)
		{
			float k = 1f + AuraGrow[l] * breath * _auraRefuerzo;
			_aura[l].Animation = Sprite.Animation;
			_aura[l].Frame = Sprite.Frame;
			_aura[l].Scale = Sprite.Scale * k;
			_aura[l].Position = Sprite.Position - new Vector2(0f, FeetBelowCentre * Sprite.Scale.Y * (k - 1f));
			_aura[l].Modulate = new Color(1f, 1f, 1f, Mathf.Min(1f, AuraAlpha[l] * (0.8f + 0.2f * breath) * _auraRefuerzo));
		}

		bool fast = Sprite.Animation == "run2"
			|| (Sprite.Animation == "martillazo" && Sprite.Frame is >= 7 and <= 10)
			|| (Sprite.Animation == "gancho" && Sprite.Frame is >= 4 and <= 7);
		_afterimageTimer -= (float)delta;
		if (fast && _afterimageTimer <= 0f)
		{
			_afterimageTimer = AuraAfterimageEvery;
			Afterimage();
		}
	}

	// ── Jumping ─────────────────────────────────────────────────────────────────────────────

	// The player went up a plank: he jumps after him. The player came down and he's up on a plank:
	// he drops through it.
	private bool TryJumpOrDrop(Node2D player)
	{
		if (!IsOnFloor() || player is not Metroidvania.Player.Player p)
			return false;
		float dx = p.GlobalPosition.X - GlobalPosition.X;
		float dy = p.GlobalPosition.Y - GlobalPosition.Y;
		if (dy < -SaltoAltoMinimo && p.IsOnFloor() && Mathf.Abs(dx) <= SaltoRango)
		{
			_ = Jump(p);
			return true;
		}
		if (dy > SaltoAltoMinimo && StandingOnOneWay() is { } plank)
		{
			_jumpCooldown = SaltoCooldown;
			AddCollisionExceptionWith(plank);
			GetTree().CreateTimer(0.35f).Timeout += () =>
			{
				if (IsInstanceValid(this) && IsInstanceValid(plank))
					RemoveCollisionExceptionWith(plank);
			};
			GlobalPosition += new Vector2(0f, 2f);
			return true;
		}
		return false;
	}

	private PhysicsBody2D StandingOnOneWay()
	{
		for (int i = 0; i < GetSlideCollisionCount(); i++)
		{
			KinematicCollision2D c = GetSlideCollision(i);
			if (c.GetCollider() is PhysicsBody2D body && (body.CollisionLayer & PhysicsLayers.OneWayPlatforms) != 0
				&& c.GetNormal().Y < -0.5f)
				return body;
		}
		return null;
	}

	// A crouch (the tell), a leap that clears the plank by SaltoMargen and comes down on him with
	// both fists: the hammer's impact on landing.
	private async Task Jump(Metroidvania.Player.Player target)
	{
		if (Sprite is null)
			return;
		_busy = true;
		_sprinting = false;
		_jumpCooldown = SaltoCooldown;
		FaceTowardsPlayer();
		Velocity = Vector2.Zero;
		if (!await PlayFrames("martillazo", 0, 3, 14f))
			return;
		float rise = GlobalPosition.Y - target.GlobalPosition.Y + SaltoMargen;
		float vy = -Mathf.Sqrt(2f * Gravity * rise);
		float airTime = -vy / Gravity + Mathf.Sqrt(2f * SaltoMargen / Gravity);
		float vx = Mathf.Clamp((target.GlobalPosition.X - GlobalPosition.X) / airTime, -520f, 520f);
		_airborne = true;
		Velocity = new Vector2(vx, vy);
		Dust(GlobalPosition, 0.9f);
		Sfx.PlayIfExistsAt(this, VoiceCategory, "Ataque", 2000f);
		int serial = _abortSerial;
		Sprite.Play("martillazo");
		Sprite.Pause();
		Sprite.Frame = 5;
		float t = 0f;
		// Up with the fists raised; past the top, the fists come over.
		while (t < 2.5f)
		{
			await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
			if (!IsInstanceValid(this) || IsQueuedForRemoval || serial != _abortSerial)
			{
				_airborne = false;
				return;
			}
			t += (float)GetPhysicsProcessDeltaTime();
			if (Velocity.Y > 0f && Sprite.Frame < 7)
				Sprite.Frame = 7;
			if (t > 0.1f && IsOnFloor())
				break;
		}
		_airborne = false;
		Velocity = Vector2.Zero;
		float dir = FacingRight ? 1f : -1f;
		_slamShape.Size = MartilloHitbox;
		_slam.Position = new Vector2(dir * MartilloCentroX, -MartilloHitbox.Y * 0.5f);
		_slam.Activate(Stats, ignorePostHitInvulnerability: true);
		PlayerReads.Find(this)?.ShakeCamera(ImpactShake + 2f, 0.35f);
		Dust(GlobalPosition + new Vector2(dir * 60f, 0f), 1.3f);
		Sfx.PlayIfExistsAt(this, "Footsteps/Stone", "Stone Chain Land", 2400f);
		if (!await PlayFrames("martillazo", 9, 11, SwingFps * PhaseTwoTempo))
			return;
		_slam.Deactivate();
		if (!await PlayFrames("martillazo", 12, 16, RecoveryFps * PhaseTwoTempo))
			return;
		EndMove();
	}

	// A fading neon copy of him where he is now.
	private void Afterimage(Color? color = null, float alpha = 0.45f)
	{
		if (GetTree().CurrentScene is not Node scene || Sprite?.SpriteFrames is null)
			return;
		var ghost = new Sprite2D
		{
			Texture = Sprite.SpriteFrames.GetFrameTexture(Sprite.Animation, Sprite.Frame),
			Material = NeonSilhouette.CreateMaterial(color ?? AuraColor, AuraIntensity),
			Modulate = new Color(1f, 1f, 1f, alpha),
			Scale = new Vector2(Sprite.Scale.X * Visual.Scale.X, Sprite.Scale.Y),
			ZIndex = ZIndex - 1,
		};
		scene.AddChild(ghost);
		ghost.GlobalPosition = Sprite.GlobalPosition;
		Tween tween = ghost.CreateTween();
		tween.TweenProperty(ghost, "modulate:a", 0f, 0.28f);
		tween.TweenCallback(Callable.From(ghost.QueueFree));
	}

	// ── Phase two moves (bare fists) ─────────────────────────────────────────────────────────

	// Both fists up over his head (the tell), down into the floor in front of him: the floor cracks
	// and the lightning runs out along it and back (OlaRayos). He stays down on his fists until it
	// closes next to him, then comes up.
	private async Task Martillazo()
	{
		if (Sprite is null)
			return;
		_busy = true;
		FaceTowardsPlayer();
		float tempo = PhaseTwoTempo;
		float dir = FacingRight ? 1f : -1f;
		if (!await PlayFrames("martillazo", 0, 7, WindUpFps * tempo))
			return;
		_slamShape.Size = MartilloHitbox;
		_slam.Position = new Vector2(dir * MartilloCentroX, -MartilloHitbox.Y * 0.5f);
		Sfx.PlayAt(this, "Combat/Sword", "Sword Attack", 2000f);
		_slam.Activate(Stats, ignorePostHitInvulnerability: true);
		if (!await PlayFrames("martillazo", 8, 9, SwingFps * tempo))
			return;
		PlayerReads.Find(this)?.ShakeCamera(ImpactShake + 1f, 0.35f);
		Dust(GlobalPosition + new Vector2(dir * 85f, 0f), 1f);
		Sfx.PlayIfExistsAt(this, "Footsteps/Stone", "Stone Chain Land", 2000f);
		OlaRayos ola = LanzarRayos(GlobalPosition + new Vector2(dir * 40f, 0f));
		if (!await PlayFrames("martillazo", 10, 11, SwingFps * tempo))
			return;
		_slam.Deactivate();
		if (!await SostenerAgachado(ola))
			return;
		if (!await PlayFrames("martillazo", 13, 16, RecoveryFps * tempo))
			return;
		EndMove();
	}

	private OlaRayos LanzarRayos(Vector2 punto)
	{
		if (GetParent() is not Node2D sala)
			return null;
		return OlaRayos.Lanzar(sala, punto, Stats, o =>
		{
			o.DanioMultiplicador = RayoDanio;
			o.ColorBrillo = RayoColor;
			o.SonidosCategoria = SonidosCategory;
		});
	}

	// Fists in the floor (the hammer's frame 12) for as long as the lightning runs: the opening.
	private async Task<bool> SostenerAgachado(OlaRayos ola)
	{
		float resto = ola is null ? 0.3f : ola.Duracion - 0.2f;
		int serial = _abortSerial;
		Sprite.Play("martillazo");
		Sprite.Pause();
		Sprite.Frame = 12;
		float e = 0f;
		while (e < resto)
		{
			await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
			if (!IsInstanceValid(this) || IsQueuedForRemoval || serial != _abortSerial)
				return false;
			e += (float)GetPhysicsProcessDeltaTime();
		}
		return true;
	}

	// Fist pulled back high (the tell), a step in bending right down, the iron fist at knee height,
	// held, back to guard.
	private async Task Gancho(bool fromCombo = false)
	{
		if (Sprite is null)
			return;
		_busy = true;
		FaceTowardsPlayer();
		float tempo = PhaseTwoTempo;
		float dir = FacingRight ? 1f : -1f;
		if (!await PlayFrames("gancho", fromCombo ? 2 : 0, 4, GanchoWindUpFps * tempo))
			return;
		_slamShape.Size = GanchoHitbox;
		_slam.Position = new Vector2(dir * GanchoCentro.X, GanchoCentro.Y);
		Sfx.PlayAt(this, "Combat/Sword", "Sword Attack", 2000f);
		_slam.Activate(Stats, ignorePostHitInvulnerability: true);
		if (!await PlayFrames("gancho", 5, 6, SwingFps * tempo))
			return;
		if (!await PlayFrames("gancho", 7, 9, RecoveryFps * tempo))
			return;
		_slam.Deactivate();
		if (!await PlayFrames("gancho", 10, 12, RecoveryFps * tempo))
			return;
		EndMove();
	}

	// The meteor: a crouch, he leaps straight out of the top of the screen, a white mark on the floor
	// follows the player and then stays put, grit comes down from the roof over it, and he drops onto
	// it like a rock: the impact, and the same lightning as the hammer.
	private async Task Meteoro(Metroidvania.Player.Player objetivo)
	{
		if (Sprite is null || GetParent() is not Node2D sala)
			return;
		_busy = true;
		_sprinting = false;
		_meteoroCd = MeteoroCooldown;
		_clonCd = Mathf.Max(_clonCd, GrandesSeparacion);
		FaceTowardsPlayer();
		Velocity = Vector2.Zero;
		int serial = _abortSerial;
		float suelo = GlobalPosition.Y;
		if (!await PlayFrames("martillazo", 0, 3, 14f))
			return;
		// Up and gone. Only the drawing goes up (the body stays on the floor, out of reach and out
		// of contact), so the boss camera doesn't follow him off the top.
		_sinFisica = true;
		uint mascara = CollisionMask;
		CollisionMask = 0;
		Stats.ExternalInvulnerable = true;
		Contacto(false);
		Dust(GlobalPosition, 1.2f);
		objetivo.ShakeCamera(5f, 0.2f);
		Sfx.PlayIfExistsAt(this, VoiceCategory, "Ataque", 2000f);
		Sfx.PlayIfExistsAt(this, SonidosCategory, "MeteoroSube", 2600f);
		// The fall's whistle builds through the whole warning and peaks on the impact (the clip is
		// MeteoroCaeLargo long and ends at its loudest).
		float silbido = 0.38f + MeteoroAviso + MeteoroCaida - MeteoroCaeLargo;
		GetTree().CreateTimer(Mathf.Max(0f, silbido), false, true).Timeout += () =>
		{
			if (IsInstanceValid(this) && serial == _abortSerial)
				Sfx.PlayIfExistsAt(this, SonidosCategory, "MeteoroCae", 2600f);
		};
		Sprite.Play("martillazo");
		Sprite.Pause();
		Sprite.Frame = 5;
		Tween sube = CreateTween();
		sube.TweenProperty(Visual, "position:y", -700f, 0.38f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
		sube.Parallel().TweenProperty(Visual, "modulate:a", 0f, 0.16f).SetDelay(0.22f);
		float t = 0f;
		float cada = 0f;
		while (t < 0.38f)
		{
			if (!await PhysicsStep(serial))
			{
				FinMeteoro(mascara);
				return;
			}
			float dts = (float)GetPhysicsProcessDeltaTime();
			t += dts;
			cada -= dts;
			if (cada <= 0f)
			{
				cada = 0.05f;
				Afterimage(RayoColor, 0.3f);
			}
		}
		Visual.Visible = false;

		// The mark.
		var (izq, der) = Paredes(suelo);
		float x = Mathf.Clamp(objetivo.GlobalPosition.X, izq, der);
		var aviso = new Node2D { Name = "AvisoMeteoro", ZIndex = 3 };
		sala.AddChild(aviso);
		aviso.GlobalPosition = new Vector2(x, suelo);
		ConstruirAviso(aviso);
		float a = 0f;
		while (a < MeteoroAviso)
		{
			if (!await PhysicsStep(serial))
			{
				aviso.QueueFree();
				FinMeteoro(mascara);
				return;
			}
			float dt = (float)GetPhysicsProcessDeltaTime();
			a += dt;
			if (a < MeteoroAviso * MeteoroSigue && IsInstanceValid(objetivo))
				x = Mathf.MoveToward(x, Mathf.Clamp(objetivo.GlobalPosition.X, izq, der), 520f * dt);
			aviso.GlobalPosition = new Vector2(x, suelo);
			float k = a / MeteoroAviso;
			aviso.Scale = new Vector2(0.6f + 0.6f * k, 1f);
			aviso.Modulate = new Color(1f, 1f, 1f, 0.35f + 0.65f * k);
		}

		// Down.
		GlobalPosition = new Vector2(x, suelo);
		Visual.Position = new Vector2(0f, -640f);
		Visual.Visible = true;
		Visual.Modulate = Colors.White;
		Sprite.Frame = 7;
		FacingRight = objetivo.GlobalPosition.X >= x;
		Visual.Scale = new Vector2(FacingRight ? 1 : -1, 1);
		var estela = new Line2D
		{
			Width = 26f,
			DefaultColor = RayoColor with { A = 0.5f },
			Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
			WidthCurve = new Curve(),
			ZIndex = ZIndex - 1,
		};
		estela.WidthCurve.AddPoint(new Vector2(0f, 0f));
		estela.WidthCurve.AddPoint(new Vector2(1f, 1f));
		sala.AddChild(estela);
		float c = 0f;
		float inicioY = suelo - 640f;
		float cadaCaida = 0f;
		while (c < MeteoroCaida)
		{
			if (!await PhysicsStep(serial))
			{
				estela.QueueFree();
				aviso.QueueFree();
				FinMeteoro(mascara);
				return;
			}
			float dtc = (float)GetPhysicsProcessDeltaTime();
			c += dtc;
			cadaCaida -= dtc;
			float y = Mathf.Lerp(inicioY, suelo, Mathf.Min(1f, c / MeteoroCaida));
			Visual.Position = new Vector2(0f, y - suelo);
			estela.Points = new[] { new Vector2(x, inicioY - 60f), new Vector2(x, y - 120f) };
			if (cadaCaida <= 0f)
			{
				cadaCaida = 0.03f;
				Afterimage(RayoColor, 0.35f);
			}
		}
		Visual.Position = Vector2.Zero;
		aviso.QueueFree();
		Tween te = estela.CreateTween();
		te.TweenProperty(estela, "modulate:a", 0f, 0.25f);
		te.TweenCallback(Callable.From(estela.QueueFree));

		// Impact.
		FinMeteoro(mascara);
		_slamShape.Size = new Vector2(230f, 150f);
		_slam.Position = new Vector2(0f, -75f);
		_slam.Activate(Stats, ignorePostHitInvulnerability: true, damageMultiplier: MeteoroDanio);
		objetivo.ShakeCamera(ImpactShake + 6f, 0.55f);
		Dust(GlobalPosition, 1.8f);
		Sfx.PlayIfExistsAt(this, "Footsteps/Stone", "Stone Chain Land", 2600f);
		OlaRayos ola = LanzarRayos(GlobalPosition);
		if (!await PlayFrames("martillazo", 9, 11, SwingFps))
			return;
		_slam.Deactivate();
		if (!await SostenerAgachado(ola))
			return;
		if (!await PlayFrames("martillazo", 13, 16, RecoveryFps * PhaseTwoTempo))
			return;
		EndMove();
	}

	private void FinMeteoro(uint mascara)
	{
		_sinFisica = false;
		Visual.Position = Vector2.Zero;
		Contacto(true);
		CollisionMask = mascara;
		Velocity = Vector2.Zero;
		if (_phaseTwo && !IsQueuedForRemoval)
			Stats.ExternalInvulnerable = false;
		Visual.Visible = true;
		Visual.Modulate = Colors.White;
	}

	private void Contacto(bool on)
	{
		if (GetNodeOrNull<Area2D>("ContactArea") is { } area)
			area.SetDeferred(Area2D.PropertyName.Monitoring, on);
	}

	private async Task<bool> PhysicsStep(int serial)
	{
		await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
		return IsInstanceValid(this) && !IsQueuedForRemoval && serial == _abortSerial;
	}

	// Walls either side at shin height (where he can land without going into them).
	private (float, float) Paredes(float suelo)
	{
		var space = GetWorld2D().DirectSpaceState;
		Vector2 desde = new(GlobalPosition.X, suelo - 20f);
		float izq = GlobalPosition.X - 3000f, der = GlobalPosition.X + 3000f;
		var hit = space.IntersectRay(PhysicsRayQueryParameters2D.Create(desde, desde + new Vector2(-3000f, 0f), 1u));
		if (hit.Count > 0)
			izq = ((Vector2)hit["position"]).X + 60f;
		hit = space.IntersectRay(PhysicsRayQueryParameters2D.Create(desde, desde + new Vector2(3000f, 0f), 1u));
		if (hit.Count > 0)
			der = ((Vector2)hit["position"]).X - 60f;
		return (izq, der);
	}

	// A white glow on the floor, a faint shaft of light from above and grit falling from the roof.
	private void ConstruirAviso(Node2D aviso)
	{
		var aditivo = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
		var punto = GD.Load<Texture2D>("res://resources/particles/SoftDotGradient.tres");
		var mancha = new Sprite2D { Texture = punto, Material = aditivo, Modulate = RayoColor with { A = 0.9f }, Scale = new Vector2(1.5f, 0.28f), Position = new Vector2(0f, -3f) };
		aviso.AddChild(mancha);
		var centro = new Sprite2D { Texture = punto, Material = aditivo, Modulate = Colors.White, Scale = new Vector2(0.5f, 0.1f), Position = new Vector2(0f, -2f) };
		aviso.AddChild(centro);
		Tween late = mancha.CreateTween().SetLoops();
		late.TweenProperty(mancha, "modulate:a", 0.45f, 0.12f);
		late.TweenProperty(mancha, "modulate:a", 0.95f, 0.12f);
		var haz = new Line2D
		{
			Points = new[] { new Vector2(0f, -560f), new Vector2(0f, 0f) },
			Width = 34f,
			DefaultColor = RayoColor with { A = 0.14f },
			Material = aditivo,
			WidthCurve = new Curve(),
		};
		haz.WidthCurve.AddPoint(new Vector2(0f, 0.3f));
		haz.WidthCurve.AddPoint(new Vector2(1f, 1f));
		aviso.AddChild(haz);
		aviso.AddChild(new CpuParticles2D
		{
			Name = "Polvo",
			Amount = 26,
			Lifetime = 0.9f,
			Position = new Vector2(0f, -470f),
			EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
			EmissionRectExtents = new Vector2(30f, 4f),
			Direction = Vector2.Down,
			Spread = 8f,
			Gravity = new Vector2(0f, 700f),
			InitialVelocityMin = 40f,
			InitialVelocityMax = 120f,
			Texture = punto,
			ScaleAmountMin = 0.03f,
			ScaleAmountMax = 0.07f,
			Color = new Color(0.6f, 0.52f, 0.45f, 0.9f),
		});
		var luz = new PointLight2D
		{
			Texture = GD.Load<Texture2D>("res://resources/lighting/PointLightGradient.tres"),
			Color = RayoColor,
			Energy = 1.2f,
			TextureScale = 1.4f,
			Position = new Vector2(0f, -20f),
		};
		aviso.AddChild(luz);
	}

	// The shadow clone: he plants himself and concentrates (head back, fists to the hips, the aura
	// blazing) while a black copy of him tears out of his body and hunts the player. Hit him and the
	// focus breaks: the clone comes apart and he staggers.
	private async Task Clon()
	{
		if (Sprite is null || GetParent() is not Node2D sala)
			return;
		_busy = true;
		_sprinting = false;
		_clonCd = ClonCooldown;
		_meteoroCd = Mathf.Max(_meteoroCd, GrandesSeparacion);
		FaceTowardsPlayer();
		Velocity = Vector2.Zero;
		int serial = _abortSerial;
		float dir = FacingRight ? 1f : -1f;
		Sfx.PlayIfExistsAt(this, SonidosCategory, "Clon", 2400f);
		_concentrado = true;
		_concentracionRota = false;
		Tween sube = CreateTween();
		sube.TweenMethod(Callable.From<float>(v => _auraRefuerzo = v), 1f, 2.4f, 0.5f);
		if (_auraLight is not null)
			sube.Parallel().TweenProperty(_auraLight, "energy", 2f, 0.5f);
		if (!await PlayFrames("invocar", 0, 4, 10f))
		{
			_concentrado = false;
			return;
		}
		if (!_concentracionRota)
		{
			_clon = new SombraCapataz
			{
				Name = "SombraCapataz",
				Frames = Sprite.SpriteFrames,
				SpritePosicion = Sprite.Position,
				SpriteEscala = Sprite.Scale,
				Atacante = Stats,
				ColorBorde = AuraColor,
				Gravedad = Gravity,
				Duracion = ClonDuracion,
				MaxAtaques = ClonAtaques,
				MartilloHitbox = MartilloHitbox,
				MartilloCentroX = MartilloCentroX,
				GanchoHitbox = GanchoHitbox,
				GanchoCentro = GanchoCentro,
				SonidosCategoria = SonidosCategory,
				ZIndex = ZIndex + 1,
			};
			_clon.Termino += () => _clon = null;
			sala.AddChild(_clon);
			_clon.GlobalPosition = GlobalPosition + new Vector2(dir * 40f, 0f);
			PlayerReads.Find(this)?.ShakeCamera(4f, 0.25f);
		}
		// Holding the focus: the last frames over and over, trembling.
		int f = 5;
		while (!_concentracionRota && IsInstanceValid(_clon) && _clon.Activo)
		{
			if (!await PlayFrames("invocar", f, f, 7f))
			{
				_concentrado = false;
				return;
			}
			f = f >= 8 ? 5 : f + 1;
			Sprite.Offset = new Vector2(_rng.RandfRange(-1f, 1f), 0f);
		}
		Sprite.Offset = Vector2.Zero;
		_concentrado = false;
		Tween baja = CreateTween();
		baja.TweenMethod(Callable.From<float>(v => _auraRefuerzo = v), _auraRefuerzo, 1f, 0.4f);
		if (_auraLight is not null)
			baja.Parallel().TweenProperty(_auraLight, "energy", 0.9f, 0.4f);
		if (_concentracionRota)
		{
			// Staggered: knocked out of it, a beat to punish.
			Sfx.PlayIfExistsAt(this, VoiceCategory, "Golpeado", 2000f);
			if (!await PlayFrames("martillazo", 13, 13, 1.1f))
				return;
		}
		if (serial != _abortSerial)
			return;
		EndMove();
	}

	private void RomperConcentracion()
	{
		if (_faseFinal || !_concentrado || _concentracionRota)
			return;
		_concentracionRota = true;
		_clon?.Cancelar();
	}

	// ── Last stand ──────────────────────────────────────────────────────────────────────────

	// He turns to the dog's body and screams its name again (untouchable while he does), then
	// plants himself in the trance for good: his shadow and Roberto's come out and hunt the player
	// while he stands there taking every hit, never snapping out of it, until he dies.
	private async Task FaseFinal()
	{
		if (Sprite is null || _faseFinal)
			return;
		_faseFinalPendiente = false;
		_faseFinal = true;
		_busy = true;
		_sprinting = false;
		_abortSerial++;
		int serial = _abortSerial;
		_slam.Deactivate();
		_clon?.Cancelar();
		Stats.ExternalInvulnerable = true;
		Velocity = Vector2.Zero;
		if (IsInstanceValid(_roberto))
		{
			FacingRight = _roberto.GlobalPosition.X >= GlobalPosition.X;
			Visual.Scale = new Vector2(FacingRight ? 1 : -1, 1);
		}
		else
			FaceTowardsPlayer();
		var player = PlayerReads.Find(this);

		_concentrado = true;
		Tween sube = CreateTween();
		sube.TweenMethod(Callable.From<float>(v => _auraRefuerzo = v), _auraRefuerzo, FaseFinalAura, 0.8f);
		if (_auraLight is not null)
			sube.Parallel().TweenProperty(_auraLight, "energy", 2.4f, 0.8f);
		if (!await PlayFrames("invocar", 0, 4, 9f))
			return;

		// The scream, the same as when the dog died, longer.
		Sfx.PlayIfExistsAt(this, SonidosCategory, "Roberto", 3000f);
		var grito = FloatingSubtitle.Show(this, GritoKey, GritoFinalSeconds, 260f);
		if (grito is not null)
		{
			grito.AddThemeFontSizeOverride("font_size", 24);
			grito.AddThemeColorOverride("font_color", new Color(1f, 0.82f, 0.72f));
		}
		player?.ShakeCamera(7f, GritoFinalSeconds);
		float t = 0f;
		while (t < GritoFinalSeconds)
		{
			await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
			if (!IsInstanceValid(this) || IsQueuedForRemoval || serial != _abortSerial)
				return;
			t += (float)GetPhysicsProcessDeltaTime();
			float a = Mathf.Lerp(0.5f, 3.5f, t / GritoFinalSeconds);
			Sprite.Offset = new Vector2((float)GD.RandRange(-a, a), (float)GD.RandRange(-a * 0.5f, a * 0.5f));
		}
		Sprite.Offset = Vector2.Zero;

		SoltarSombras();
		player?.ShakeCamera(8f, 0.4f);
		// Untouchable while the diamonds last (ArmourBlocks breaks one per hit); the hits have to
		// reach the interceptor, so not ExternalInvulnerable.
		_rombos = RombosFinal;
		_enTranceFinal = true;
		DibujarRombos();
		Stats.ExternalInvulnerable = false;

		// Trembling in the trance until the last diamond breaks.
		int f = 5;
		while (_enTranceFinal)
		{
			if (!await PlayFrames("invocar", f, f, 7f))
				return;
			f = f >= 8 ? 5 : f + 1;
			Sprite.Offset = new Vector2(_rng.RandfRange(-1f, 1f), 0f);
		}

		// Broken: Roberto's shadow stops hunting, the aura dies down and he drops to his knees.
		Sprite.Offset = Vector2.Zero;
		_concentrado = false;
		_sombraPerro?.Calmarse();
		Sparks(GlobalPosition + new Vector2(0f, -RombosAltura));
		player?.ShakeCamera(6f, 0.35f);
		Sfx.PlayAt(this, "Combat/Sword", "Sword Blocked", 2000f, 4f);
		Tween baja = CreateTween();
		baja.TweenMethod(Callable.From<float>(v => _auraRefuerzo = v), _auraRefuerzo, 0.5f, 0.8f);
		if (_auraLight is not null)
			baja.Parallel().TweenProperty(_auraLight, "energy", 0.6f, 0.8f);
		Stats.MinHealth = 0;
		// On his knees (the hammer's crouch, the same pose he dies in), breathing, until finished off.
		Sprite.Play("martillazo");
		Sprite.Pause();
		Sprite.Frame = 12;
		float respiro = 0f;
		while (true)
		{
			await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
			if (!IsInstanceValid(this) || IsQueuedForRemoval || serial != _abortSerial || Sprite is null)
				return;
			respiro += (float)GetPhysicsProcessDeltaTime();
			Sprite.Offset = new Vector2(0f, Mathf.Sin(respiro * 3.2f) * 1.5f);
		}
	}

	private void Decir(string key)
	{
		if (string.IsNullOrEmpty(key))
			return;
		Sfx.PlayVoice(this, key, this);
		FloatingSubtitle.Show(this, key, LineaDerrotaSegundos, RombosAltura + 60f);
	}

	private void RomperRombo()
	{
		// A combo's pulses land a few ms apart: one diamond per real hit.
		ulong ahora = Time.GetTicksMsec();
		if (_rombos <= 0 || ahora < _rombosCdMsec)
			return;
		_rombosCdMsec = ahora + 180;
		_rombos--;
		Vector2 en = _rombosVisual.GlobalPosition + new Vector2((_rombos - (RombosFinal - 1) * 0.5f) * 16f, 0f);
		Sparks(en);
		Sfx.PlayAt(this, "Combat/Sword", "Sword Blocked", 2000f, 2f);
		DibujarRombos();
		if (_rombos <= 0)
			_enTranceFinal = false;
	}

	// Diamonds over his head, in his aura's colour (the samurai's are violet: that's his shadow).
	private void DibujarRombos()
	{
		if (_rombosVisual is null)
		{
			_rombosVisual = new Node2D { Name = "RombosTrance", Position = new Vector2(0f, -RombosAltura), ZIndex = 4 };
			AddChild(_rombosVisual);
		}
		foreach (Node n in _rombosVisual.GetChildren())
			n.QueueFree();
		var aditivo = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
		for (int i = 0; i < _rombos; i++)
		{
			var rombo = new Node2D { Position = new Vector2((i - (RombosFinal - 1) * 0.5f) * 16f, 0f) };
			rombo.AddChild(new Polygon2D
			{
				Polygon = new[] { new Vector2(0f, -8f), new Vector2(5f, 0f), new Vector2(0f, 8f), new Vector2(-5f, 0f) },
				Color = AuraColor,
				Material = aditivo,
			});
			rombo.AddChild(new Polygon2D
			{
				Polygon = new[] { new Vector2(0f, -4f), new Vector2(2.5f, 0f), new Vector2(0f, 4f), new Vector2(-2.5f, 0f) },
				Color = Colors.White,
				Material = aditivo,
			});
			_rombosVisual.AddChild(rombo);
		}
	}

	// Roberto's shadow, torn out of the dog's body (his own clone stays out of the last stand).
	private void SoltarSombras()
	{
		if (GetParent() is not Node2D sala)
			return;
		var perro = IsInstanceValid(_roberto) ? _roberto.GetNodeOrNull<AnimatedSprite2D>("Visual/CharacterSprite") : null;
		if (perro?.SpriteFrames is null)
			return;
		_sombraPerro = new SombraRoberto
		{
			Name = "SombraRoberto",
			Frames = perro.SpriteFrames,
			SpritePosicion = perro.Position,
			SpriteEscala = perro.Scale,
			Atacante = _roberto.Stats ?? Stats,
			ColorBorde = AuraColor,
			Gravedad = Gravity,
			DanioMultiplicador = SombraPerroDanio,
			VozCategoria = _roberto.VoiceCategory,
			SonidosCategoria = SonidosCategory,
			ZIndex = ZIndex + 1,
		};
		_sombraPerro.Termino += () => _sombraPerro = null;
		sala.AddChild(_sombraPerro);
		_sombraPerro.GlobalPosition = _roberto.GlobalPosition;
	}

	private void EndMove()
	{
		Sprite?.Play("idle2");
		_cooldown = AttackCooldown * PhaseTwoCooldownScale;
		_busy = false;
	}

	// ── Death ───────────────────────────────────────────────────────────────────────────────

	protected override void OnDefeated()
	{
		SaveManager.Instance.MarkBossDefeated(PersistenceId);
		_abortSerial++;
		_concentrado = false;
		_clon?.Cancelar();
		// Beaten in the last stand: he calls the dog and its shadow comes to lie down at his side,
		// crying, until both fade out together.
		SombraRoberto perro = _faseFinal && IsInstanceValid(_sombraPerro) && _sombraPerro.Activo ? _sombraPerro : null;
		if (perro is not null)
		{
			float lado = FacingRight ? 1f : -1f;
			// Beaten mid-jump, his body is about to drop: the dog lies down where he'll land.
			var caida = new KinematicCollision2D();
			Vector2 donde = TestMove(GlobalTransform, new Vector2(0f, 600f), caida) ? GlobalPosition + caida.GetTravel() : GlobalPosition;
			perro.Echarse(donde + new Vector2(lado * PerroEchadoDistancia, 0f), donde.X);
			Decir(LineaDerrota);
		}
		else
			_sombraPerro?.Cancelar();
		Sprite?.Set("offset", Vector2.Zero);
		RemoveFromGroup("boss");
		_slam.CallDeferred(Hitbox.MethodName.Deactivate);
		DisableForDeath();
		DropBody();
		CallDeferred(MethodName.SpawnLoot);
		CallDeferred(MethodName.SoltarCoraza);
		_music?.Stop(3f);
		_auraLight?.CreateTween().TweenProperty(_auraLight, "energy", 0f, 1.2f);
		if (_aura is not null)
			foreach (var layer in _aura)
				layer.CreateTween().TweenProperty(layer, "self_modulate:a", 0f, 1.2f);
		if (GetNodeOrNull<CpuParticles2D>("Brasas") is { } brasas)
			brasas.Emitting = false;
		// He goes down (the hammer's crouch; the slam's kneeling frame if still armoured), darkens
		// and fades.
		if (Sprite is not null)
		{
			Sprite.Play(_phaseTwo ? "martillazo" : "golpe");
			Sprite.Pause();
			Sprite.Frame = 12;
		}
		Tween tween = Visual.CreateTween();
		tween.TweenProperty(Visual, "modulate", new Color(0.35f, 0.33f, 0.33f, 1f), 1.4f);
		tween.TweenInterval(perro is not null ? DueloSegundos : 1.2f);
		if (perro is not null)
			tween.TweenCallback(Callable.From(() => { if (IsInstanceValid(perro)) perro.Cancelar(); }));
		tween.TweenProperty(Visual, "modulate:a", 0f, 1.6f);
		tween.TweenCallback(Callable.From(QueueFree));
	}

	// ── Helpers ─────────────────────────────────────────────────────────────────────────────

	private void FaceTowardsPlayer()
	{
		var player = PlayerReads.Find(this);
		if (player is null)
			return;
		FacingRight = player.GlobalPosition.X >= GlobalPosition.X;
		Visual.Scale = new Vector2(FacingRight ? 1 : -1, 1);
	}

	private async Task<bool> PlayFrames(string anim, int from, int to, float fps)
	{
		int serial = _abortSerial;
		for (int f = from; f <= to; f++)
		{
			if (!IsInstanceValid(this) || IsQueuedForRemoval || serial != _abortSerial || Sprite is null)
				return false;
			if (Sprite.Animation != anim)
				Sprite.Play(anim);
			Sprite.Pause();
			Sprite.Frame = f;
			float elapsed = 0f;
			while (elapsed < 1f / fps)
			{
				await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
				if (!IsInstanceValid(this) || IsQueuedForRemoval || serial != _abortSerial)
					return false;
				elapsed += (float)GetPhysicsProcessDeltaTime();
			}
		}
		return true;
	}

	// Floor dust: a short burst of brown-grey puffs sliding out along the ground.
	private void Dust(Vector2 at, float size)
	{
		var parent = GetParent();
		if (parent is null)
			return;
		var dust = new CpuParticles2D
		{
			Name = "Polvo",
			Emitting = false,
			OneShot = true,
			Amount = (int)(18 * size),
			Lifetime = 0.9f,
			Explosiveness = 0.9f,
			Direction = new Vector2(0f, -1f),
			Spread = 80f,
			InitialVelocityMin = 40f * size,
			InitialVelocityMax = 140f * size,
			Gravity = new Vector2(0f, 120f),
			// Soft dots, never bare squares (feedback: no perfect-geometry FX).
			Texture = GD.Load<Texture2D>("res://resources/particles/SoftDotGradient.tres"),
			ScaleAmountMin = 0.1f * size,
			ScaleAmountMax = 0.28f * size,
			Color = new Color(0.55f, 0.48f, 0.4f, 0.45f),
			EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
			EmissionRectExtents = new Vector2(40f * size, 4f),
			ZIndex = 3,
		};
		var ramp = new Gradient();
		ramp.SetColor(0, new Color(1f, 1f, 1f, 1f));
		ramp.SetColor(1, new Color(1f, 1f, 1f, 0f));
		dust.ColorRamp = ramp;
		parent.AddChild(dust);
		dust.GlobalPosition = at + new Vector2(0f, -4f);
		dust.Emitting = true;
		GetTree().CreateTimer(1.4f).Timeout += () => { if (IsInstanceValid(dust)) dust.QueueFree(); };
	}

	private void Sparks(Vector2 at)
	{
		var parent = GetParent();
		if (parent is null)
			return;
		var sparks = new CpuParticles2D
		{
			Name = "Chispas",
			Emitting = false,
			OneShot = true,
			Amount = 14,
			Lifetime = 0.35f,
			Explosiveness = 1f,
			Spread = 180f,
			InitialVelocityMin = 120f,
			InitialVelocityMax = 260f,
			Gravity = new Vector2(0f, 500f),
			Texture = GD.Load<Texture2D>("res://resources/particles/SoftDotGradient.tres"),
			ScaleAmountMin = 0.08f,
			ScaleAmountMax = 0.16f,
			Color = new Color(1f, 0.85f, 0.45f, 1f),
			ZIndex = 5,
		};
		parent.AddChild(sparks);
		sparks.GlobalPosition = at;
		sparks.Emitting = true;
		GetTree().CreateTimer(0.8f).Timeout += () => { if (IsInstanceValid(sparks)) sparks.QueueFree(); };
	}
}
