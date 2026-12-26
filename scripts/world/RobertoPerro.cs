using System.Threading.Tasks;
using Godot;
using Metroidvania.Player;
using Metroidvania.Save;
using Metroidvania.Shared;

namespace Metroidvania.World;

// Roberto, the Capataz's war dog (MinaN10). Built 2026-12-11 from the user's fight design: two
// health bars, the Capataz can't be hurt while Roberto lives, and killing Roberto is what makes
// him strip the armour. Its own class (boss-uniqueness rule).
//  * Starts asleep at the Capataz's feet (dormido loop), untouchable, until CapatazJefe.Despertar().
//  * Fight (PROVISIONAL — the real moveset is still to be designed with the user): runs at the
//    player and keeps him moving; when close it crouches (a growl + held frame = the tell) and
//    lunges with a bite. Only the bite hurts, no contact damage.
//  * Excavar (user's idea, 2026-12-11): when the player keeps his distance it digs in and goes
//    under. A mound of dirt chases him along the floor (untouchable meanwhile); under him it
//    stops, the earth bulges (last warning) and it bursts out jaws first. Caught: it shakes him
//    and bites until he mashes attack to break free or it throws him. Missed: it's left stuck
//    half out of the ground for a moment — the window to hit it.
//  * Death: it doesn't explode — it lies down (first sleeping frame, darkened) and stays there.
//    Muerto tells the Capataz.
// Not in the "boss" group (the camera/bar logic wants exactly one boss): its bar is the second
// one, through IJefeConCompanero.
public partial class RobertoPerro : Enemy
{
	[Signal] public delegate void MuertoEventHandler();

	// The Capataz's persistence id: once he's beaten, Roberto isn't there either.
	[Export] public string JefePersistenceId = "minan10_capataz";
	[Export] public float SpriteScale = 1.2f;

	[ExportGroup("Mordida (provisional)")]
	[Export] public float LungeRange = 230f;
	[Export] public float LungeMinRange = 40f;
	[Export] public float LungeSpeed = 520f;
	[Export] public float LungeTime = 0.32f;
	[Export] public float TellTime = 0.38f;
	[Export] public float LungeCooldown = 1.6f;
	[Export] public float Recovery = 0.45f;
	[Export] public float BiteReach = 70f;
	[Export] public float BiteHeight = 46f;
	// While the next bite recharges it keeps this far away, circling (it doesn't stand in the
	// sword's reach waiting).
	[Export] public float HoverDistance = 170f;

	// Delfrad, the first time it comes close (user, 2026-12-11).
	[Export] public string FraseCalmaKey = "PENSAR_CAPATAZ_PERRITO";
	[Export] public float FraseCalmaDistancia = 200f;

	[ExportGroup("Excavar")]
	[Export] public float ExcavarDesde = 150f;
	[Export] public float ExcavarCooldown = 7f;
	[Export] public float ExcavarPrimero = 4f;
	[Export] public float EscarbarTiempo = 0.75f;
	[Export] public float TuneladoVelocidad = 250f;
	[Export] public float TuneladoMaximo = 2.6f;
	[Export] public float AvisoSalida = 0.5f;
	[Export] public float SalidaImpulso = 420f;
	[Export] public float AgarreAlcanceX = 60f;
	[Export] public float AgarreAlcanceY = 70f;
	[Export] public float AgarreVentana = 0.3f;
	[Export] public int AgarreMordidas = 5;
	[Export] public float AgarreCadaMordida = 0.42f;
	// Each bite while held, as a fraction of its AttackPower (the player's Defense still applies).
	[Export] public float AgarreMultiplicador = 0.85f;
	[Export] public int AgarreZafarse = 6;
	[Export] public float AgarreLanzamiento = 480f;
	[Export] public float ExpuestoTiempo = 1.1f;
	[Export] public Color ColorTierra = new(0.62f, 0.47f, 0.33f, 1f);
	[Export] public Color ColorMonticulo = new(0.36f, 0.27f, 0.2f, 1f);

	private Hitbox _bite;
	private RectangleShape2D _biteShape;
	private bool _asleep = true;
	private bool _busy;
	private float _cooldown = 1.2f;
	private int _abortSerial;
	private float _excavarCooldown;
	private bool _bajoTierra;
	private CpuParticles2D _tierra;
	private CpuParticles2D _monticulo;
	private Metroidvania.Player.Player _agarrado;
	private bool _dijoCalma;

	public bool Dormido => _asleep;

	public override void _Ready()
	{
		base._Ready();
		if (IsQueuedForRemoval)
			return;
		_biteShape = new RectangleShape2D { Size = new Vector2(BiteReach, BiteHeight) };
		_bite = new Hitbox { Name = "MordidaHitbox", CollisionLayer = 0, CollisionMask = 2 };
		_bite.AddChild(new CollisionShape2D { Name = "CollisionShape2D", Shape = _biteShape, Disabled = true });
		AddChild(_bite);
		// Camera focus for the cinematic's reaction shot: its head (facing right; flips with it).
		Visual.AddChild(new Marker2D { Name = "Foco", Position = new Vector2(30f, -40f) });
		Stats.ExternalInvulnerable = true;
		Sprite?.Play("dormido");
		// Dirt thrown up while it digs and over the mound while it tunnels.
		_tierra = new CpuParticles2D
		{
			Name = "Tierra",
			Texture = GD.Load<Texture2D>("res://resources/particles/SoftDotGradient.tres"),
			Emitting = false,
			Amount = 26,
			Lifetime = 0.55f,
			EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
			EmissionRectExtents = new Vector2(16f, 2f),
			Direction = Vector2.Up,
			Spread = 38f,
			Gravity = new Vector2(0f, 900f),
			InitialVelocityMin = 90f,
			InitialVelocityMax = 230f,
			ScaleAmountMin = 0.05f,
			ScaleAmountMax = 0.12f,
			Color = ColorTierra,
			ZIndex = 2,
		};
		AddChild(_tierra);
		// The mound itself: a dense, low churn of clods that reads as a bump moving along the floor.
		_monticulo = new CpuParticles2D
		{
			Name = "Monticulo",
			Texture = _tierra.Texture,
			Emitting = false,
			Amount = 40,
			Lifetime = 0.35f,
			EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
			EmissionRectExtents = new Vector2(22f, 1f),
			Direction = Vector2.Up,
			Spread = 25f,
			Gravity = new Vector2(0f, 600f),
			InitialVelocityMin = 30f,
			InitialVelocityMax = 90f,
			ScaleAmountMin = 0.12f,
			ScaleAmountMax = 0.22f,
			Color = ColorMonticulo,
			ZIndex = 2,
		};
		AddChild(_monticulo);
	}

	protected override bool IsDefeated() => SaveManager.Instance.IsBossDefeated(JefePersistenceId);

	protected override bool ContactDamageEnabled => false;
	protected override bool CanTurnToFacePlayer => !_asleep && !_busy;
	protected override bool CanChase => !_asleep;

	// The Capataz's "...Roberto." wakes it: eyes open, it stands and growls. Still harmless until
	// Pelear() (the cinematic isn't over yet).
	public async Task Despertar()
	{
		if (!_asleep || Sprite is null)
			return;
		Sprite.Play("despertar");
		Sfx.PlayIfExistsAt(this, VoiceCategory, "Gruñido", 1600f, 1.6f);
		await ToSignal(Sprite, AnimatedSprite2D.SignalName.AnimationFinished);
		if (IsInstanceValid(this) && Sprite.Animation == "despertar")
			Sprite.Play("idle");
	}

	public void Pelear()
	{
		if (IsQueuedForRemoval)
			return;
		_asleep = false;
		Stats.ExternalInvulnerable = false;
		DetectionRange = 3000f;
		if (Sprite is not null && (Sprite.Animation == "dormido" || Sprite.Animation == "despertar"))
			Sprite.Play("idle");
		_cooldown = 0.8f;
		_excavarCooldown = ExcavarPrimero;
	}

	protected override void OnDefeated()
	{
		_abortSerial++;
		SoltarAgarrado(0f);
		_bajoTierra = false;
		Contacto(true);
		if (_tierra is not null)
			_tierra.Emitting = false;
		if (_monticulo is not null)
			_monticulo.Emitting = false;
		Visual.Visible = true;
		Visual.Position = Vector2.Zero;
		_bite.CallDeferred(Hitbox.MethodName.Deactivate);
		DisableForDeath();
		DropBody();
		EmitSignal(SignalName.Muerto);
		if (Sprite is null)
			return;
		// Lies down where it fell: the first sleeping frame, darkened, never moving again.
		Sprite.Play("dormido");
		Sprite.Pause();
		Sprite.Frame = 0;
		Visual.CreateTween().TweenProperty(Visual, "modulate", new Color(0.45f, 0.42f, 0.42f, 1f), 1.2f);
	}

	public override void _PhysicsProcess(double delta)
	{
		if (IsQueuedForRemoval)
			return;
		_cooldown -= (float)delta;
		_excavarCooldown -= (float)delta;
		if (_busy)
		{
			// The lunge drives its own velocity; just fall and slide.
			Vector2 v = Velocity;
			v.Y = IsOnFloor() && v.Y >= 0f ? 0f : v.Y + Gravity * (float)delta;
			Velocity = v;
			MoveAndSlide();
			return;
		}
		base._PhysicsProcess(delta);
		if (_asleep || !PlayerDetected || !IsOnFloor())
			return;
		var player = PlayerReads.Find(this);
		if (player is null)
			return;
		float distance = Mathf.Abs(player.GlobalPosition.X - GlobalPosition.X);
		if (!_dijoCalma && distance < FraseCalmaDistancia && !Sfx.IsVoicePlaying && !string.IsNullOrEmpty(FraseCalmaKey))
		{
			_dijoCalma = true;
			player.SayThought(new[] { FraseCalmaKey }, ignoreCooldown: true);
		}
		// Only after a player on the same floor (it can't come up under a plank).
		bool mismoPiso = player.IsOnFloor() && Mathf.Abs(player.GlobalPosition.Y - GlobalPosition.Y) < 40f;
		if (_excavarCooldown <= 0f && distance >= ExcavarDesde && mismoPiso)
			_ = Excavar();
		else if (_cooldown <= 0f && distance <= LungeRange && distance >= LungeMinRange)
			_ = Lunge(player);
	}

	protected override float ComputeMoveX(Node2D player, float distanceX, float currentVelocityX, double delta)
	{
		if (_asleep)
			return 0f;
		float toward = Mathf.Sign(distanceX);
		float keep = _cooldown > 0.3f ? HoverDistance : LungeRange * 0.8f;
		float abs = Mathf.Abs(distanceX);
		if (abs > keep + 20f && CanStepTo(toward))
			return toward * MoveSpeed;
		// Too close while recharging: back off a little (it doesn't trade blows with the sword).
		if (abs < keep - 60f && _cooldown > 0.3f && CanStepTo(-toward))
			return -toward * MoveSpeed * 0.7f;
		return Mathf.MoveToward(currentVelocityX, 0f, MoveSpeed);
	}

	protected override void UpdateAnimation(Vector2 velocity)
	{
		if (Sprite is null || _asleep || _busy)
			return;
		float speed = Mathf.Abs(velocity.X);
		string anim = speed > MoveSpeed * 0.75f ? "run" : speed > 5f ? "walk" : "idle";
		if (Sprite.Animation != anim)
			Sprite.Play(anim);
	}

	// Tell: it stops, crouches on a held idle frame and growls; then it flies at him with the jaws
	// open (run frames, fast) and the bite live for the whole leap.
	private async Task Lunge(Metroidvania.Player.Player player)
	{
		_busy = true;
		_cooldown = LungeCooldown;
		FaceTowards(player.GlobalPosition.X);
		float dir = FacingRight ? 1f : -1f;
		Velocity = new Vector2(0f, Velocity.Y);
		Sprite.Play("idle");
		Sprite.Pause();
		Sprite.Frame = 0;
		Visual.Scale = new Vector2(dir * 1.04f, 0.94f);
		Sfx.PlayIfExistsAt(this, VoiceCategory, "Gruñido", 1600f, 0.8f);
		if (!await Wait(TellTime))
			return;
		Visual.Scale = new Vector2(dir, 1f);
		Sprite.Play("run");
		Sprite.SpeedScale = 1.6f;
		Sfx.PlayIfExistsAt(this, VoiceCategory, "Ataque", 1600f, 0.8f);
		_biteShape.Size = new Vector2(BiteReach, BiteHeight);
		_bite.Position = new Vector2(dir * (BodyHalfWidth + BiteReach * 0.5f), -BiteHeight * 0.5f - 6f);
		_bite.Activate(Stats);
		Velocity = new Vector2(dir * LungeSpeed, -120f);
		if (!await Wait(LungeTime))
			return;
		_bite.Deactivate();
		Sprite.SpeedScale = 1f;
		Velocity = new Vector2(0f, Velocity.Y);
		Sprite.Play("idle");
		if (await Wait(Recovery))
			_busy = false;
	}

	// ── Excavar ─────────────────────────────────────────────────────────────────────────────

	private async Task Excavar()
	{
		_busy = true;
		_excavarCooldown = ExcavarCooldown;
		_cooldown = Mathf.Max(_cooldown, 1f);
		var player = PlayerReads.Find(this);
		if (player is null)
		{
			_busy = false;
			return;
		}
		FaceTowards(player.GlobalPosition.X);
		Velocity = new Vector2(0f, Velocity.Y);

		// 1. Digs in, dirt flying behind it.
		Sprite.Play("escarbar");
		Sfx.PlayIfExistsAt(this, VoiceCategory, "Gruñido", 1600f, 0.8f);
		_tierra.Position = new Vector2((FacingRight ? 1f : -1f) * 30f, 0f);
		_tierra.Direction = new Vector2(FacingRight ? -0.6f : 0.6f, -1f);
		_tierra.Emitting = true;
		for (float t = 0f; t < EscarbarTiempo; t += 0.25f)
		{
			Sfx.PlayIfExistsAt(this, "Footsteps/Dirt", "Dirt Run", 1400f);
			if (!await Wait(0.25f))
				return;
		}

		// 2. Sinks: squashed into the ground in a burst of dirt, and it's gone.
		_bajoTierra = true;
		Stats.ExternalInvulnerable = true;
		// Underground it has no body to bump: the player's soft separation would drag him away
		// from the mound (he'd dodge without doing anything).
		Contacto(false);
		Tierra(GlobalPosition, 18, 1f);
		Sfx.PlayIfExistsAt(this, "Footsteps/Dirt", "Dirt Land", 1600f);
		float dir = FacingRight ? 1f : -1f;
		Tween hundir = Visual.CreateTween().SetParallel();
		hundir.TweenProperty(Visual, "scale", new Vector2(dir * 1.15f, 0.15f), 0.2f);
		hundir.TweenProperty(Visual, "modulate:a", 0f, 0.2f);
		if (!await Wait(0.2f))
			return;
		// Stop the sink tween before restoring it, or its last step lands after this and leaves it
		// squashed and see-through for the rest of the move.
		hundir.Kill();
		Visual.Visible = false;
		Visual.Scale = new Vector2(dir, 1f);
		Visual.Modulate = Colors.White;

		// 3. The mound runs after him along the floor.
		_tierra.Position = Vector2.Zero;
		_tierra.Direction = Vector2.Up;
		_monticulo.Emitting = true;
		float elapsed = 0f;
		float paso = 0f;
		while (elapsed < TuneladoMaximo)
		{
			player = PlayerReads.Find(this);
			if (player is null)
				break;
			float dx = player.GlobalPosition.X - GlobalPosition.X;
			if (Mathf.Abs(dx) < 14f)
				break;
			float toward = Mathf.Sign(dx);
			FacingRight = toward > 0f;
			Velocity = new Vector2(CanStepTo(toward) ? toward * TuneladoVelocidad : 0f, Velocity.Y);
			paso -= (float)GetPhysicsProcessDeltaTime();
			if (paso <= 0f)
			{
				paso = 0.3f;
				Sfx.PlayIfExistsAt(this, "Footsteps/Dirt", "Dirt Run", 1400f);
			}
			if (!await Wait(0f))
				return;
			elapsed += (float)GetPhysicsProcessDeltaTime();
		}
		Velocity = new Vector2(0f, Velocity.Y);

		// 4. Stops under him: the earth swells and shakes — the last warning; move now.
		_tierra.InitialVelocityMax = 320f;
		_tierra.EmissionRectExtents = new Vector2(26f, 2f);
		PlayerReads.Find(this)?.ShakeCamera(2.5f, AvisoSalida);
		Sfx.PlayIfExistsAt(this, VoiceCategory, "Gruñido", 1600f, 0.8f);
		if (!await Wait(AvisoSalida))
			return;
		_tierra.Emitting = false;
		_monticulo.Emitting = false;
		_tierra.InitialVelocityMax = 230f;
		_tierra.EmissionRectExtents = new Vector2(16f, 2f);

		// 5. Bursts out jaws first.
		_bajoTierra = false;
		Contacto(true);
		Visual.Visible = true;
		Visual.Position = new Vector2(0f, 40f);
		Visual.CreateTween().TweenProperty(Visual, "position", Vector2.Zero, 0.1f);
		Sprite.Play("salir");
		Tierra(GlobalPosition, 30, 1.4f);
		Sfx.PlayIfExistsAt(this, "Footsteps/Dirt", "Dirt Land", 1800f);
		Sfx.PlayIfExistsAt(this, VoiceCategory, "Ataque", 1600f, 0.8f);
		PlayerReads.Find(this)?.ShakeCamera(5f, 0.2f);
		Velocity = new Vector2(0f, -SalidaImpulso);
		Stats.ExternalInvulnerable = false;
		Metroidvania.Player.Player atrapado = null;
		elapsed = 0f;
		while (elapsed < AgarreVentana)
		{
			player = PlayerReads.Find(this);
			if (player?.GetNodeOrNull<Stats>("Stats") is { } stats && !stats.IsInvulnerable && !player.Atrapado)
			{
				Vector2 rel = player.GlobalPosition - GlobalPosition;
				if (Mathf.Abs(rel.X) < AgarreAlcanceX && rel.Y > -AgarreAlcanceY && rel.Y < 30f)
				{
					atrapado = player;
					break;
				}
			}
			if (!await Wait(0f))
				return;
			elapsed += (float)GetPhysicsProcessDeltaTime();
		}

		if (atrapado is null)
		{
			// Missed: it drops back and sits there stuck, dirt still falling off it. Hit it now.
			while (!IsOnFloor())
				if (!await Wait(0f))
					return;
			Velocity = new Vector2(0f, Velocity.Y);
			Tierra(GlobalPosition, 10, 0.6f);
			Sprite.Play("idle");
			Sprite.Pause();
			Sprite.Frame = 0;
			Visual.Scale = new Vector2(FacingRight ? 1.06f : -1.06f, 0.9f);
			if (!await Wait(ExpuestoTiempo))
				return;
			Visual.Scale = new Vector2(FacingRight ? 1f : -1f, 1f);
			Sprite.Play("idle");
			_busy = false;
			return;
		}
		await Agarre(atrapado);
	}

	// Caught: clamped by the leg, shaken and bitten. Mash attack to break free.
	private async Task Agarre(Metroidvania.Player.Player player)
	{
		_agarrado = player;
		player.Atrapado = true;
		player.Snare(AgarreMordidas * AgarreCadaMordida + 1f);
		FaceTowards(player.GlobalPosition.X);
		float dir = FacingRight ? 1f : -1f;
		// Lands with him in its jaws.
		while (!IsOnFloor())
		{
			if (!await Wait(0f))
				return;
			if (IsInstanceValid(player))
			{
				player.GlobalPosition = GlobalPosition + new Vector2(dir * 52f, 0f);
				player.Velocity = Vector2.Zero;
			}
		}
		Velocity = Vector2.Zero;
		Sprite.Play("morder");
		Vector2 sujeto = GlobalPosition + new Vector2(dir * 52f, 0f);
		int mordidas = 0;
		int golpes = 0;
		float elapsed = 0f;
		bool zafado = false;
		while (mordidas < AgarreMordidas)
		{
			if (!await Wait(0f) || !IsInstanceValid(player))
				return;
			elapsed += (float)GetPhysicsProcessDeltaTime();
			// Shaken side to side in its jaws.
			player.GlobalPosition = sujeto + new Vector2(Mathf.Sin(elapsed * 38f) * 4f, 0f);
			player.Velocity = Vector2.Zero;
			if (Input.IsActionJustPressed("attack"))
			{
				golpes++;
				Visual.Position = new Vector2(-dir * 3f, 0f);
				Visual.CreateTween().TweenProperty(Visual, "position", Vector2.Zero, 0.08f);
				if (golpes >= AgarreZafarse)
				{
					zafado = true;
					break;
				}
			}
			if (elapsed >= AgarreCadaMordida * (mordidas + 1))
			{
				mordidas++;
				Morder(player);
			}
		}

		if (zafado)
		{
			// Broke free: it yelps and lets go, staggered — the punish.
			SoltarAgarrado(dir * 220f);
			Sfx.PlayIfExistsAt(this, VoiceCategory, "Golpeado", 1600f, 0.8f);
			Velocity = new Vector2(-dir * 160f, -120f);
			Sprite.Play("idle");
			Sprite.Pause();
			Sprite.Frame = 0;
			if (!await Wait(ExpuestoTiempo))
				return;
		}
		else
		{
			// Done chewing: a last shake and it flings him away.
			Sfx.PlayIfExistsAt(this, VoiceCategory, "Ataque", 1600f, 0.8f);
			SoltarAgarrado(0f);
			if (IsInstanceValid(player))
				player.ApplyKnockbackThroughBlock(new Vector2(dir, -0.6f).Normalized(), AgarreLanzamiento);
			if (!await Wait(Recovery))
				return;
		}
		Sprite.Play("idle");
		_busy = false;
	}

	// A bite while he's held: ignores parry and i-frames (he's in its jaws).
	private void Morder(Metroidvania.Player.Player player)
	{
		if (player.GetNodeOrNull<Stats>("Stats") is not { } stats)
			return;
		System.Func<bool> interceptor = stats.IncomingHitInterceptor;
		stats.IncomingHitInterceptor = null;
		stats.TakeDamage(Mathf.RoundToInt(Stats.AttackPower * AgarreMultiplicador), ignoreInvulnerability: true, armInvulnerability: false);
		stats.IncomingHitInterceptor = interceptor;
		BloodEffect.SpawnAt(this, player.GlobalPosition + new Vector2(0f, -20f));
		Sfx.PlayAt(this, "Combat/Sword", "Sword Impact Hit", 1600f);
		player.ShakeCamera(3f, 0.1f);
	}

	private void SoltarAgarrado(float empujeX)
	{
		if (_agarrado is null)
			return;
		if (IsInstanceValid(_agarrado))
		{
			_agarrado.Atrapado = false;
			_agarrado.ReleaseSnare();
			if (empujeX != 0f)
				_agarrado.Velocity = new Vector2(empujeX, -140f);
		}
		_agarrado = null;
	}

	private void Contacto(bool on)
	{
		if (GetNodeOrNull<Area2D>("ContactArea") is { } contact)
			contact.SetDeferred(Area2D.PropertyName.Monitoring, on);
	}

	// A one-shot burst of dirt at a spot on the floor.
	private void Tierra(Vector2 at, int amount, float fuerza)
	{
		if (GetParent() is not Node2D room)
			return;
		var burst = new CpuParticles2D
		{
			Name = "TierraEstallido",
			Texture = _tierra.Texture,
			OneShot = true,
			Explosiveness = 0.9f,
			Amount = amount,
			Lifetime = 0.7f,
			EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
			EmissionRectExtents = new Vector2(30f, 2f),
			Direction = Vector2.Up,
			Spread = 55f,
			Gravity = new Vector2(0f, 900f),
			InitialVelocityMin = 120f * fuerza,
			InitialVelocityMax = 300f * fuerza,
			ScaleAmountMin = 0.06f,
			ScaleAmountMax = 0.15f,
			Color = ColorTierra,
			ZIndex = 2,
		};
		room.AddChild(burst);
		burst.GlobalPosition = at;
		burst.Emitting = true;
		GetTree().CreateTimer(1.2f).Timeout += () => { if (IsInstanceValid(burst)) burst.QueueFree(); };
	}

	private void FaceTowards(float x)
	{
		FacingRight = x >= GlobalPosition.X;
		Visual.Scale = new Vector2(FacingRight ? 1 : -1, 1);
	}

	public override void _ExitTree()
	{
		SoltarAgarrado(0f);
		base._ExitTree();
	}

	private async Task<bool> Wait(float seconds)
	{
		int serial = _abortSerial;
		float elapsed = 0f;
		do
		{
			if (!IsInsideTree())
				return false;
			await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
			if (!IsInstanceValid(this) || IsQueuedForRemoval || !IsInsideTree() || serial != _abortSerial)
				return false;
			elapsed += (float)GetPhysicsProcessDeltaTime();
		} while (elapsed < seconds);
		return true;
	}
}
