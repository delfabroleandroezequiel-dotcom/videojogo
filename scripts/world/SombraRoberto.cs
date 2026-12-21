using System.Threading.Tasks;
using Godot;
using Metroidvania.Player;
using Metroidvania.Shared;

namespace Metroidvania.World;

// Roberto's shadow (user, 2026-12-15): in the Capataz's last stand he screams for the dog again and
// tears a black copy of it out of its body, next to his own shadow clone. Same look as SombraCapataz
// (pitch black, his aura round the edge, shadow ink). It hunts the player with Roberto's lunge (a
// crouch and growl as the tell, then a flying bite) and a shadow-step dash to close long gaps. It
// can't be hurt and doesn't tire: it lasts until the Capataz dies (CapatazJefe calls Cancelar).
// Built in code, no scene.
public partial class SombraRoberto : CharacterBody2D
{
	public SpriteFrames Frames;
	public Vector2 SpritePosicion;
	public Vector2 SpriteEscala = Vector2.One;
	public Stats Atacante;
	public Color ColorBorde = new(1f, 0.36f, 0.12f, 1f);
	public float Gravedad = 900f;
	public float Velocidad = 330f;
	public float Aceleracion = 2200f;
	public float DashVelocidad = 950f;
	public float DashDesde = 380f;
	public float MordidaDesde = 250f;
	public float MordidaMinimo = 40f;
	public float Aviso = 0.34f;
	public float SaltoVelocidad = 600f;
	public float SaltoDuracion = 0.32f;
	public float Recuperacion = 0.4f;
	public float Pausa = 0.8f;
	public float DanioMultiplicador = 0.7f;
	public Vector2 MordidaHitbox = new(70f, 46f);
	public float MedioCuerpo = 40f;
	public string VozCategoria = "";
	public string SonidosCategoria = "Voice/Capataz";

	public event System.Action Termino;

	private Node2D _visual;
	private AnimatedSprite2D _cuerpo;
	private AnimatedSprite2D[] _bordes;
	private static readonly float[] BordeCrece = { 0.025f, 0.05f, 0.085f };
	private static readonly float[] BordeAlfa = { 0.55f, 0.26f, 0.1f };
	private Hitbox _mordida;
	private PointLight2D _luz;
	private bool _derecha = true;
	private bool _fin;
	// Calmed (the Capataz's trance broke): stops hunting for good, harmless.
	private bool _manso;
	private bool _enAire;
	private float _vx;
	private float _respiro;
	private float _estela;

	public bool Activo => !_fin;

	public override void _Ready()
	{
		CollisionLayer = 0;
		CollisionMask = 1u;
		AddChild(new CollisionShape2D { Shape = new RectangleShape2D { Size = new Vector2(60f, 50f) }, Position = new Vector2(0f, -25f) });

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
		_cuerpo.Play("idle");

		_luz = new PointLight2D
		{
			Texture = GD.Load<Texture2D>("res://resources/lighting/PointLightGradient.tres"),
			Color = ColorBorde,
			Energy = 0.8f,
			TextureScale = 1.5f,
			Position = new Vector2(0f, -40f),
		};
		AddChild(_luz);

		_mordida = new Hitbox { Name = "Mordida", CollisionLayer = 0, CollisionMask = 2, AppliesShadowMark = false };
		_mordida.AddChild(new CollisionShape2D { Name = "CollisionShape2D", Shape = new RectangleShape2D { Size = MordidaHitbox }, Disabled = true });
		AddChild(_mordida);

		ShadowInk.Attach(this);
		// It rises out of the dog's body: low and wide first, then it stands.
		_visual.Modulate = new Color(1f, 1f, 1f, 0f);
		_visual.Scale = new Vector2(1.15f, 0.6f);
		Tween t = _visual.CreateTween();
		t.TweenProperty(_visual, "modulate:a", 1f, 0.25f);
		t.Parallel().TweenProperty(_visual, "scale", Vector2.One, 0.35f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
		Tinta(GlobalPosition + new Vector2(0f, -30f), 1.1f);
		Sfx.PlayIfExistsAt(this, SonidosCategoria, "Clon", 1800f);
		_ = Cazar();
	}

	public override void _PhysicsProcess(double delta)
	{
		float dt = (float)delta;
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
			_bordes[l].Modulate = new Color(1f, 1f, 1f, BordeAlfa[l] * (0.8f + 0.2f * r));
		}
		_luz.Energy = 0.7f + 0.15f * r;
		_estela -= dt;
		if (!_fin && !_manso && Mathf.Abs(Velocity.X) > 300f && _estela <= 0f)
		{
			_estela = 0.05f;
			Estela();
		}
	}

	public void Cancelar()
	{
		if (_fin)
			return;
		_ = Disolver();
	}

	// The trance broke: it stops hunting and stands still, harmless.
	public void Calmarse()
	{
		if (_fin || _manso)
			return;
		_manso = true;
		_vx = 0f;
		_enAire = false;
		_mordida.Deactivate();
		_cuerpo.SpeedScale = 1f;
		_visual.Scale = new Vector2(Dir, 1f);
		Anim("idle");
	}

	// The Capataz falls (user, 2026-12-21): it walks to his side, lies down and cries.
	public void Echarse(Vector2 junto, float mirarHaciaX)
	{
		Calmarse();
		if (!_fin)
			_ = IrYEcharse(junto, mirarHaciaX);
	}

	private async Task IrYEcharse(Vector2 junto, float mirarHaciaX)
	{
		float t = 0f;
		while (Mathf.Abs(junto.X - GlobalPosition.X) > 8f && t < 2.5f)
		{
			float dx = junto.X - GlobalPosition.X;
			Mirar(dx);
			_vx = Mathf.Sign(dx) * Velocidad * 0.45f;
			Anim("walk");
			if (!await FrameVivo())
				return;
			t += (float)GetPhysicsProcessDeltaTime();
		}
		_vx = 0f;
		Mirar(mirarHaciaX - GlobalPosition.X);
		Anim("dormido");
		// Crying: a sob every so often (a "Llanto" clip in VozCategoria, when there is one), the body
		// shuddering with it.
		// The clips (Voice/Perro/Llanto N, ElevenLabs SFX, 4 s) play back to back; the shudder keeps
		// its own shorter beat.
		float sollozo = 0f;
		float llanto = 0f;
		float r = 0f;
		while (true)
		{
			if (!await FrameVivo())
				return;
			float dt = (float)GetPhysicsProcessDeltaTime();
			r += dt;
			sollozo -= dt;
			llanto -= dt;
			if (sollozo <= 0f)
				sollozo = 1.6f;
			if (llanto <= 0f)
			{
				llanto = 4.3f;
				Sfx.PlayIfExistsAt(this, VozCategoria, "Llanto", 1600f);
			}
			float s = Mathf.Max(0f, Mathf.Sin(r * 11f)) * Mathf.Max(0f, 1f - (1.6f - sollozo) * 1.4f);
			_visual.Scale = new Vector2(Dir * (1f + 0.02f * s), 1f - 0.06f * s);
		}
	}

	private async Task<bool> FrameVivo()
	{
		await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
		return IsInstanceValid(this) && !_fin;
	}

	private async Task Cazar()
	{
		if (!await Esperar(0.4f))
			return;
		while (!_fin)
		{
			var p = PlayerReads.Find(this);
			if (p is null || !IsOnFloor())
			{
				if (!await Frame())
					return;
				continue;
			}
			float dx = p.GlobalPosition.X - GlobalPosition.X;
			float ax = Mathf.Abs(dx);
			Mirar(dx);
			if (ax <= MordidaDesde && ax >= MordidaMinimo && Mathf.Abs(p.GlobalPosition.Y - GlobalPosition.Y) < 120f)
			{
				if (!await Morder())
					return;
				continue;
			}
			if (ax > DashDesde)
			{
				if (!await Dash(Mathf.Sign(dx), ax))
					return;
				continue;
			}
			_vx = ax < MordidaMinimo ? -Mathf.Sign(dx) * Velocidad * 0.6f : Mathf.Sign(dx) * Velocidad;
			Anim("run");
			if (!await Frame())
				return;
		}
	}

	// Roberto's lunge: stops, crouches on a held frame and growls (the tell), then flies at the
	// player jaws first with the bite live for the whole leap.
	private async Task<bool> Morder()
	{
		_vx = 0f;
		Velocity = new Vector2(0f, Velocity.Y);
		_cuerpo.Play("idle");
		_cuerpo.Pause();
		_cuerpo.Frame = 0;
		_visual.Scale = new Vector2(Dir * 1.06f, 0.9f);
		Sfx.PlayIfExistsAt(this, VozCategoria, "Gruñido", 1600f, 0.8f);
		if (!await Esperar(Aviso))
			return false;
		_visual.Scale = new Vector2(Dir, 1f);
		_cuerpo.Play("run");
		_cuerpo.SpeedScale = 1.6f;
		Sfx.PlayIfExistsAt(this, VozCategoria, "Ataque", 1600f, 0.8f);
		_mordida.Position = new Vector2(Dir * (MedioCuerpo + MordidaHitbox.X * 0.5f), -MordidaHitbox.Y * 0.5f - 6f);
		if (IsInstanceValid(Atacante))
			_mordida.Activate(Atacante, ignorePostHitInvulnerability: true, damageMultiplier: DanioMultiplicador);
		_enAire = true;
		Velocity = new Vector2(Dir * SaltoVelocidad, -140f);
		bool ok = await Esperar(SaltoDuracion);
		_enAire = false;
		_mordida.Deactivate();
		_cuerpo.SpeedScale = 1f;
		if (!ok)
			return false;
		_vx = 0f;
		Anim("idle");
		if (!await Esperar(Recuperacion))
			return false;
		// Keeps its distance a moment before the next one, the way Roberto does.
		float e = 0f;
		while (e < Pausa)
		{
			var p = PlayerReads.Find(this);
			if (p is not null)
			{
				float dx = p.GlobalPosition.X - GlobalPosition.X;
				Mirar(dx);
				_vx = Mathf.Abs(dx) < 150f ? -Mathf.Sign(dx) * Velocidad * 0.5f : 0f;
				Anim(Mathf.Abs(_vx) > 1f ? "walk" : "idle");
			}
			if (!await Frame())
				return false;
			e += (float)GetPhysicsProcessDeltaTime();
		}
		_vx = 0f;
		return true;
	}

	// The shadow-step: a short burst flat out along the floor, leaving a smear of afterimages.
	private async Task<bool> Dash(float sign, float distancia)
	{
		Anim("run");
		float t = Mathf.Clamp((distancia - MordidaDesde * 0.7f) / DashVelocidad, 0.08f, 0.28f);
		Velocity = new Vector2(sign * DashVelocidad, Velocity.Y);
		_vx = sign * DashVelocidad;
		Tinta(GlobalPosition + new Vector2(0f, -25f), 0.6f);
		Sfx.PlayIfExistsAt(this, "Magic", "Dash", 1800f);
		bool ok = await Esperar(t);
		_vx = 0f;
		if (ok)
			Velocity = new Vector2(sign * Velocidad * 0.5f, Velocity.Y);
		return ok;
	}

	private float Dir => _derecha ? 1f : -1f;

	private void Mirar(float dx)
	{
		if (Mathf.Abs(dx) < 2f)
			return;
		_derecha = dx > 0f;
		_visual.Scale = new Vector2(Dir, _visual.Scale.Y);
	}

	private void Anim(string anim)
	{
		if (Frames is null || !Frames.HasAnimation(anim))
			anim = "idle";
		if (_cuerpo.Animation != anim || !_cuerpo.IsPlaying())
			_cuerpo.Play(anim);
	}

	private async Task Disolver()
	{
		_fin = true;
		_vx = 0f;
		_mordida.Deactivate();
		Tinta(GlobalPosition + new Vector2(0f, -30f), 1.2f);
		Sfx.PlayIfExistsAt(this, SonidosCategoria, "ClonSale", 1800f);
		Tween t = _visual.CreateTween();
		t.TweenProperty(_visual, "modulate:a", 0f, 0.35f).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad);
		t.Parallel().TweenProperty(_visual, "scale:y", 0.5f, 0.35f);
		t.Parallel().TweenProperty(_visual, "scale:x", _visual.Scale.X * 1.3f, 0.35f);
		t.Parallel().TweenProperty(_luz, "energy", 0f, 0.35f);
		await ToSignal(t, Tween.SignalName.Finished);
		Termino?.Invoke();
		if (IsInstanceValid(this))
			QueueFree();
	}

	private async Task<bool> Frame()
	{
		await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
		return IsInstanceValid(this) && !_fin && !_manso;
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

	private void Estela()
	{
		if (GetParent() is not Node padre || Frames is null)
			return;
		var fantasma = new Sprite2D
		{
			Texture = Frames.GetFrameTexture(_cuerpo.Animation, _cuerpo.Frame),
			Material = NeonSilhouette.CreateMaterial(ColorBorde, 1.2f),
			Modulate = new Color(1f, 1f, 1f, 0.35f),
			Scale = new Vector2(SpriteEscala.X * Dir, SpriteEscala.Y),
			ZIndex = ZIndex - 1,
		};
		padre.AddChild(fantasma);
		fantasma.GlobalPosition = _cuerpo.GlobalPosition;
		Tween t = fantasma.CreateTween();
		t.TweenProperty(fantasma, "modulate:a", 0f, 0.22f);
		t.TweenCallback(Callable.From(fantasma.QueueFree));
	}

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
			EmissionRectExtents = new Vector2(40f * tam, 25f * tam),
			ZIndex = 5,
		};
		padre.AddChild(p);
		p.GlobalPosition = en;
		p.Emitting = true;
		GetTree().CreateTimer(1.2f).Timeout += () => { if (IsInstanceValid(p)) p.QueueFree(); };
	}
}
