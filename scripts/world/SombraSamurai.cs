using Godot;
using Metroidvania.Player;

namespace Metroidvania.World;

// A shadow of the samurai leader (his phase 2, 2026-12-16): his own frames gone pitch black with a
// violet edge, shedding shadow ink. Only a puppet: LiderSamurai moves it, picks its frames and does
// its hits. Its origin is the middle of the body (not the feet), so it can be turned to charge
// diagonally through the air.
public partial class SombraSamurai : Node2D
{
	// From the feet to the middle of the body, at his 1.2 scale.
	public const float MedioCuerpo = 45f;

	public SpriteFrames Frames;
	public float Escala = 1.2f;
	public Color Borde = new(0.62f, 0.3f, 1f, 1f);
	// Parryable (author, 2026-12-16: "que la sombra salga enteramente blanca"): body and edge white.
	public bool Blanca;

	private Node2D _visual;
	private AnimatedSprite2D _cuerpo;
	private AnimatedSprite2D[] _bordes;
	private PointLight2D _luz;
	private float _respiro;
	private bool _roto;
	private static readonly float[] Crece = { 0.02f, 0.04f, 0.065f };
	private static readonly float[] Alfa = { 0.6f, 0.28f, 0.11f };
	// Sprite centre over the body middle: the 132 canvas has the feet at 126 (60 under its centre).
	private Vector2 SpritePos => new(0f, -60f * Escala + MedioCuerpo);

	public bool Roto => _roto;

	public override void _Ready()
	{
		if (Blanca)
			Borde = new Color(0.85f, 0.92f, 1f, 1f);
		_visual = new Node2D { Name = "Visual" };
		AddChild(_visual);
		_bordes = new AnimatedSprite2D[Crece.Length];
		for (int l = 0; l < _bordes.Length; l++)
		{
			_bordes[l] = new AnimatedSprite2D
			{
				SpriteFrames = Frames,
				Position = SpritePos,
				Scale = Vector2.One * Escala,
				Material = NeonSilhouette.CreateMaterial(Borde, 1.8f),
				ZIndex = -1,
				ZAsRelative = true,
			};
			_visual.AddChild(_bordes[l]);
		}
		_cuerpo = new AnimatedSprite2D
		{
			SpriteFrames = Frames,
			Position = SpritePos,
			Scale = Vector2.One * Escala,
			Modulate = Blanca ? Colors.White : new Color(0.05f, 0.02f, 0.08f, 1f),
			Material = Blanca ? NeonSilhouette.CreateMaterial(Colors.White, 1.25f) : null,
			ZIndex = 1,
			ZAsRelative = true,
		};
		_visual.AddChild(_cuerpo);
		Cuadro("idle", 0);
		_luz = new PointLight2D
		{
			Texture = GD.Load<Texture2D>("res://resources/lighting/PointLightGradient.tres"),
			Color = Borde,
			Energy = 0.8f,
			TextureScale = 1.8f,
		};
		AddChild(_luz);
		if (!Blanca)
			ShadowInk.Attach(this);
		// Torn out of the dark: tall and thin, then it settles.
		_visual.Modulate = new Color(1f, 1f, 1f, 0f);
		Tween t = _visual.CreateTween();
		t.TweenProperty(_visual, "modulate:a", 1f, 0.18f);
	}

	public void Cuadro(string anim, int frame)
	{
		if (_cuerpo is null)
			return;
		if (_cuerpo.Animation != anim)
			_cuerpo.Play(anim);
		_cuerpo.Pause();
		_cuerpo.Frame = frame;
	}

	// Facing and tilt: the charge points the blade along its flight.
	public void Apuntar(Vector2 direccion)
	{
		bool derecha = direccion.X >= 0f;
		_visual.Scale = new Vector2(derecha ? 1f : -1f, 1f);
		_visual.Rotation = derecha ? Mathf.Atan2(direccion.Y, direccion.X) : Mathf.Atan2(-direccion.Y, -direccion.X);
	}

	public void Mirar(bool derecha)
	{
		_visual.Scale = new Vector2(derecha ? 1f : -1f, 1f);
		_visual.Rotation = 0f;
	}

	public void Brillar(float energia) => _luz.Energy = energia;

	// Burst into ink and violet sparks (a parry, the trance breaking, the end of a charge).
	public void Romper(float fuerza = 1f)
	{
		if (_roto)
			return;
		_roto = true;
		if (GetParent() is Node padre)
		{
			for (int k = 0; k < 2; k++)
			{
				var p = new CpuParticles2D
				{
					Emitting = false,
					OneShot = true,
					Amount = (int)(28 * fuerza),
					Lifetime = 0.7f,
					Explosiveness = 0.9f,
					Spread = 180f,
					InitialVelocityMin = 60f * fuerza,
					InitialVelocityMax = 260f * fuerza,
					Gravity = new Vector2(0f, -20f),
					DampingMin = 80f,
					DampingMax = 160f,
					Texture = GD.Load<Texture2D>("res://resources/particles/SoftDotGradient.tres"),
					ScaleAmountMin = k == 0 ? 0.15f : 0.05f,
					ScaleAmountMax = k == 0 ? 0.35f : 0.14f,
					Color = k == 0 ? (Blanca ? new Color(1f, 1f, 1f, 0.8f) : new Color(0.03f, 0.01f, 0.05f, 0.9f)) : Borde,
					ColorRamp = new Gradient { Colors = new[] { Colors.White, new Color(1f, 1f, 1f, 0f) }, Offsets = new[] { 0f, 1f } },
					EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
					EmissionRectExtents = new Vector2(25f, 45f),
					ZIndex = 6,
				};
				padre.AddChild(p);
				p.GlobalPosition = GlobalPosition;
				p.Emitting = true;
				GetTree().CreateTimer(1.2f).Timeout += () => { if (IsInstanceValid(p)) p.QueueFree(); };
			}
		}
		Tween t = CreateTween().SetParallel();
		t.TweenProperty(_visual, "modulate:a", 0f, 0.2f);
		t.TweenProperty(_visual, "scale", _visual.Scale * new Vector2(1.25f, 0.8f), 0.2f);
		t.TweenProperty(_luz, "energy", 0f, 0.2f);
		t.Chain().TweenCallback(Callable.From(QueueFree));
	}

	public override void _Process(double delta)
	{
		if (_cuerpo is null)
			return;
		_respiro += (float)delta;
		float r = 1f + 0.4f * Mathf.Sin(_respiro * 9f) + 0.15f * Mathf.Sin(_respiro * 23f);
		for (int l = 0; l < _bordes.Length; l++)
		{
			float k = 1f + Crece[l] * r;
			_bordes[l].Animation = _cuerpo.Animation;
			_bordes[l].Frame = _cuerpo.Frame;
			_bordes[l].Scale = Vector2.One * Escala * k;
			_bordes[l].Modulate = new Color(1f, 1f, 1f, Alfa[l] * (0.8f + 0.2f * r));
		}
	}
}
