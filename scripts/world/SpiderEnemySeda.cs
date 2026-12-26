using Godot;
using System.Threading.Tasks;
using Metroidvania.Shared;

namespace Metroidvania.World;

// The small spiders' web (user, 2026-12-22): a slow silk shot that wraps the player up for a moment,
// like the giant spider's but weaker (fewer presses, shorter). Own copy on purpose: the boss keeps its
// numbers and feel. Answers: roll or dash through it, parry it, put a wall in between, or hit the
// spider while it winds up. A whole nest shares one clock, so nobody gets webbed twice in a row.
public partial class SpiderEnemy
{
	[ExportGroup("Seda")]
	[Export] public bool TiraSeda = true;
	[Export] public float SedaDistanciaMin = 105f;
	[Export] public float SedaDistanciaMax = 300f;
	[Export] public float SedaCooldown = 6f;
	[Export(PropertyHint.Range, "0,1")] public float SedaChance = 0.35f;
	[Export] public float SedaVelocidad = 290f;
	// "spit" draws the web leaving the mouth on this frame; everything before it is the wind-up.
	[Export] public int SedaCuadroDisparo = 5;
	[Export] public int SedaForcejeos = 4;
	[Export] public float SedaTiempoMax = 2.2f;
	// After anybody gets out of a cocoon, seconds with no webs from any small spider.
	[Export] public float SedaRespiroGrupo = 5f;
	[Export] public Color SedaAviso = new(2.6f, 2.8f, 3f, 1f);

	private const string SedaDisparoPath = "res://assets/external/Chars/PixelLab/AranaGiganteOscura/telarana_disparo.png";
	private const string SedaCapulloPath = "res://assets/external/Chars/PixelLab/AranaGiganteOscura/capullo.png";
	private static readonly Color SedaColor = new(0.85f, 0.87f, 0.9f, 1f);
	private static readonly Vector2 SedaBoca = new(38f, -6f);

	// In physics frames, shared by every small spider.
	private static ulong _sedaGrupoHasta;
	private float _sedaTimer;
	private bool _tirandoSeda;

	private static void ReservarSeda(float segundos)
	{
		ulong hasta = Engine.GetPhysicsFrames() + (ulong)(segundos * Engine.PhysicsTicksPerSecond);
		if (hasta > _sedaGrupoHasta)
			_sedaGrupoHasta = hasta;
	}

	private Vector2 BocaGlobal => GlobalPosition + new Vector2(FacingRight ? SedaBoca.X : -SedaBoca.X, SedaBoca.Y);

	private bool PuedeTirarSeda(Metroidvania.Player.Player player, float absDistance)
	{
		if (!TiraSeda || _sedaTimer > 0f || !CanAttack || Engine.GetPhysicsFrames() < _sedaGrupoHasta)
			return false;
		if (absDistance < SedaDistanciaMin || absDistance > SedaDistanciaMax || player.IsSnared || player.Atrapado)
			return false;
		if (Mathf.Abs(player.GlobalPosition.Y - GlobalPosition.Y) > 150f)
			return false;
		var query = PhysicsRayQueryParameters2D.Create(GlobalPosition + new Vector2(0f, SedaBoca.Y), player.GlobalPosition, 1u);
		return GetWorld2D().DirectSpaceState.IntersectRay(query).Count == 0;
	}

	private void IntentarSeda(Metroidvania.Player.Player player)
	{
		if (!EnemyCombatCoordinator.TryAcquireAttackSlot())
			return;
		HoldingAttackSlot = true;
		_sedaTimer = SedaCooldown * SpiderJitterRng.RandfRange(0.85f, 1.25f);
		ReservarSeda(2f);
		_ = TirarSeda(player);
	}

	private async Task TirarSeda(Metroidvania.Player.Player player)
	{
		Attacking = true;
		CanAttack = false;
		_tirandoSeda = true;
		FacingRight = player.GlobalPosition.X >= GlobalPosition.X;
		Visual.Scale = new Vector2(FacingRight ? 1 : -1, 1);
		Sprite.Play("spit");
		float fps = Mathf.Max(1f, (float)Sprite.SpriteFrames.GetAnimationSpeed("spit"));
		float aviso = SedaCuadroDisparo / fps;
		Telegraph(aviso, SedaAviso);
		Sonar("Carga");

		try
		{
			await ToSignal(GetTree().CreateTimer(aviso, false), SceneTreeTimer.SignalName.Timeout);
			// Attacking goes false when a hit knocks it out of the wind-up: no web then.
			if (!IsInstanceValid(this) || IsQueuedForRemoval || !Attacking)
				return;

			if (IsInstanceValid(player))
			{
				Vector2 boca = BocaGlobal;
				var seda = new DisparoSeda { Arana = this };
				GetTree().CurrentScene.AddChild(seda);
				seda.GlobalPosition = boca;
				seda.Velocidad = PlayerReads.PredictAimDirection(boca, player, SedaVelocidad, 0.35f, 0f, Vector2.Zero) * SedaVelocidad;
				Sonar("Seda");
			}

			float resto = (Sprite.SpriteFrames.GetFrameCount("spit") - SedaCuadroDisparo) / fps;
			await ToSignal(GetTree().CreateTimer(resto, false), SceneTreeTimer.SignalName.Timeout);
			if (!IsInstanceValid(this) || IsQueuedForRemoval || !Attacking)
				return;
			Attacking = false;
			// Short: if the web catches, it wants to jump on you while you tear out.
			CanAttack = true;
		}
		finally
		{
			if (IsInstanceValid(this))
			{
				_tirandoSeda = false;
				ClearTelegraph();
				if (HoldingAttackSlot)
				{
					EnemyCombatCoordinator.ReleaseAttackSlot();
					HoldingAttackSlot = false;
				}
			}
		}
	}

	private void AtraparJugador(Metroidvania.Player.Player player)
	{
		if (IsQueuedForRemoval || player.Atrapado)
			return;
		ReservarSeda(SedaTiempoMax + SedaRespiroGrupo);
		player.AddChild(new CapulloSeda { Arana = this, Presa = player });
		_pounceCooldownTimer = 0f;
	}

	// The shot in flight.
	private partial class DisparoSeda : Area2D
	{
		public SpiderEnemy Arana;
		public Vector2 Velocidad;
		private float _vida = 2f;
		private bool _listo;

		public override void _Ready()
		{
			AddToGroup("seda_arana");
			CollisionLayer = 0;
			CollisionMask = 1 | ProjectileReflect.PlayerLayer;
			AddChild(new CollisionShape2D { Shape = new CircleShape2D { Radius = 11f } });
			AddChild(new Sprite2D
			{
				Texture = GD.Load<Texture2D>(SedaDisparoPath),
				TextureFilter = TextureFilterEnum.Nearest,
				Scale = Vector2.One * 0.75f,
			});
			// The caves are near-black and the silk has to read.
			AddChild(TrapKit.Light(new Color(0.8f, 0.95f, 0.9f, 1f), 0.8f, 0.7f));
			BodyEntered += AlTocar;
		}

		public override void _PhysicsProcess(double delta)
		{
			Position += Velocidad * (float)delta;
			// The art has its motion streaks trailing left: point it along its flight.
			Rotation = Velocidad.Angle();
			Scale = new Vector2(1f, Velocidad.X < 0f ? -1f : 1f); // drips always hang down
			_vida -= (float)delta;
			if (_vida <= 0f)
				Deshacer();
		}

		private void AlTocar(Node2D body)
		{
			if (_listo)
				return;
			if (body is Metroidvania.Player.Player player)
			{
				if (ProjectileReflect.TryParry(body))
				{
					Deshacer();
					return;
				}
				// Rolling or dashing (invulnerable) slips through it.
				if (body.GetNodeOrNull<Stats>("Stats") is { IsInvulnerable: true })
					return;
				Deshacer();
				if (IsInstanceValid(Arana))
					Arana.CallDeferred(SpiderEnemy.MethodName.AtraparJugador, player);
				return;
			}
			if (body is not CharacterBody2D)
				Deshacer();
		}

		private void Deshacer()
		{
			if (_listo)
				return;
			_listo = true;
			TrapKit.Burst(this, GlobalPosition, SedaColor, 12, 140f, 0.3f, 0.05f);
			QueueFree();
		}
	}

	// Wrapped up: can't move, attack, parry or drink. Mashing Attack tears the silk (a ring fills with
	// the progress); it gives by itself after SedaTiempoMax, or if the spider dies.
	private partial class CapulloSeda : Node2D
	{
		public SpiderEnemy Arana;
		public Metroidvania.Player.Player Presa;
		private Sprite2D _seda;
		private Line2D _anillo;
		private int _forcejeos;
		private int _necesarios;
		private float _tiempo;
		private float _tiempoMax;
		private bool _listo;

		public override void _Ready()
		{
			ZIndex = 5;
			Position = new Vector2(0f, 2f);
			_necesarios = Mathf.Max(1, Arana.SedaForcejeos);
			_tiempoMax = Arana.SedaTiempoMax;
			Presa.Atrapado = true;
			Presa.Snare(_tiempoMax + 1f);
			_seda = new Sprite2D { Texture = GD.Load<Texture2D>(SedaCapulloPath), TextureFilter = TextureFilterEnum.Nearest };
			AddChild(_seda);
			_anillo = new Line2D
			{
				Width = 2f,
				DefaultColor = SedaColor with { A = 0.85f },
				Material = new CanvasItemMaterial { LightMode = CanvasItemMaterial.LightModeEnum.Unshaded },
				ZIndex = 1,
			};
			AddChild(_anillo);
			Scale = new Vector2(1.4f, 0.5f);
			CreateTween().TweenProperty(this, "scale", Vector2.One, 0.12f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
			TrapKit.Shake(this, 3f, 0.15f);
			Sfx.PlayIfExistsAt(this, SonidoCategoria, "Desgarro");
		}

		public override void _Process(double delta)
		{
			if (_listo)
				return;
			_tiempo += (float)delta;
			bool presaViva = IsInstanceValid(Presa) && Presa.GetNodeOrNull<Stats>("Stats") is { CurrentHealth: > 0 };
			bool aranaViva = IsInstanceValid(Arana) && !Arana.IsQueuedForRemoval && Arana.Stats is { CurrentHealth: > 0 };
			if (!presaViva || !aranaViva)
			{
				Soltar(presaViva);
				return;
			}
			if (Input.IsActionJustPressed("attack"))
				Forcejear();
			if (_forcejeos >= _necesarios || _tiempo >= _tiempoMax)
				Soltar(true);
		}

		private void Forcejear()
		{
			_forcejeos++;
			float k = Mathf.Min(1f, (float)_forcejeos / _necesarios);
			float giro = (GD.Randf() < 0.5f ? -1f : 1f) * (0.12f + 0.12f * k);
			Tween t = CreateTween();
			t.TweenProperty(this, "rotation", giro, 0.04f);
			t.Parallel().TweenProperty(this, "scale", new Vector2(1.12f + 0.1f * k, 0.92f), 0.04f);
			t.TweenProperty(this, "rotation", 0f, 0.1f).SetTrans(Tween.TransitionType.Back);
			t.Parallel().TweenProperty(this, "scale", Vector2.One, 0.1f);
			TrapKit.Burst(this, GlobalPosition + new Vector2((float)GD.RandRange(-12.0, 12.0), (float)GD.RandRange(-20.0, 16.0)), SedaColor, 8, 150f, 0.35f, 0.04f);
			_seda.Modulate = new Color(1f, 1f, 1f, Mathf.Lerp(1f, 0.55f, k));
			DibujarAnillo(k);
			Sfx.PlayIfExistsAt(this, SonidoCategoria, "Desgarro");
		}

		private void DibujarAnillo(float k)
		{
			int puntos = Mathf.Max(2, Mathf.RoundToInt(32 * k) + 1);
			var arco = new Vector2[puntos];
			for (int i = 0; i < puntos; i++)
			{
				float a = -Mathf.Pi / 2f + Mathf.Tau * k * i / (puntos - 1);
				arco[i] = new Vector2(Mathf.Cos(a) * 30f, Mathf.Sin(a) * 38f);
			}
			_anillo.Points = arco;
		}

		private void Soltar(bool conSeda)
		{
			if (_listo)
				return;
			_listo = true;
			LiberarPresa();
			if (conSeda)
			{
				TrapKit.Burst(this, GlobalPosition, SedaColor, 24, 240f, 0.5f, 0.06f);
				Sfx.PlayIfExistsAt(this, SonidoCategoria, "Liberarse");
			}
			Tween t = CreateTween();
			t.TweenProperty(this, "scale", new Vector2(1.35f, 1.25f), 0.08f);
			t.Parallel().TweenProperty(this, "modulate:a", 0f, 0.15f);
			t.TweenCallback(Callable.From(QueueFree));
		}

		private void LiberarPresa()
		{
			if (!IsInstanceValid(Presa))
				return;
			Presa.Atrapado = false;
			Presa.ReleaseSnare();
		}

		public override void _ExitTree()
		{
			if (!_listo)
				LiberarPresa();
		}
	}
}
