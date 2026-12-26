using System.Threading.Tasks;
using Godot;
using Metroidvania.Player;
using Metroidvania.Shared;

namespace Metroidvania.World;

// Blonde bandit artillery archer with TWO wooden peg legs (2026-12-20, kit picked by the user:
// "artillera fija"). She never walks; she plants herself and:
//  - Tiro en arco: aims up, then lobs an ElfArrow with gravity that comes down where the player
//    was standing (flight time from the distance, so it lands on that spot). It flies over cover.
//  - Lluvia: every few shots, LluviaFlechas arrows at once, spread around the player, so standing
//    still inside the spread is the mistake.
//  - Patada: if the player gets in her face, a peg-leg kick (Patada hitbox) instead of a shot.
//  - Pogo: with her attack on cooldown and the player close, she springs away on both pegs
//    (wooden thud on landing). That is her only way to move.
// MeleeEnemy is only the attack-slot / cooldown / hop plumbing; AttackHitbox has collision_mask 0 in
// the scene, so the base swing never hurts — arrows and Patada do.
public partial class BandidaRubia : MeleeEnemy
{
	[ExportGroup("Tiro en arco")]
	[Export] public PackedScene ArrowScene;
	[Export] public float ArrowGravity = 900f;
	// Flight time = horizontal distance / this, clamped: farther shots hang longer in the air.
	[Export] public float LobHorizontalSpeed = 340f;
	[Export] public float LobMinTime = 0.7f;
	[Export] public float LobMaxTime = 1.35f;
	[Export] public float LobApuntado = 0.5f;
	[Export] public Color ArrowTrailColor = new(1f, 0.78f, 0.25f, 1f);
	[Export] public float ArrowTrailWidth = 3f;
	// Where the arrow leaves the bow, in Visual space (mirrored with facing).
	[Export] public Vector2 ArrowOrigin = new(14f, -26f);
	// Aim at the player's feet, not their centre: the lob comes down on where they stand.
	[Export] public Vector2 PlayerAimOffset = new(0f, 18f);
	// Attack strip frames: string fully drawn / arrow just released.
	[Export] public int FrameTensado = 5;
	[Export] public int FrameSuelta = 7;

	[ExportGroup("Lluvia")]
	[Export] public int TirosPorLluvia = 3;
	[Export] public int LluviaFlechas = 5;
	[Export] public float LluviaSeparacion = 56f;
	[Export] public float LluviaApuntado = 0.85f;
	[Export] public Color LluviaBrillo = new(1.7f, 1.4f, 0.6f, 1f);

	[ExportGroup("Patada")]
	[Export] public float PatadaDistancia = 58f;
	[Export] public float PatadaApuntado = 0.22f;
	// Frame of the "patada" strip (14 fps) where the peg lands, and how long it hurts.
	[Export] public int PatadaFrame = 4;
	[Export] public float PatadaActiva = 0.12f;
	[Export] public float PatadaAlcance = 30f;

	[ExportGroup("Pogo")]
	[Export] public float TooCloseDistance = 150f;
	[Export] public Vector2 PogoVelocidad = new(240f, -300f);
	[Export] public float PogoCooldown = 1.5f;

	[ExportGroup("Voz")]
	[Export(PropertyHint.Range, "0,1")] public float BurlaChance = 0.35f;
	[Export] public float BurlaCooldown = 4f;

	// Shouted (with subtitle) the first time she notices the player, once per visit. Empty = nothing.
	[Export] public string FraseAlVerte = "";

	private bool _fraseDicha;
	private Hitbox _patada;
	private int _tirosDesdeLluvia;
	private float _pogoTimer;
	private bool _vioJugador;
	private bool _enPogo;
	private ulong _nextBurlaMsec;

	public override void _Ready()
	{
		base._Ready();
		_patada = GetNodeOrNull<Hitbox>("Patada");
	}

	private bool JugadorPegado()
	{
		if (PlayerRef is null)
			return false;
		Vector2 d = PlayerRef.GlobalPosition - GlobalPosition;
		return Mathf.Abs(d.X) < PatadaDistancia && Mathf.Abs(d.Y) < 50f;
	}

	public override void _PhysicsProcess(double delta)
	{
		base._PhysicsProcess(delta);
		if (IsQueuedForRemoval)
		{
			ApagarAlMorir();
			return;
		}
		_pogoTimer = Mathf.Max(0f, _pogoTimer - (float)delta);

		if (PlayerDetected && !_vioJugador)
		{
			_vioJugador = true;
			if (!_fraseDicha && FraseAlVerte.Length > 0)
				DecirFrase();
			else
				Burla(force: true);
		}
		else if (!PlayerDetected && !Attacking)
		{
			_vioJugador = false;
		}

		// Two pegs landing: wooden thud.
		if (_enPogo && !Hopping)
			Sfx.PlayIfExistsAt(this, "Footsteps/Wood", "Wood Land", 900f);
		_enPogo = Hopping;

		if (PlayerDetected && JugadorPegado())
			TryAttackNow();

		TryPogo();
	}

	private void TryPogo()
	{
		// Kicks first if she can; springs away only while the attack is on cooldown.
		if (CanAttack || _pogoTimer > 0f || PlayerRef is null || !PlayerDetected || Attacking || IsFlinching)
			return;
		float dx = PlayerRef.GlobalPosition.X - GlobalPosition.X;
		if (Mathf.Abs(dx) >= TooCloseDistance)
			return;
		float away = -Mathf.Sign(dx);
		if (away == 0f)
			away = FacingRight ? -1f : 1f;
		if (!TryHop(new Vector2(PogoVelocidad.X * away, PogoVelocidad.Y)))
			return;
		_pogoTimer = PogoCooldown;
		Sprite?.Play("salto");
	}

	// Never walks: two peg legs. She only moves by pogo hops.
	protected override float ComputeMoveX(Node2D player, float distanceX, float currentVelocityX, double delta) =>
		Hopping ? currentVelocityX : 0f;

	protected override void UpdateAnimation(Vector2 velocity)
	{
		if (Sprite is null || IsQueuedForRemoval || IsFlinching)
			return;
		if (Hopping)
		{
			if (Sprite.Animation != "salto")
				Sprite.Play("salto");
			return;
		}
		if (Attacking)
			return;
		if (Sprite.Animation != "idle")
			Sprite.Play("idle");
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
			if (!await Patada())
				return;
			await base.Attack();
			return;
		}

		bool lluvia = TirosPorLluvia > 0 && _tirosDesdeLluvia >= TirosPorLluvia;
		if (lluvia)
		{
			_tirosDesdeLluvia = 0;
			Grito();
		}
		else
		{
			_tirosDesdeLluvia++;
			Burla(force: false);
		}

		// The target is locked when she starts aiming: the arrow lands where the player WAS.
		Vector2 objetivo = PlayerRef is not null ? PlayerRef.GlobalPosition + PlayerAimOffset : GlobalPosition;

		Sprite.Play("attack");
		Sprite.Stop();
		Sprite.Frame = FrameTensado;
		float aim = (lluvia ? LluviaApuntado : LobApuntado) * WindupScale;
		WindupScale = 1f;

		Tween glow = null;
		if (lluvia)
		{
			glow = CreateTween();
			glow.TweenProperty(Sprite, "modulate", LluviaBrillo, aim);
			Sfx.PlayIfExistsAt(this, "Combat/Bow", "Bow Take Out");
		}

		if (!await Esperar(aim))
		{
			ResetBrillo(glow);
			return;
		}

		Sprite.Frame = FrameSuelta;
		ResetBrillo(glow);
		if (lluvia)
		{
			int n = Mathf.Max(1, LluviaFlechas);
			for (int i = 0; i < n; i++)
				Lanzar(objetivo + new Vector2((i - (n - 1) * 0.5f) * LluviaSeparacion, 0f));
		}
		else
		{
			Lanzar(objetivo);
		}

		if (!await Esperar(2f / 14f))
			return;
		Sprite.Frame = Mathf.Min(FrameSuelta + 1, Sprite.SpriteFrames.GetFrameCount("attack") - 1);
		await base.Attack();
	}

	private async Task<bool> Patada()
	{
		Sprite.Play("patada");
		Sprite.Stop();
		Sprite.Frame = 2;
		if (!await Esperar(PatadaApuntado * WindupScale))
			return false;
		WindupScale = 1f;

		const float frameTime = 1f / 14f;
		Sprite.Play("patada");
		Sprite.Frame = 2;
		if (!await Esperar(frameTime * (PatadaFrame - 2)))
			return false;
		if (_patada is not null)
		{
			_patada.Position = new Vector2(FacingRight ? PatadaAlcance : -PatadaAlcance, -4f);
			_patada.Activate(Stats);
			Grito();
			await ToSignal(GetTree().CreateTimer(PatadaActiva), SceneTreeTimer.SignalName.Timeout);
			if (IsInstanceValid(_patada))
				_patada.Deactivate();
		}
		return await Esperar(frameTime * 3f);
	}

	// Ballistic lob: picks a flight time from the distance, then the launch velocity that lands
	// exactly on `target` under ArrowGravity.
	private void Lanzar(Vector2 target)
	{
		if (ArrowScene is null)
			return;

		float forward = FacingRight ? 1f : -1f;
		Vector2 origin = GlobalPosition + new Vector2(ArrowOrigin.X * forward, ArrowOrigin.Y);
		Vector2 d = target - origin;
		float t = Mathf.Clamp(Mathf.Abs(d.X) / LobHorizontalSpeed, LobMinTime, LobMaxTime);
		Vector2 v = new(d.X / t, (d.Y - 0.5f * ArrowGravity * t * t) / t);

		var arrow = ArrowScene.Instantiate<ElfArrow>();
		arrow.Speed = v.Length();
		arrow.Gravity = ArrowGravity;
		arrow.Lifetime = t + 1.2f;
		arrow.TrailColor = ArrowTrailColor;
		arrow.TrailWidth = ArrowTrailWidth;
		GetTree().CurrentScene.AddChild(arrow);
		arrow.GlobalPosition = origin;
		arrow.Launch(v, Stats);
		Sfx.PlayAt(this, "Combat/Bow", "Bow Attack");
	}

	// Dead: stop this class's own hooks (kick, hop, glow) so they don't replay over the death clip.
	private bool _apagado;
	private void ApagarAlMorir()
	{
		if (_apagado)
			return;
		_apagado = true;
		_patada?.CallDeferred(Hitbox.MethodName.Deactivate);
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

	private void DecirFrase()
	{
		_fraseDicha = true;
		AudioStream voz = Sfx.LoadVoice(FraseAlVerte);
		float dura = voz is null ? 2.5f : (float)voz.GetLength();
		_nextBurlaMsec = Time.GetTicksMsec() + (ulong)((dura + BurlaCooldown) * 1000f);
		if (voz is not null)
			Sfx.PlayVoice(this, FraseAlVerte, this);
		FloatingSubtitle.Show(this, FraseAlVerte, dura, 95f);
	}

	// Only on the kick and the arrow rain; the plain lobs keep just the bow.
	private void Grito()
	{
		if (!string.IsNullOrEmpty(VoiceCategory))
			Sfx.PlayIfExistsAt(this, VoiceCategory, "Ataque", 1200f, 0.8f);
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
