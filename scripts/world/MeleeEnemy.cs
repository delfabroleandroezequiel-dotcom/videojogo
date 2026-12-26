using Godot;
using System.Threading.Tasks;
using Metroidvania.Player;

namespace Metroidvania.World;

public partial class MeleeEnemy : Enemy
{
	[Export] public float AttackRange = 40f;
	[Export] public float AttackCooldown = 1f;
	[Export] public float AttackDuration = 0.3f;
	[Export] public float AttackAnimDuration = 0.5f;
	[Export] public float AttackSpriteYOffset = -9f;
	[Export] public float AttackHitboxReach = 24f;

	// Which frame of the "attack" animation actually shows the weapon raised — varies per sprite
	// sheet (WarriorEnemy's is frame 1, OrcEnemy's is also frame 1 — its frame 4 looks like a
	// raised pose in isolation but is actually the recovery pose *after* the swing arc, not the
	// wind-up before it). Set per subclass instance to whichever frame index is the raised pose,
	// and check the actual sheet order, not just how a frame looks on its own.
	[Export] public int TelegraphFrame;

	// Randomizes each cooldown by +/-15% so a room full of the same enemy doesn't swing in
	// mechanical lockstep, and so the player can't metronome-time a dodge against it.
	[Export] public float AttackCooldownJitter = 0.15f;

	// A raised block isn't a free hit — most of the time this enemy holds off instead of
	// swinging straight into a shield, waiting for the block to drop. It still throws an
	// occasional attack anyway so a permanently-turtling player doesn't get a free eternal
	// stalemate, and it never bothers swinging at a dashing (i-framed) player at all.
	[Export] public float BlockEngageChance = 0.25f;

	// When another enemy already holds the shared attack slot (see EnemyCombatCoordinator),
	// this one backs off to this multiple of AttackRange instead of pressing to melee distance
	// and standing there uselessly — reads as "taking its turn" rather than a frozen mob.
	[Export] public float DenialStandoffMultiplier = 1.6f;
	[Export] public float DenialRetryDelay = 0.45f;

	// Poise reaction (see Enemy.TakePoiseDamage): light melee enemies get knocked out of their swing
	// by any hit; heavies (HyperArmorWhileAttacking) shrug hits off while committed to an attack and
	// only flinch between swings. A cancelled swing's hitbox stays dead for InterruptedAttackLockout
	// — the attack coroutine (and any subclass windup wrapped around it) keeps running on its own
	// timers and would otherwise land the cancelled hit late — and the next attack waits
	// FlinchDuration + InterruptedAttackLockout before it can start.
	[Export] public bool HyperArmorWhileAttacking;
	[Export] public float InterruptedAttackLockout = 0.7f;

	// Exposed protected (not private) so a per-enemy-type subclass (e.g. OrcEnemy) can layer its
	// own commit conditions/telegraph on top of Attack() without duplicating the hitbox/cooldown
	// plumbing every melee enemy shares — see ReadyToCommitAttack and Attack below.
	protected Hitbox AttackHitbox;
	protected bool Attacking;
	protected bool CanAttack = true;
	private float _yieldTimer;
	// Bumped by InterruptAttack; an attack started under an older value was cancelled.
	private int _attackEpoch;
	private int _runningAttackEpoch;
	private int _interruptRunId;

	// Opt-in "smart enemy" toolkit for subclasses that want it (the bandits): player reads updated
	// every frame, a safe evasive hop, a way to attack on demand (punishes, anti-air) with a
	// shorter wind-up, and ledge-safe spacing. Unused by default — enemies that don't call these
	// behave exactly as before.
	protected readonly DashWatcher Dash = new();
	protected readonly WhiffWatcher Whiff = new();
	protected Metroidvania.Player.Player PlayerRef;
	protected bool Hopping;
	// Multiplier a subclass's own wind-up/telegraph should apply to its next Attack() (punish and
	// anti-air attacks come out faster); Attack() implementations read it and reset it to 1.
	protected float WindupScale = 1f;
	// The sprite's Y as placed in the scene (feet on the floor). AttackSpriteYOffset is relative to it,
	// and attacks return the sprite here, not to 0 — sheets lowered in the scene (Bandido5Garrote 10.6)
	// used to pop up and stay floating after their first swing.
	private float _spriteRestY;
	private static readonly RandomNumberGenerator JitterRng = new();

	static MeleeEnemy()
	{
		JitterRng.Randomize();
	}

	public override void _Ready()
	{
		base._Ready();
		if (IsQueuedForRemoval)
			return;

		StopDistance = AttackRange * 0.8f;
		AttackHitbox = GetNode<Hitbox>("AttackHitbox");
		_spriteRestY = Sprite?.Position.Y ?? 0f;
		Stats.HitTaken += _ => Whiff.NotifyHitTaken();
	}

	public override void _PhysicsProcess(double delta)
	{
		if (IsQueuedForRemoval)
			return;

		PlayerRef = PlayerReads.Find(this);
		Dash.Update(PlayerRef, (float)delta);
		Whiff.Update(PlayerRef, (float)delta);

		if (_yieldTimer > 0f)
		{
			_yieldTimer -= (float)delta;
			StopDistance = AttackRange * DenialStandoffMultiplier;
		}
		else
		{
			StopDistance = AttackRange * 0.8f;
		}

		// Rozando la pared del escalón, MoveAndSlide le borra la X: se la devolvemos cada cuadro para
		// que pase por encima del borde (la simulación del salto asume esa misma X constante).
		if (_saltoPersecucionActivo && Hopping)
			Velocity = new Vector2(_velXSalto, Velocity.Y);

		base._PhysicsProcess(delta);
		if (IsQueuedForRemoval)
			return;

		if (Hopping && IsOnFloor() && Velocity.Y >= 0f)
		{
			Hopping = false;
			if (_saltoPersecucionActivo)
				_saltoPersecucionCooldown = SaltoPersecucionCooldown;
		}
		if (!Hopping)
			_saltoPersecucionActivo = false;

		ActualizarSaltoPersecucion((float)delta);

		if (Attacking || !CanAttack || _yieldTimer > 0f || Hopping || IsFlinching || Sobresaltado || Distraido)
			return;

		Node2D playerNode = CurrentTarget();
		if (playerNode is null)
			return;

		float distanceX = Mathf.Abs(playerNode.GlobalPosition.X - GlobalPosition.X);
		if (distanceX > AttackRange)
			return;

		if (playerNode is Metroidvania.Player.Player player)
		{
			if (player.IsDashing)
				return;

			if (player.IsBlocking && JitterRng.Randf() > BlockEngageChance)
			{
				_yieldTimer = DenialRetryDelay;
				return;
			}
		}

		// Checked before reserving the shared attack slot — a subclass still settling into its
		// own commit condition (e.g. OrcEnemy's SettleDelay) shouldn't hold the slot hostage from
		// whichever other enemy is actually ready to swing right now.
		if (!ReadyToCommitAttack())
			return;

		if (!EnemyCombatCoordinator.TryAcquireAttackSlot())
		{
			_yieldTimer = DenialRetryDelay;
			return;
		}

		HoldingAttackSlot = true;
		_runningAttackEpoch = _attackEpoch;
		_ = Attack();
	}

	// Default: always ready the instant range/dash/block checks pass (this is SpiderEnemy's
	// current behavior, unchanged). Override to add a per-enemy-type extra commit condition —
	// e.g. requiring the enemy to have actually stopped moving for a beat first.
	protected virtual bool ReadyToCommitAttack() => true;

	protected override float ComputeMoveX(Node2D player, float distanceX, float currentVelocityX, double delta) =>
		Hopping ? currentVelocityX : base.ComputeMoveX(player, distanceX, currentVelocityX, delta);

	// Starts an attack right now (reactions: punishes, anti-air), skipping the normal range/commit
	// checks but still respecting the cooldown and the shared attack slot.
	protected bool TryAttackNow(float windupScale = 1f)
	{
		if (Attacking || !CanAttack || Hopping || !IsOnFloor() || IsFlinching || Sobresaltado || Distraido)
			return false;
		if (!EnemyCombatCoordinator.TryAcquireAttackSlot())
			return false;

		HoldingAttackSlot = true;
		WindupScale = windupScale;
		_runningAttackEpoch = _attackEpoch;
		_ = Attack();
		return true;
	}

	// Jumps with launchVelocity only if the arc lands on ground (never into a pit).
	protected bool TryHop(Vector2 launchVelocity, float maxDrop = 40f)
	{
		if (Hopping || Attacking || IsFlinching || !IsOnFloor() || !LandsSafely(launchVelocity, maxDrop))
			return false;
		Velocity = launchVelocity;
		Hopping = true;
		return true;
	}

	protected bool AttackWasInterrupted => _runningAttackEpoch != _attackEpoch;

	// ── Salto de persecución ──
	// Si persigue al jugador y queda trabado contra un escalón (jugador arriba) o en un borde (jugador
	// abajo), salta para subir o bajar. Antes simula el arco con colisión real: nunca salta a un pozo,
	// contra el techo ni a un escalón que no alcanza. Los jefes nunca lo usan (tienen su propio movimiento).
	[Export] public bool PuedeSaltarPersiguiendo = true;
	[Export] public float AlturaSaltoMax = 110f;
	[Export] public float CaidaMax = 220f;
	[Export] public float SaltoPersecucionEspera = 0.25f;
	[Export] public float SaltoPersecucionCooldown = 0.8f;
	private float _trabadoTimer;
	private float _saltoPersecucionCooldown;
	private bool _saltoPersecucionActivo;
	private float _velXSalto;
	private const float DesnivelMinimo = 24f;
	private static readonly float[] FactoresVelX = { 1f, 0.8f, 1.3f, 0.5f };

	private void ActualizarSaltoPersecucion(float dt)
	{
		_saltoPersecucionCooldown -= dt;
		if (!PuedeSaltarPersiguiendo || IsInGroup("boss") || !PlayerDetected || Hopping || Attacking
			|| !IsOnFloor() || IsFlinching || Sobresaltado || Distraido)
		{
			_trabadoTimer = 0f;
			return;
		}

		Node2D target = CurrentTarget();
		if (target is null)
		{
			_trabadoTimer = 0f;
			return;
		}

		float dx = target.GlobalPosition.X - GlobalPosition.X;
		float dy = target.GlobalPosition.Y - GlobalPosition.Y; // > 0: el jugador está más abajo
		float toward = Mathf.Sign(dx);
		if (toward == 0f || Mathf.Abs(dx) <= StopDistance || CanStepTo(toward))
		{
			_trabadoTimer = 0f;
			return;
		}

		_trabadoTimer += dt;
		if (_trabadoTimer < SaltoPersecucionEspera || _saltoPersecucionCooldown > 0f)
			return;

		// Sin piso adelante = borde; con piso = algo lo frena (pared, escalón, a veces a unos px de él).
		bool pared = HasGroundAhead(toward);
		if (pared && dy < DesnivelMinimo)
			IntentarSaltoArriba(toward);
		else if (!pared && dy > DesnivelMinimo)
			IntentarSaltoAbajo(toward);

		_trabadoTimer = 0f;
		// Si no encontró salto posible, no vuelve a calcular cada cuadro.
		_saltoPersecucionCooldown = SaltoPersecucionCooldown;
	}

	private bool IntentarSaltoArriba(float toward)
	{
		// Altura del escalón: el primer alto al que el cuerpo levantado ya no choca al avanzar.
		// 40 px: a veces se planta un poco antes de la pared (StopDistance, LedgeCheck).
		var paso = new Vector2(toward * 40f, 0f);
		if (!TestMove(GlobalTransform, paso))
			return false; // no hay pared cerca: lo frena otra cosa
		float altura = -1f;
		for (float h = 8f; h <= AlturaSaltoMax; h += 8f)
		{
			if (TestMove(GlobalTransform, new Vector2(0f, -h)))
				return false; // techo antes de llegar a esa altura
			if (!TestMove(GlobalTransform.Translated(new Vector2(0f, -h)), paso))
			{
				altura = h;
				break;
			}
		}
		if (altura < 0f)
			return false;

		float feetY = GlobalPosition.Y;
		float vy = -Mathf.Sqrt(2f * Gravity * (altura + 14f));
		foreach (float f in FactoresVelX)
		{
			var launch = new Vector2(toward * MoveSpeed * f, vy);
			if (SimularAterrizaje(launch, out float aterrizaY) && aterrizaY < feetY - 10f)
				return Saltar(launch);
		}
		return false;
	}

	private bool IntentarSaltoAbajo(float toward)
	{
		float feetY = GlobalPosition.Y;
		foreach (float vy in new[] { -150f, -200f, -100f })
		{
			foreach (float f in FactoresVelX)
			{
				var launch = new Vector2(toward * MoveSpeed * f, vy);
				if (SimularAterrizaje(launch, out float aterrizaY) && aterrizaY > feetY + 10f
					&& aterrizaY <= feetY + CaidaMax)
					return Saltar(launch);
			}
		}
		return false;
	}

	private bool Saltar(Vector2 launch)
	{
		Velocity = launch;
		Hopping = true;
		_saltoPersecucionActivo = true;
		_velXSalto = launch.X;
		return true;
	}

	// Simula el salto con la colisión del cuerpo (se desliza por paredes como MoveAndSlide) y devuelve
	// la Y del origen donde se apoya. Falso si no toca piso en 2 s (pozo) o si cae más que CaidaMax.
	private bool SimularAterrizaje(Vector2 launch, out float aterrizaY)
	{
		const float step = 1f / 60f;
		Transform2D probe = GlobalTransform;
		Vector2 velocity = launch;
		var col = new KinematicCollision2D();
		for (float t = 0f; t < 2f; t += step)
		{
			velocity.Y += Gravity * step;
			Vector2 motion = velocity * step;
			if (TestMove(probe, motion, col))
			{
				probe.Origin += col.GetTravel();
				Vector2 n = col.GetNormal();
				if (n.Y < -0.7f && velocity.Y > 0f)
				{
					aterrizaY = probe.Origin.Y;
					return true;
				}
				// Como MoveAndSlide: lo que sobra del paso se desliza por la superficie.
				Vector2 resto = col.GetRemainder().Slide(n);
				if (!TestMove(probe, resto))
					probe.Origin += resto;
				velocity = new Vector2(launch.X, velocity.Slide(n).Y);
				if (n.Y > 0.7f && velocity.Y < 0f)
					velocity.Y = 0f; // cabeza contra el techo
			}
			else
			{
				probe.Origin += motion;
			}
			if (probe.Origin.Y > GlobalPosition.Y + CaidaMax)
				break;
		}
		aterrizaY = 0f;
		return false;
	}

	protected override void OnPoiseHit()
	{
		if (Attacking && HyperArmorWhileAttacking)
			return;
		KnockOutOfSwing();
	}

	// Cancels the swing in progress, if any, and reels.
	protected void KnockOutOfSwing()
	{
		if (Attacking)
			InterruptAttack();
		Flinch();
	}

	public override bool ShrugsOffKick => HyperArmorWhileAttacking;

	protected override void OnHollowed()
	{
		if (Attacking)
			InterruptAttack();
	}

	private async void InterruptAttack()
	{
		_attackEpoch++;
		Attacking = false;
		CanAttack = false;
		AttackHitbox.Suppress(FlinchDuration + InterruptedAttackLockout);
		Sprite.Position = new Vector2(Sprite.Position.X, _spriteRestY);
		if (HoldingAttackSlot)
		{
			EnemyCombatCoordinator.ReleaseAttackSlot();
			HoldingAttackSlot = false;
		}

		int runId = ++_interruptRunId;
		await ToSignal(GetTree().CreateTimer(FlinchDuration + InterruptedAttackLockout), SceneTreeTimer.SignalName.Timeout);
		if (IsInstanceValid(this) && runId == _interruptRunId)
			CanAttack = true;
	}

	// Same as TryHop, for hops that ARE the attack (a leap/pounce started from inside Attack-style
	// coroutines that already set Attacking = true) — TryHop refuses while Attacking.
	protected bool TryAttackHop(Vector2 launchVelocity, float maxDrop = 40f)
	{
		if (Hopping || !IsOnFloor() || !LandsSafely(launchVelocity, maxDrop))
			return false;
		Velocity = launchVelocity;
		Hopping = true;
		return true;
	}

	// Ledge-safe spacing: walk up to stopDistance, back off when closer than 	ooClose, never
	// off a ledge or into a wall.
	protected float SpacingMoveX(float distanceX, float currentVelocityX, float stopDistance, float tooClose, float speedMultiplier = 1f)
	{
		if (Hopping)
			return currentVelocityX;
		if (Attacking || !CanChase)
			return Mathf.MoveToward(currentVelocityX, 0f, MoveSpeed);

		float absDistance = Mathf.Abs(distanceX);
		float toward = Mathf.Sign(distanceX);
		if (absDistance < tooClose && CanStepTo(-toward))
			return -toward * MoveSpeed * 0.8f * speedMultiplier;
		if (absDistance > stopDistance && CanStepTo(toward))
			return toward * MoveSpeed * speedMultiplier;
		return Mathf.MoveToward(currentVelocityX, 0f, MoveSpeed);
	}

	// jump/fall while airborne, if the sheet has them. Returns whether it took over the animation.
	protected bool PlayAirAnimation(Vector2 velocity)
	{
		if (Sprite is null || IsOnFloor())
			return false;
		string anim = velocity.Y < 0f ? "jump" : "fall";
		if (!Sprite.SpriteFrames.HasAnimation(anim))
			anim = Sprite.SpriteFrames.HasAnimation("jump") ? "jump" : null;
		if (anim is null)
			return false;
		if (Sprite.Animation != anim)
			Sprite.Play(anim);
		return true;
	}

	// Locked for the whole Attacking window — covers the swing itself and, for enemies that wrap
	// Attack() with their own windup (e.g. OrcEnemy), the telegraph too, since both set Attacking
	// true immediately. Spinning to face a player who circled around mid-swing would otherwise
	// visually detach the hit from whatever the animation is actually telegraphing.
	protected override bool CanTurnToFacePlayer => !Attacking;
	protected override bool CanChase => !Attacking;
	protected override bool MantieneVelocidadEnElAire => Hopping;
	protected override bool ContactDamageEnabled => false;

	protected override void UpdateAnimation(Vector2 velocity)
	{
		if (Sprite is null) return;
		if (Hopping && PlayAirAnimation(velocity)) return;
		string anim = Attacking ? "attack" : (Mathf.Abs(velocity.X) > 5f ? "run" : "idle");
		if (Sprite.Animation != anim)
			Sprite.Play(anim);
	}

	// Freezes an animation on TelegraphFrame (the raised-weapon pose) with AttackSpriteYOffset
	// already applied — shared by every subclass that holds a windup telegraph before its swing
	// (OrcEnemy, WarriorEnemy), so both fixes live in one place instead of being hand-copied per
	// enemy. Without AttackSpriteYOffset, the held pose sits at the idle/run Y offset while showing
	// the (usually taller) attack frame, which reads as the sprite sinking into the ground until the
	// real swing (which does apply it) finally plays. Without explicitly setting Frame after Play(),
	// it defaults to frame 0 — which on every sheet checked so far is the weapon-down/mid-swing
	// pose, not the wind-up, so the telegraph read as "not raised" until this was pinned down.
	// Stop() must come BEFORE the Frame assignment, not after — Stop() resets the animation
	// position to 0, so setting Frame first and stopping second silently threw the chosen
	// TelegraphFrame away and always froze on 0 instead.
	protected void HoldTelegraphFrame(string animationName)
	{
		Sprite.Position = new Vector2(Sprite.Position.X, _spriteRestY + AttackSpriteYOffset);
		Sprite.Play(animationName);
		Sprite.Stop();
		Sprite.Frame = TelegraphFrame;
	}

	// virtual + Task (not async void) so a subclass can wrap this in its own telegraph/windup and
	// still await the real swing instead of firing both concurrently — see OrcEnemy.Attack.
	protected virtual async Task Attack()
	{
		// A subclass windup that was flinched out of still resumes into here on its own timer.
		if (AttackWasInterrupted)
			return;
		int epoch = _attackEpoch;
		Attacking = true;
		CanAttack = false;
		Sprite.Position = new Vector2(Sprite.Position.X, _spriteRestY + AttackSpriteYOffset);
		AttackHitbox.Position = new Vector2(FacingRight ? AttackHitboxReach : -AttackHitboxReach, 0);
		AttackHitbox.Activate(Stats);

		try
		{
			await ToSignal(GetTree().CreateTimer(AttackDuration), SceneTreeTimer.SignalName.Timeout);
			if (!IsInstanceValid(this) || IsQueuedForRemoval)
				return;
			AttackHitbox.Deactivate();

			float remainingAnimTime = Mathf.Max(0f, AttackAnimDuration - AttackDuration);
			await ToSignal(GetTree().CreateTimer(remainingAnimTime), SceneTreeTimer.SignalName.Timeout);
			if (!IsInstanceValid(this) || IsQueuedForRemoval)
				return;
			if (epoch == _attackEpoch)
			{
				Attacking = false;
				Sprite.Position = new Vector2(Sprite.Position.X, _spriteRestY);
			}
		}
		finally
		{
			// After an interrupt the slot was already released (and a later attack may hold one now).
			if (epoch == _attackEpoch)
			{
				EnemyCombatCoordinator.ReleaseAttackSlot();
				HoldingAttackSlot = false;
			}
		}

		float jitter = 1f + JitterRng.RandfRange(-AttackCooldownJitter, AttackCooldownJitter);
		await ToSignal(GetTree().CreateTimer(AttackCooldown * jitter), SceneTreeTimer.SignalName.Timeout);
		// After an interrupt, InterruptAttack's own lockout gives CanAttack back instead.
		if (IsInstanceValid(this) && epoch == _attackEpoch)
			CanAttack = true;
	}
}
