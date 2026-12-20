using Godot;
using Metroidvania.Shared;

namespace Metroidvania.World;

// Boss.cs already provides the generic wander/retreat/lunge/combo/enrage chassis (see BossLobo).
// This only adds what makes THIS boss a spider: a ranged poison spit alongside its melee/lunge,
// and summoning spiderling reinforcements at HP breakpoints (rather than a repeating timer) so
// adds read as a deliberate phase change instead of an infinite spam mechanic.
//
// The spit used to be a web shot (plain Projectile, straight line); it's now PoisonSpit's same
// glob visual as the small spiders' own poison attack, just launched with ArcGravity=0 on its own
// scene (PoisonSpitBoss.tscn) so it still travels dead straight instead of lobbing — a boss-scale
// "spit," not a parabola — and scaled up 25% over the small spiders' version.
//
// This is the CuevaBosqueLobo1 encounter specifically — SpiderBossArena is a separate, independent
// boss (its own harder kit: no melee, escalating phases, infinite spiderling spam) that happens to
// reuse this scene as its starting point but diverges completely in SpiderBossArena.cs. Don't fold
// arena-only behavior back in here; this one stays as its own simpler fight.
public partial class SpiderBoss : Boss
{
	[Export] public PackedScene PoisonSpitScene;
	[Export] public float WebSpitRange = 280f;
	[Export] public float WebSpitCooldown = 3.5f;
	[Export] public float WebSpitReleaseDelay = 0.3f;
	[Export] public float WebSpitRecoverDuration = 0.3f;
	[Export] public float PoisonSpitSpeed = 220f;

	[Export] public PackedScene SpiderlingScene;
	[Export] public int SpiderlingsPerSummon = 2;
	[Export] public float SpiderlingSpreadX = 70f;
	[Export] public float[] SummonHealthThresholds = { 0.66f, 0.33f };

	// Neon-green blink before every attack (bite, lunge, spit) — same tell as the small spiders
	// (SpiderEnemy), its own copy here per the boss-uniqueness rule. SelfModulate + an additive glow,
	// so it never touches Visual.Modulate (enrage tint / SpiderBossArena's own glow live there).
	// The bite's own wind-up (AttackHitboxDelay, up to the sheet's strike frame) is the readable part,
	// so MeleeTelegraphLead stays tiny; the lunge lands fast and gets a real lead-in (LungeLead).
	[ExportGroup("Telegraph")]
	[Export] public Color TelegraphTint = new(0.55f, 3.2f, 0.75f, 1f);
	[Export] public Color TelegraphGlowColor = new(0.3f, 1f, 0.4f, 0.9f);
	[Export] public float TelegraphGlowScale = 2.6f;
	[Export] public int TelegraphBlinks = 3;
	[Export] public float MeleeTelegraphLead = 0.05f;
	[Export] public float LungeLead = 0.3f;

	// Voz y cuerpo de la araña de la cueva: los mismos sonidos de ElevenLabs que la de la arena
	// (Sonidos/Bosses/AranaGigante). La arena tiene los suyos (SpiderBossArenaFx) y apaga estos.
	[ExportGroup("Sonidos")]
	[Export] public string SonidosCategoria = "Bosses/AranaGigante";
	[Export] public float IntervaloPatas = 0.9f;
	[Export] public float SegundosPatas = 0.7f;
	[Export(PropertyHint.Range, "0,1")] public float ChanceQuejido = 0.45f;
	[Export] public float EsperaQuejido = 1.5f;
	protected virtual bool SonidosDeCueva => true;
	private float _patasTimer;
	private ulong _proximoQuejidoMsec;
	private bool _rugio;

	private Sprite2D _telegraphGlow;
	private Tween _telegraphTween;
	private float _webSpitCooldownTimer;	private bool _isWebSpitting;
	private int _nextSummonIndex;

	// The spider sheets only have "attack" (no "attack1") — Boss.cs's default is tuned for
	// BossLobo/BanditBoss's naming instead. On AranaGiganteSpriteFrames that clip is the rear-up and
	// slam: the front legs hit the ground on frame 11 at 13fps, which is the scene's AttackHitboxDelay.
	protected override string DefaultAttackAnimation => "attack";

	// Neutral here (this encounter's cooldown never changes) — exists purely so SpiderBossArena can
	// scale its own web spit faster per phase without touching this class or its private timer.
	protected virtual float WebSpitCooldownMultiplier => 1f;

	public override void _Ready()
	{
		base._Ready();
		if (IsQueuedForRemoval)
			return;

		_webSpitCooldownTimer = WebSpitCooldown * 0.5f;

		_telegraphGlow = new Sprite2D
		{
			Texture = GD.Load<Texture2D>("res://resources/particles/SoftDotGradient.tres"),
			Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
			Modulate = TelegraphGlowColor with { A = 0f },
			Scale = Vector2.One * TelegraphGlowScale,
			ShowBehindParent = true,
		};
		Visual.AddChild(_telegraphGlow);

		if (SonidosDeCueva)
		{
			Stats.HitTaken += _ => Quejido();
			Stats.Died += () => Sonido("Muerte");
		}
	}

	private void Sonido(string clave, float maxSegundos = 0f)
	{
		if (SonidosDeCueva)
			Sfx.PlayIfExistsAt(this, SonidosCategoria, clave, maxDistance: 1400f, maxSeconds: maxSegundos);
	}

	private void Quejido()
	{
		if (Stats.CurrentHealth <= 0 || Time.GetTicksMsec() < _proximoQuejidoMsec || GD.Randf() > ChanceQuejido)
			return;
		_proximoQuejidoMsec = Time.GetTicksMsec() + (ulong)(EsperaQuejido * 1000f);
		Sonido("Quejido");
	}

	// Ruge la primera vez que te ve; las patas suenan mientras camina (no cada paso: el clip ya trae varios).
	private void SonidosDeMovimiento(float delta)
	{
		if (!SonidosDeCueva)
			return;
		if (PlayerDetected && !_rugio)
		{
			_rugio = true;
			Sonido("Rugido", 1.2f);
		}
		if (!IsOnFloor() || Mathf.Abs(Velocity.X) <= 5f)
		{
			_patasTimer = 0f;
			return;
		}
		_patasTimer -= delta;
		if (_patasTimer > 0f)
			return;
		Sonido("Patas", SegundosPatas);
		_patasTimer = IntervaloPatas;
	}

	protected override float LungeTelegraphLead => LungeLead;
	protected override void OnAttackTelegraph(float duration)
	{
		Telegraph(duration);
		Sonido("Carga", duration + 0.1f);
	}

	private void Telegraph(float duration)
	{
		if (Sprite is null || duration <= 0f)
			return;
		_telegraphTween?.Kill();
		_telegraphTween = CreateTween();
		float half = duration / Mathf.Max(1, TelegraphBlinks) * 0.5f;
		for (int i = 0; i < TelegraphBlinks; i++)
		{
			_telegraphTween.TweenProperty(Sprite, "self_modulate", TelegraphTint, half);
			_telegraphTween.Parallel().TweenProperty(_telegraphGlow, "modulate:a", TelegraphGlowColor.A, half);
			_telegraphTween.TweenProperty(Sprite, "self_modulate", Colors.White, half);
			_telegraphTween.Parallel().TweenProperty(_telegraphGlow, "modulate:a", 0f, half);
		}
	}

	// Bite: blink over a short lead-in, then Boss.Attack's own (unchanged) timing.
	protected override async void Attack(bool isCombo = false)
	{
		float lead = isCombo ? MeleeTelegraphLead * 0.5f : MeleeTelegraphLead;
		if (lead > 0f)
		{
			_attacking = true;
			_canAttack = false;
			Telegraph(lead + AttackHitboxDelay);
			await ToSignal(GetTree().CreateTimer(lead), SceneTreeTimer.SignalName.Timeout);
			if (!IsInstanceValid(this) || IsQueuedForRemoval)
				return;
		}
		// A combo starts as the last swing's clip ends: without the reset Play() would carry on from
		// its last frame instead of winding up again.
		Sprite?.Stop();
		base.Attack(isCombo);
	}
	public override void _PhysicsProcess(double delta)
	{
		if (IsQueuedForRemoval)
			return;

		base._PhysicsProcess(delta);
		if (IsQueuedForRemoval)
			return;

		CheckSummonThreshold();
		SonidosDeMovimiento((float)delta);

		_webSpitCooldownTimer -= (float)delta;
		if (_isWebSpitting || _webSpitCooldownTimer > 0f || PoisonSpitScene is null)
			return;

		Node2D player = EnemyTargeting.Current(GetTree());
		if (player is null)
			return;

		float distance = Mathf.Abs(player.GlobalPosition.X - GlobalPosition.X);
		if (distance <= WebSpitRange)
			SpitWeb(player.GlobalPosition);
	}

	protected override void UpdateAnimation(Vector2 velocity)
	{
		if (_isWebSpitting)
		{
			// AranaGiganteSpriteFrames has its own spit clip; the arena's older sheet falls back to the bite.
			string spitAnimation = Sprite?.SpriteFrames?.HasAnimation("spit") == true ? "spit" : "attack";
			if (Sprite is not null && Sprite.Animation != spitAnimation)
				Sprite.Play(spitAnimation);
			return;
		}

		base.UpdateAnimation(velocity);
	}

	private void CheckSummonThreshold()
	{
		if (SpiderlingScene is null || _nextSummonIndex >= SummonHealthThresholds.Length)
			return;

		float threshold = SummonHealthThresholds[_nextSummonIndex];
		if (Stats.CurrentHealth > Stats.MaxHealth * threshold)
			return;

		_nextSummonIndex++;
		SummonSpiderlings();
	}

	private void SummonSpiderlings()
	{
		for (int i = 0; i < SpiderlingsPerSummon; i++)
		{
			Node spiderling = SpiderlingScene.Instantiate();
			if (spiderling is Enemy summoned)
				summoned.GrantsEcos = false;
			GetTree().CurrentScene.AddChild(spiderling);

			if (spiderling is Node2D spiderling2D)
			{
				float side = i % 2 == 0 ? 1f : -1f;
				float spread = SpiderlingSpreadX * (1 + i / 2);
				spiderling2D.GlobalPosition = GlobalPosition + new Vector2(side * spread, 0f);
			}
		}
	}

	// Hooks for SpiderBossArena's own spit FX/sounds; empty here so this encounter stays as it was.
	protected virtual float SpitWindupDuration => WebSpitReleaseDelay;
	protected virtual void OnSpitWindup(float duration) { }
	protected virtual void OnSpitReleased(PoisonSpit spit) { }

	private async void SpitWeb(Vector2 targetPosition)
	{
		_isWebSpitting = true;
		_webSpitCooldownTimer = WebSpitCooldown * WebSpitCooldownMultiplier;
		float windup = SpitWindupDuration;
		Telegraph(windup);
		OnSpitWindup(windup);

		await ToSignal(GetTree().CreateTimer(windup), SceneTreeTimer.SignalName.Timeout);
		if (!IsInstanceValid(this) || IsQueuedForRemoval)
			return;

		PoisonSpit spit = PoisonSpitScene.Instantiate<PoisonSpit>();
		GetTree().CurrentScene.AddChild(spit);
		spit.GlobalPosition = GlobalPosition;
		// ArcGravity is 0 on PoisonSpitBoss.tscn, so this straight-line velocity is the whole
		// trajectory — no lob, just a direct spit toward wherever the player was at release time.
		spit.Launch((targetPosition - GlobalPosition).Normalized() * PoisonSpitSpeed, Stats);
		Sonido("Escupitajo");
		OnSpitReleased(spit);

		await ToSignal(GetTree().CreateTimer(WebSpitRecoverDuration), SceneTreeTimer.SignalName.Timeout);
		if (IsInstanceValid(this))
			_isWebSpitting = false;
	}
}
