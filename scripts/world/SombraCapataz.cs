using System.Threading.Tasks;
using Godot;
using Metroidvania.Player;
using Metroidvania.Shared;

namespace Metroidvania.World;

// The Capataz's shadow clone (user, 2026-12-11: "a super aggressive shadow clone while he stays
// still, like our shadow attack; this enemy is a taste of what's coming"). The same power as
// Delfrad's Clon básico turned against him: a pitch-black copy of the Capataz with his aura burning
// round the edge, shedding the same shadow ink, that hunts the player on its own — sprints, a
// shadow-step dash to close the gap, the hammer and the low hook chained fast, jumps onto planks —
// while the real one stands concentrating. It can't be hurt; hitting the Capataz breaks his focus
// and the clone comes apart (CapatazJefe calls Cancelar). Built in code, no scene.
public partial class SombraCapataz : CharacterBody2D
{
	public SpriteFrames Frames;
	public Vector2 SpritePosicion;
	public Vector2 SpriteEscala = Vector2.One;
	public Stats Atacante;
	public Color ColorBorde = new(1f, 0.36f, 0.12f, 1f);
	public float Gravedad = 900f;
	public float Duracion = 6f;
	public int MaxAtaques = 5;
	public float Velocidad = 420f;
	public float Aceleracion = 2600f;
	public float DashVelocidad = 1000f;
	public float DashDesde = 230f;
	public float Tempo = 1.6f;
	public float DanioMultiplicador = 0.75f;
	public float AlcanceAtaque = 108f;
	public Vector2 MartilloHitbox = new(135f, 90f);
	public float MartilloCentroX = 48f;
	public Vector2 GanchoHitbox = new(75f, 100f);
	public Vector2 GanchoCentro = new(62f, -50f);
	public string SonidosCategoria = "Voice/Capataz";

	public event System.Action Termino;

	private Node2D _visual;
	private AnimatedSprite2D _cuerpo;
	private AnimatedSprite2D[] _bordes;
	private static readonly float[] BordeCrece = { 0.018f, 0.036f, 0.06f };
	private static readonly float[] BordeAlfa = { 0.55f, 0.26f, 0.1f };
	private Hitbox _golpe;
	private RectangleShape2D _forma;
	private PointLight2D _luz;
	private bool _derecha = true;
	private bool _fin;
	private bool _enAire;
	private float _vida;
	private float _vx;
	private float _respiro;
	private float _estela;
	private readonly RandomNumberGenerator _rng = new();
	private const float PiesBajoCentro = 122f;

	public bool Activo => !_fin;

	public override void _Ready()
	{
		_rng.Randomize();
		CollisionLayer = 0;
		CollisionMask = 1u | PhysicsLayers.OneWayPlatforms;
		AddChild(new CollisionShape2D { Shape = new RectangleShape2D { Size = new Vector2(40f, 150f) }, Position = new Vector2(0f, -75f) });

		_visual = new Node2D { Name = "Visual" };
		AddChild(_visual);
		_bordes = new AnimatedSprite2D[BordeCrece.Length];
		for (int l = 0; l < _bordes.Length; l++)
		{
			_bordes[l] = new AnimatedSprite2D
			{
				SpriteFrames = Frames,
				Position = SpritePosicion,
				Scale = SpriteEscala,
				Material = NeonSilhouette.CreateMaterial(ColorBorde, 1.8f),
				ZIndex = -1,
				ZAsRelative = true,
			};
			_visual.AddChild(_bordes[l]);
		}
		// The body: his own frames gone pitch black (a faint violet so it isn't a hole in the screen).
		_cuerpo = new AnimatedSprite2D
		{
			SpriteFrames = Frames,
			Position = SpritePosicion,
			Scale = SpriteEscala,
			Modulate = new Color(0.05f, 0.02f, 0.08f, 1f),
			ZIndex = 1,
			ZAsRelative = true,
		};
		_visual.AddChild(_cuerpo);
		_cuerpo.Play("idle2");

		_luz = new PointLight2D
		{
			Texture = GD.Load<Texture2D>("res://resources/lighting/PointLightGradient.tres"),
			Color = ColorBorde,
			Energy = 0.9f,
			TextureScale = 2.2f,
			Position = new Vector2(0f, -100f),
		};
		AddChild(_luz);

		_forma = new RectangleShape2D { Size = MartilloHitbox };
		_golpe = new Hitbox { Name = "Golpe", CollisionLayer = 0, CollisionMask = 2, AppliesShadowMark = false };
		_golpe.AddChild(new CollisionShape2D { Name = "CollisionShape2D", Shape = _forma, Disabled = true });
		AddChild(_golpe);
		GolpePesado.Conectar(_golpe, null);

		ShadowInk.Attach(this);
		// Torn out of him: comes in tall and thin and settles.
		_visual.Modulate = new Color(1f, 1f, 1f, 0f);
		_visual.Scale = new Vector2(0.85f, 1.12f);
		Tween t = _visual.CreateTween();
		t.TweenProperty(_visual, "modulate:a", 1f, 0.16f);
		t.Parallel().TweenProperty(_visual, "scale", Vector2.One, 0.22f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
		Tinta(GlobalPosition + new Vector2(0f, -90f), 1.3f);
		_ = Correr();
	}

	public override void _PhysicsProcess(double delta)
	{
		float dt = (float)delta;
		_vida += dt;
		Vector2 v = Velocity;
		if (!_enAire)
			v.X = Mathf.MoveToward(v.X, _vx, Aceleracion * dt);
		v.Y = IsOnFloor() && v.Y >= 0f ? 0f : v.Y + Gravedad * dt;
		Velocity = v;
		MoveAndSlide();
	}

	public override void _Process(double delta)
	{
		float dt = (float)delta;
		_respiro += dt;
		float r = 1f + 0.4f * Mathf.Sin(_respiro * 9f) + 0.15f * Mathf.Sin(_respiro * 23f);
		for (int l = 0; l < _bordes.Length; l++)
		{
			float k = 1f + BordeCrece[l] * r;
			_bordes[l].Animation = _cuerpo.Animation;
			_bordes[l].Frame = _cuerpo.Frame;
			_bordes[l].Scale = SpriteEscala * k;
			_bordes[l].Position = SpritePosicion - new Vector2(0f, PiesBajoCentro * SpriteEscala.Y / 1.2f * (k - 1f));
			_bordes[l].Modulate = new Color(1f, 1f, 1f, BordeAlfa[l] * (0.8f + 0.2f * r));
		}
		_luz.Energy = 0.8f + 0.15f * r;
		_estela -= dt;
		if (!_fin && Mathf.Abs(Velocity.X) > 300f && _estela <= 0f)
		{
			_estela = 0.045f;
			Estela();
		}
	}

	// Hitting the Capataz breaks it.
	public void Cancelar()
	{
		if (_fin)
			return;
		_ = Disolver(rota: true);
	}

	private async Task Correr()
	{
		int ataques = 0;
		while (!_fin && _vida < Duracion && ataques < MaxAtaques)
		{
			var p = PlayerReads.Find(this) as Metroidvania.Player.Player;
			if (p is null)
				break;
			float dx = p.GlobalPosition.X - GlobalPosition.X;
			float dy = p.GlobalPosition.Y - GlobalPosition.Y;
			if (!IsOnFloor())
			{
				if (!await Frame())
					return;
				continue;
			}
			Mirar(dx);
			if (Mathf.Abs(dx) <= AlcanceAtaque && Mathf.Abs(dy) < 70f)
			{
				_vx = 0f;
				if (!await Atacar())
					return;
				ataques++;
				if (!await Esperar(0.1f))
					return;
				continue;
			}
			if (dy < -50f && p.IsOnFloor() && Mathf.Abs(dx) < 340f)
			{
				if (!await Saltar(p))
					return;
				ataques++;
				continue;
			}
			if (Mathf.Abs(dx) > DashDesde)
			{
				if (!await Dash(Mathf.Sign(dx), Mathf.Abs(dx)))
					return;
				continue;
			}
			_vx = Mathf.Sign(dx) * Velocidad;
			Anim("run2");
			if (!await Frame())
				return;
		}
		if (!_fin)
			await Disolver(rota: false);
	}

	private void Mirar(float dx)
	{
		if (Mathf.Abs(dx) < 2f)
			return;
		_derecha = dx > 0f;
		_visual.Scale = new Vector2(_derecha ? 1f : -1f, _visual.Scale.Y);
	}

	private float Dir => _derecha ? 1f : -1f;

	// The shadow-step: a short burst flat out along the floor, leaving a smear of afterimages.
	private async Task<bool> Dash(float sign, float distancia)
	{
		Anim("run2");
		_cuerpo.Pause();
		_cuerpo.Frame = 2;
		float t = Mathf.Clamp((distancia - AlcanceAtaque * 0.8f) / DashVelocidad, 0.08f, 0.26f);
		Velocity = new Vector2(sign * DashVelocidad, Velocity.Y);
		_vx = sign * DashVelocidad;
		Tinta(GlobalPosition + new Vector2(0f, -60f), 0.7f);
		Sfx.PlayIfExistsAt(this, "Magic", "Dash", 1800f);
		float e = 0f;
		while (e < t)
		{
			if (!await Frame())
				return false;
			e += (float)GetPhysicsProcessDeltaTime();
			Estela();
		}
		_vx = 0f;
		Velocity = new Vector2(sign * Velocidad * 0.5f, Velocity.Y);
		return true;
	}

	private async Task<bool> Atacar()
	{
		if (_rng.Randf() < 0.55f)
		{
			// The hammer, its tell cut short, and most of the time straight on into the hook.
			if (!await Cuadros("martillazo", 3, 7, 14f * Tempo))
				return false;
			Golpe(MartilloHitbox, new Vector2(Dir * MartilloCentroX, -MartilloHitbox.Y * 0.5f));
			if (!await Cuadros("martillazo", 8, 9, 20f * Tempo))
				return false;
			PlayerReads.Find(this)?.Call("ShakeCamera", 4f, 0.2f);
			Tinta(GlobalPosition + new Vector2(Dir * 80f, -6f), 0.9f);
			Sfx.PlayIfExistsAt(this, "Footsteps/Stone", "Stone Chain Land", 1800f);
			if (!await Cuadros("martillazo", 10, 11, 20f * Tempo))
				return false;
			_golpe.Deactivate();
			if (_rng.Randf() < 0.65f)
				return await Gancho(desdeCombo: true);
			return await Cuadros("martillazo", 12, 15, 16f * Tempo);
		}
		return await Gancho(desdeCombo: false);
	}

	private async Task<bool> Gancho(bool desdeCombo)
	{
		var p = PlayerReads.Find(this);
		if (p is not null)
			Mirar(p.GlobalPosition.X - GlobalPosition.X);
		if (!await Cuadros("gancho", desdeCombo ? 2 : 1, 4, 11f * Tempo))
			return false;
		// A lunge into it: the clone doesn't wait for you to come to it.
		Velocity = new Vector2(Dir * 260f, Velocity.Y);
		Golpe(GanchoHitbox, new Vector2(Dir * GanchoCentro.X, GanchoCentro.Y));
		if (!await Cuadros("gancho", 5, 7, 18f * Tempo))
			return false;
		_golpe.Deactivate();
		return await Cuadros("gancho", 8, 11, 14f * Tempo);
	}

	private async Task<bool> Saltar(Metroidvania.Player.Player p)
	{
		_vx = 0f;
		if (!await Cuadros("martillazo", 2, 4, 16f))
			return false;
		const float margen = 60f;
		float rise = GlobalPosition.Y - p.GlobalPosition.Y + margen;
		float vy = -Mathf.Sqrt(2f * Gravedad * rise);
		float aire = -vy / Gravedad + Mathf.Sqrt(2f * margen / Gravedad);
		float vx = Mathf.Clamp((p.GlobalPosition.X - GlobalPosition.X) / aire, -560f, 560f);
		_enAire = true;
		Velocity = new Vector2(vx, vy);
		Anim("martillazo");
		_cuerpo.Pause();
		_cuerpo.Frame = 5;
		float t = 0f;
		while (t < 2.5f)
		{
			if (!await Frame())
			{
				_enAire = false;
				return false;
			}
			t += (float)GetPhysicsProcessDeltaTime();
			if (Velocity.Y > 0f && _cuerpo.Frame < 7)
				_cuerpo.Frame = 7;
			if (t > 0.1f && IsOnFloor())
				break;
		}
		_enAire = false;
		Velocity = Vector2.Zero;
		Golpe(MartilloHitbox, new Vector2(Dir * MartilloCentroX, -MartilloHitbox.Y * 0.5f));
		Tinta(GlobalPosition + new Vector2(Dir * 60f, -6f), 1f);
		if (!await Cuadros("martillazo", 9, 11, 20f * Tempo))
			return false;
		_golpe.Deactivate();
		return await Cuadros("martillazo", 12, 15, 16f * Tempo);
	}

	private void Golpe(Vector2 tam, Vector2 centro)
	{
		_forma.Size = tam;
		_golpe.Position = centro;
		Sfx.PlayAt(this, "Combat/Sword", "Sword Attack", 1800f, -3f);
		if (IsInstanceValid(Atacante))
			_golpe.Activate(Atacante, ignorePostHitInvulnerability: true, damageMultiplier: DanioMultiplicador);
	}

	private async Task Disolver(bool rota)
	{
		_fin = true;
		_vx = 0f;
		_golpe.Deactivate();
		Tinta(GlobalPosition + new Vector2(0f, -90f), rota ? 1.6f : 1.1f);
		Sfx.PlayIfExistsAt(this, SonidosCategoria, "ClonSale", 1800f);
		Tween t = _visual.CreateTween();
		float d = rota ? 0.18f : 0.35f;
		t.TweenProperty(_visual, "modulate:a", 0f, d).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad);
		t.Parallel().TweenProperty(_visual, "scale:y", 1.18f, d);
		t.Parallel().TweenProperty(_visual, "scale:x", _visual.Scale.X * (rota ? 1.25f : 0.8f), d);
		t.Parallel().TweenProperty(_luz, "energy", 0f, d);
		await ToSignal(t, Tween.SignalName.Finished);
		Termino?.Invoke();
		if (IsInstanceValid(this))
			QueueFree();
	}

	private void Anim(string anim)
	{
		if (_cuerpo.Animation != anim || !_cuerpo.IsPlaying())
			_cuerpo.Play(anim);
		_cuerpo.SpeedScale = anim == "run2" ? 1.5f : 1f;
	}

	private async Task<bool> Cuadros(string anim, int desde, int hasta, float fps)
	{
		for (int f = desde; f <= hasta; f++)
		{
			if (_fin || !IsInstanceValid(this))
				return false;
			if (_cuerpo.Animation != anim)
				_cuerpo.Play(anim);
			_cuerpo.Pause();
			_cuerpo.Frame = f;
			if (!await Esperar(1f / fps))
				return false;
		}
		return true;
	}

	private async Task<bool> Frame()
	{
		await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
		return IsInstanceValid(this) && !_fin;
	}

	private async Task<bool> Esperar(float s)
	{
		float e = 0f;
		while (e < s)
		{
			if (!await Frame())
				return false;
			e += (float)GetPhysicsProcessDeltaTime();
		}
		return true;
	}

	// A fading neon-edged black copy where it is now.
	private void Estela()
	{
		if (GetParent() is not Node padre || Frames is null)
			return;
		var fantasma = new Sprite2D
		{
			Texture = Frames.GetFrameTexture(_cuerpo.Animation, _cuerpo.Frame),
			Material = NeonSilhouette.CreateMaterial(ColorBorde, 1.2f),
			Modulate = new Color(1f, 1f, 1f, 0.35f),
			Scale = new Vector2(SpriteEscala.X * (_derecha ? 1f : -1f), SpriteEscala.Y),
			ZIndex = ZIndex - 1,
		};
		padre.AddChild(fantasma);
		fantasma.GlobalPosition = _cuerpo.GlobalPosition;
		Tween t = fantasma.CreateTween();
		t.TweenProperty(fantasma, "modulate:a", 0f, 0.22f);
		t.TweenCallback(Callable.From(fantasma.QueueFree));
	}

	// A burst of the shadow ink (dark puffs and violet embers).
	private void Tinta(Vector2 en, float tam)
	{
		if (GetParent() is not Node padre)
			return;
		var p = new CpuParticles2D
		{
			Emitting = false,
			OneShot = true,
			Amount = (int)(26 * tam),
			Lifetime = 0.7f,
			Explosiveness = 0.85f,
			Spread = 180f,
			Direction = Vector2.Up,
			InitialVelocityMin = 40f * tam,
			InitialVelocityMax = 150f * tam,
			Gravity = new Vector2(0f, -30f),
			DampingMin = 60f,
			DampingMax = 120f,
			Texture = GD.Load<Texture2D>("res://resources/particles/SoftDotGradient.tres"),
			ScaleAmountMin = 0.12f * tam,
			ScaleAmountMax = 0.3f * tam,
			Color = new Color(0.03f, 0.01f, 0.05f, 0.85f),
			ColorRamp = new Gradient { Colors = new[] { new Color(1f, 1f, 1f, 1f), new Color(1f, 1f, 1f, 0f) }, Offsets = new[] { 0f, 1f } },
			EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
			EmissionRectExtents = new Vector2(30f * tam, 50f * tam),
			ZIndex = 5,
		};
		padre.AddChild(p);
		p.GlobalPosition = en;
		p.Emitting = true;
		GetTree().CreateTimer(1.2f).Timeout += () => { if (IsInstanceValid(p)) p.QueueFree(); };
	}
}
