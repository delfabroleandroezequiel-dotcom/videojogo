using System.Threading.Tasks;
using Godot;
using Metroidvania.Player;
using Metroidvania.Shared;

namespace Metroidvania.World;

// Elite bandit sharpshooter (MinaN05): bald, full grey outfit, wooden peg leg. Tougher than the
// regular BandidoArquero (see arqueropatapalo.tres) and with a fuller kit:
//  - Ráfaga: short aim, then RafagaFlechas fast arrows in a row (each one parryable).
//  - Tiro cargado: every few volleys, a long red-glow aim, then one heavy, very fast arrow.
//  - Trompadas: if the player gets in his face, a two-punch combo (Trompada hitbox) instead of a shot.
//  - Salto atrás: the peg leg means he never backs off on foot; with the attack on cooldown and
//    the player too close he hops backwards (wooden thud on landing).
//  - Furia: below FuriaUmbral health the volleys get FuriaFlechasExtra more arrows, tighter.
// Taunts in English (Voice/<VoiceCategory>/Burla N) when he spots the player and now and then
// before a volley. It borrows MeleeEnemy for the attack-slot / cooldown plumbing; AttackHitbox has
// collision_mask 0 in the scene, so the base swing never hurts — arrows and Trompada do.
public partial class ArqueroPataPalo : MeleeEnemy
{
	[ExportGroup("Flechas")]
	[Export] public PackedScene ArrowScene;
	[Export] public float ArrowSpeed = 620f;
	[Export] public Color ArrowTrailColor = new(1f, 0.1f, 0.15f, 1f);
	[Export] public float ArrowTrailWidth = 4f;
	// Short streak (ElfArrow default is 18 points).
	[Export] public int ArrowTrailPuntos = 7;
	// Where the arrow leaves the bow, in Visual space (mirrored with facing).
	[Export] public Vector2 ArrowOrigin = new(22f, -14f);
	[Export] public Vector2 PlayerAimOffset = new(0f, -10f);
	[Export] public float MaxAimAngleDegrees = 25f;
	// Attack strip: string fully drawn / arrow just released / follow-through.
	[Export] public int FrameTensado = 6;
	[Export] public int FrameSuelta = 7;

	[ExportGroup("Ráfaga")]
	[Export] public int RafagaFlechas = 3;
	[Export] public float RafagaApuntado = 0.35f;
	[Export] public float RafagaIntervalo = 0.16f;

	[ExportGroup("Tiro cargado")]
	// A charged shot replaces every Nth volley.
	[Export] public int RafagasPorCargado = 3;
	[Export] public float CargadoApuntado = 0.9f;
	[Export] public float CargadoVelocidad = 950f;
	[Export] public float CargadoDanoMultiplicador = 2.2f;
	[Export] public float CargadoEmpuje = 320f;
	[Export] public Color CargadoBrillo = new(1.8f, 0.45f, 0.45f, 1f);
	[Export] public float CargadoTrailWidth = 7f;

	[ExportGroup("Trompadas")]
	// Player closer than this (and roughly level) = punches instead of arrows.
	[Export] public float TrompadaDistancia = 62f;
	[Export] public float TrompadaApuntado = 0.25f;
	// Frames of the "puno" strip (14 fps) where each fist lands.
	[Export] public int TrompadaFrame1 = 2;
	[Export] public int TrompadaFrame2 = 5;
	[Export] public float TrompadaActiva = 0.1f;
	[Export] public float TrompadaAlcance = 32f;

	[ExportGroup("Salto atrás")]
	[Export] public float TooCloseDistance = 170f;
	[Export] public Vector2 SaltoVelocidad = new(260f, -260f);
	[Export] public float SaltoCooldown = 1.6f;

	[ExportGroup("Furia")]
	[Export(PropertyHint.Range, "0,1")] public float FuriaUmbral = 0.5f;
	[Export] public int FuriaFlechasExtra = 1;
	[Export] public float FuriaIntervaloMultiplicador = 0.8f;

	[ExportGroup("Voz")]
	[Export(PropertyHint.Range, "0,1")] public float BurlaChance = 0.35f;
	[Export] public float BurlaCooldown = 4f;

	private Hitbox _trompada;
	private int _rafagasDesdeCargado;
	private float _saltoTimer;
	private bool _vioJugador;
	private bool _enSalto;
	private ulong _nextBurlaMsec;

	public override void _Ready()
	{
		base._Ready();
		_trompada = GetNodeOrNull<Hitbox>("Trompada");
		// A parried arrow coming back is the reward for reading his volley: it always staggers him
		// (cuts the volley, plays "hurt") even though his elite poise shrugs off normal hits.
		Stats.HitTaken += isProjectile =>
		{
			if (isProjectile && !IsQueuedForRemoval && Stats.CurrentHealth > 0)
				OnPoiseHit();
		};
	}

	private bool EnFuria => Stats is not null && Stats.MaxHealth > 0
		&& Stats.CurrentHealth <= Stats.MaxHealth * FuriaUmbral;

	private bool JugadorPegado()
	{
		if (PlayerRef is null)
			return false;
		Vector2 d = PlayerRef.GlobalPosition - GlobalPosition;
		return Mathf.Abs(d.X) < TrompadaDistancia && Mathf.Abs(d.Y) < 50f;
	}

	public override void _PhysicsProcess(double delta)
	{
		base._PhysicsProcess(delta);
		if (IsQueuedForRemoval)
		{
			ApagarAlMorir();
			return;
		}
		_saltoTimer = Mathf.Max(0f, _saltoTimer - (float)delta);

		if (PlayerDetected && !_vioJugador)
		{
			_vioJugador = true;
			Burla(force: true);
		}
		else if (!PlayerDetected && !Attacking)
		{
			_vioJugador = false;
		}

		// Peg leg landing: wooden thud.
		if (_enSalto && !Hopping)
			Sfx.PlayIfExistsAt(this, "Footsteps/Wood", "Wood Land", 900f);
		_enSalto = Hopping;

		// In his face and ready: punch now instead of waiting for the ranged commit.
		if (PlayerDetected && JugadorPegado())
			TryAttackNow();

		TrySaltoAtras();
	}

	private void TrySaltoAtras()
	{
		// Punches first if he can; hops away only while the attack is on cooldown.
		if (CanAttack || _saltoTimer > 0f || PlayerRef is null || !PlayerDetected || Attacking || IsFlinching)
			return;
		float dx = PlayerRef.GlobalPosition.X - GlobalPosition.X;
		if (Mathf.Abs(dx) >= TooCloseDistance)
			return;
		float away = -Mathf.Sign(dx);
		if (away == 0f)
			away = FacingRight ? -1f : 1f;
		if (!TryHop(new Vector2(SaltoVelocidad.X * away, SaltoVelocidad.Y)))
			return;
		_saltoTimer = SaltoCooldown;
		Sprite?.Play("salto");
	}

	protected override float ComputeMoveX(Node2D player, float distanceX, float currentVelocityX, double delta)
	{
		if (Hopping)
			return currentVelocityX;
		// Peg leg: closes distance at a hobble, never backs off on foot (he hops instead).
		return SpacingMoveX(distanceX, currentVelocityX, StopDistance, 0f, 0.6f);
	}

	protected override void UpdateAnimation(Vector2 velocity)
	{
		if (Sprite is null || IsQueuedForRemoval)
			return;
		if (Hopping)
		{
			if (Sprite.Animation != "salto")
				Sprite.Play("salto");
			return;
		}
		// While attacking, Attack() drives the frames itself.
		if (Attacking)
			return;
		string anim = Mathf.Abs(velocity.X) <= 5f ? "idle" : "walk";
		if (Sprite.Animation != anim)
			Sprite.Play(anim);
	}

	private async Task<bool> Esperar(float seconds)
	{
		await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
		return IsInstanceValid(this) && !IsQueuedForRemoval && !AttackWasInterrupted;
	}

	protected override async Task Attack()
	{
		Attacking = true;
		CanAttack = false;

		if (JugadorPegado())
		{
			if (!await Trompadas())
				return;
			await base.Attack();
			return;
		}

		bool cargado = RafagasPorCargado > 0 && _rafagasDesdeCargado >= RafagasPorCargado;
		if (cargado)
			_rafagasDesdeCargado = 0;
		else
		{
			_rafagasDesdeCargado++;
			Burla(force: false);
		}

		// Draw and hold the full-draw frame as the telegraph.
		Sprite.Play("attack");
		Sprite.Stop();
		Sprite.Frame = FrameTensado;
		float aim = (cargado ? CargadoApuntado : RafagaApuntado) * WindupScale;
		WindupScale = 1f;

		Tween glow = null;
		if (cargado)
		{
			glow = CreateTween();
			glow.TweenProperty(Sprite, "modulate", CargadoBrillo, aim);
			Sfx.PlayIfExistsAt(this, "Combat/Bow", "Bow Take Out");
		}

		if (!await Esperar(aim))
		{
			ResetBrillo(glow);
			return;
		}

		bool furia = EnFuria;
		int shots = cargado ? 1 : Mathf.Max(1, RafagaFlechas + (furia ? FuriaFlechasExtra : 0));
		float interval = RafagaIntervalo * (furia ? FuriaIntervaloMultiplicador : 1f);
		for (int i = 0; i < shots; i++)
		{
			Sprite.Frame = FrameSuelta;
			Fire(cargado);
			ResetBrillo(glow);
			glow = null;
			if (i < shots - 1)
			{
				if (!await Esperar(interval * 0.5f))
					return;
				Sprite.Frame = FrameTensado;
				if (!await Esperar(interval * 0.5f))
					return;
			}
		}

		// Follow-through, then the base attack wraps up cooldown + slot.
		if (!await Esperar(1f / 14f))
			return;
		Sprite.Frame = Mathf.Min(FrameSuelta + 1, Sprite.SpriteFrames.GetFrameCount("attack") - 1);
		await base.Attack();
	}

	private async Task<bool> Trompadas()
	{
		Sprite.Play("puno");
		Sprite.Stop();
		Sprite.Frame = 1;
		if (!await Esperar(TrompadaApuntado * WindupScale))
			return false;
		WindupScale = 1f;

		const float frameTime = 1f / 14f;
		Sprite.Play("puno");
		Sprite.Frame = 1;
		if (!await Esperar(frameTime * (TrompadaFrame1 - 1)))
			return false;
		await Golpe(false);
		if (!await Esperar(frameTime * (TrompadaFrame2 - TrompadaFrame1) - TrompadaActiva))
			return false;
		await Golpe(true);
		return await Esperar(frameTime * 2f);
	}

	private async Task Golpe(bool segundo)
	{
		if (_trompada is null)
			return;
		_trompada.Position = new Vector2(FacingRight ? TrompadaAlcance : -TrompadaAlcance, -8f);
		_trompada.Activate(Stats, ignorePostHitInvulnerability: segundo);
		await ToSignal(GetTree().CreateTimer(TrompadaActiva), SceneTreeTimer.SignalName.Timeout);
		if (IsInstanceValid(_trompada))
			_trompada.Deactivate();
	}

	// Dead: the base stops the AI, but this class's own hooks (punch, hop, glow) must stop too or
	// they replay over the death animation and the corpse stays standing.
	private bool _apagado;
	private void ApagarAlMorir()
	{
		if (_apagado)
			return;
		_apagado = true;
		_trompada?.CallDeferred(Hitbox.MethodName.Deactivate);
		if (Sprite is not null)
		{
			Sprite.Modulate = Colors.White;
			if (Sprite.SpriteFrames.HasAnimation("death") && Sprite.Animation != "death")
				Sprite.Play("death");
		}
	}

	private void ResetBrillo(Tween glow)
	{
		glow?.Kill();
		if (Sprite is not null)
			Sprite.Modulate = Colors.White;
	}

	private void Fire(bool cargado)
	{
		if (ArrowScene is null)
			return;

		float forward = FacingRight ? 1f : -1f;
		Vector2 origin = GlobalPosition + new Vector2(ArrowOrigin.X * forward, ArrowOrigin.Y);
		Vector2 direction = new(forward, 0f);
		if (PlayerRef is not null)
		{
			Vector2 toPlayer = (PlayerRef.GlobalPosition + PlayerAimOffset - origin).Normalized();
			float angle = Mathf.Clamp(Mathf.Atan2(toPlayer.Y, toPlayer.X * forward),
				-Mathf.DegToRad(MaxAimAngleDegrees), Mathf.DegToRad(MaxAimAngleDegrees));
			direction = new Vector2(Mathf.Cos(angle) * forward, Mathf.Sin(angle));
		}

		var arrow = ArrowScene.Instantiate<ElfArrow>();
		arrow.Speed = cargado ? CargadoVelocidad : ArrowSpeed;
		arrow.TrailColor = ArrowTrailColor;
		arrow.TrailMaxPoints = ArrowTrailPuntos;
		arrow.TrailWidth = cargado ? CargadoTrailWidth : ArrowTrailWidth;
		if (cargado)
		{
			arrow.DamageMultiplier = CargadoDanoMultiplicador;
			arrow.KnockbackForce = CargadoEmpuje;
		}
		GetTree().CurrentScene.AddChild(arrow);
		arrow.GlobalPosition = origin;
		arrow.Launch(direction, Stats);
		Sfx.PlayAt(this, "Combat/Bow", "Bow Attack");
	}

	private void Burla(bool force)
	{
		if (string.IsNullOrEmpty(VoiceCategory) || Time.GetTicksMsec() < _nextBurlaMsec)
			return;
		if (!force && GD.Randf() > BurlaChance)
			return;
		_nextBurlaMsec = Time.GetTicksMsec() + (ulong)(BurlaCooldown * 1000f);
		Sfx.PlayIfExistsAt(this, VoiceCategory, "Burla", 1200f);
	}
}
