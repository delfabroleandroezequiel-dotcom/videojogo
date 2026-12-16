using Godot;
using Metroidvania.Shared;

namespace Metroidvania.World;

// A crescent of lightning the samurai leader sends along the floor (her four waves and the orb's
// shockwave, after Eigong's).
// Red ones run low and can't be parried: jump them. White ones run at chest height: a parry sends
// them back at whoever is in their way (her, usually). Drawn in code (neon rule), no sprite.
public partial class OndaCorteSamurai : Area2D
{
	public bool Roja;
	public float Velocidad = 430f;
	public float Distancia = 900f;
	public int Danio = 20;
	public float Empuje = 220f;
	public Color ColorNeon = Colors.White;
	public float Alto = 46f;

	private Vector2 _direccion = Vector2.Right;
	private float _recorrido;
	private bool _devuelta;
	private bool _gastada;
	private float _t;
	private float _proximo;
	private readonly RandomNumberGenerator _rng = new();
	// The front (a jagged crescent), the lightning it drags behind, forks, and (red) bolts that
	// lick up off the floor. Every few hundredths of a second it is all redrawn (user, 2026-12-15:
	// the smooth crescent was "una mierdita"; same chaotic lightning as the tells).
	private Line2D _frenteBrillo;
	private Line2D _frente;
	private readonly Line2D[] _cola = new Line2D[3];
	private readonly Line2D[] _colaBrillo = new Line2D[3];
	private readonly Line2D[] _ramas = new Line2D[4];
	private readonly Line2D[] _rayosPiso = new Line2D[3];
	private PointLight2D _luz;
	private CpuParticles2D _chispas;

	public void Lanzar(Vector2 direccion) => _direccion = direccion.Normalized();

	public override void _Ready()
	{
		_rng.Randomize();
		CollisionLayer = 0;
		CollisionMask = ProjectileReflect.PlayerLayer;
		Monitoring = true;
		AddChild(new CollisionShape2D { Shape = new RectangleShape2D { Size = new Vector2(30f, Alto) } });
		var aditivo = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
		var medio = new Curve();
		medio.AddPoint(new Vector2(0f, 0.2f));
		medio.AddPoint(new Vector2(0.5f, 1f));
		medio.AddPoint(new Vector2(1f, 0.2f));
		// Thick at the front, fraying to nothing at the back.
		var hacia = new Curve();
		hacia.AddPoint(new Vector2(0f, 1f));
		hacia.AddPoint(new Vector2(1f, 0f));
		Color nucleo = Colors.White.Lerp(ColorNeon, 0.3f);
		_frenteBrillo = Linea(16f, medio, ColorNeon * new Color(1f, 1f, 1f, 0.6f), aditivo);
		_frente = Linea(4f, medio, nucleo, aditivo);
		for (int i = 0; i < 3; i++)
		{
			_colaBrillo[i] = Linea(8f, hacia, ColorNeon * new Color(1f, 1f, 1f, 0.45f), aditivo);
			_cola[i] = Linea(2.2f, hacia, nucleo, aditivo);
		}
		for (int i = 0; i < _ramas.Length; i++)
			_ramas[i] = Linea(1.8f, hacia, ColorNeon.Lerp(Colors.White, 0.4f), aditivo);
		for (int i = 0; i < _rayosPiso.Length; i++)
			_rayosPiso[i] = Linea(2.6f, hacia, nucleo, aditivo);
		_luz = new PointLight2D
		{
			Texture = GD.Load<Texture2D>("res://resources/particles/SoftDotGradient.tres"),
			Color = ColorNeon,
			Energy = 1.3f,
			TextureScale = 1.8f,
		};
		AddChild(_luz);
		// Sparks kicked off the front, left behind in the world (not dragged along).
		_chispas = new CpuParticles2D
		{
			Amount = 26,
			Lifetime = 0.35f,
			LocalCoords = false,
			Direction = new Vector2(-1f, -0.8f),
			Spread = 50f,
			InitialVelocityMin = 60f,
			InitialVelocityMax = 200f,
			Gravity = new Vector2(0f, 420f),
			Texture = GD.Load<Texture2D>("res://resources/particles/SoftDotGradient.tres"),
			ScaleAmountMin = 0.04f,
			ScaleAmountMax = 0.09f,
			Color = ColorNeon.Lerp(Colors.White, 0.3f),
			Material = aditivo,
			Position = new Vector2(0f, Roja ? Alto * 0.5f : 0f),
		};
		AddChild(_chispas);
		_chispas.Emitting = true;
		Scale = new Vector2(_direccion.X < 0f ? -1f : 1f, 1f);
		BodyEntered += AlTocar;
		Redibujar();
	}

	private Line2D Linea(float ancho, Curve curva, Color color, Material material)
	{
		var l = new Line2D { Width = ancho, WidthCurve = curva, DefaultColor = color, Material = material, JointMode = Line2D.LineJointMode.Sharp };
		AddChild(l);
		return l;
	}

	public override void _PhysicsProcess(double delta)
	{
		float paso = Velocidad * (float)delta;
		Position += _direccion * paso;
		_recorrido += paso;
		_t += (float)delta;
		_proximo -= (float)delta;
		if (_proximo <= 0f)
		{
			_proximo = 0.035f * _rng.RandfRange(0.6f, 1.3f);
			Redibujar();
		}
		if (!_gastada)
			Modulate = new Color(1f, 1f, 1f, _rng.RandfRange(0.75f, 1f));
		_luz.Energy = 1.3f * _rng.RandfRange(0.6f, 1.25f);
		if (_recorrido >= Distancia && !_gastada)
			Apagar();
	}

	private void Redibujar()
	{
		float h = Alto * 0.5f;
		// Grows in over the first moment so it bursts out of the impact instead of popping in.
		float crecer = Mathf.Clamp(_t / 0.1f, 0.25f, 1f);
		// Front: a crescent bulging forward, every point thrashing.
		var frente = new Vector2[9];
		for (int i = 0; i < frente.Length; i++)
		{
			float t = i / (float)(frente.Length - 1);
			float a = Mathf.Lerp(-1.15f, 1.15f, t);
			float libre = i == 0 || i == frente.Length - 1 ? 0.4f : 1f;
			frente[i] = new Vector2(Mathf.Cos(a) * (12f + h * 0.35f) - 8f + _rng.RandfRange(-5f, 5f) * libre, Mathf.Sin(a) * h + _rng.RandfRange(-2.5f, 2.5f));
		}
		_frenteBrillo.Points = frente;
		_frente.Points = frente;
		_frenteBrillo.Width = 16f * _rng.RandfRange(0.75f, 1.25f);
		// Tail: three crooked streaks dragged behind (red: the lowest one scrapes the floor).
		float largoCola = 150f * crecer;
		for (int i = 0; i < 3; i++)
		{
			float y = Roja ? Mathf.Lerp(h, -h * 0.5f, i / 2f) : Mathf.Lerp(-h * 0.6f, h * 0.6f, i / 2f);
			Vector2 desde = new(Mathf.Cos(Mathf.Asin(Mathf.Clamp(y / Mathf.Max(1f, h), -1f, 1f))) * (10f + h * 0.28f) - 8f, y);
			Vector2 hasta = new(-largoCola * _rng.RandfRange(0.45f, 1f) * (i == 0 ? 1f : 0.75f), y + _rng.RandfRange(-6f, 6f));
			Vector2[] pts = Zigzag(desde, hasta, 8, 4.5f);
			_cola[i].Points = pts;
			_colaBrillo[i].Points = pts;
		}
		// Forks off the front, mostly forward and outward, so the edge never reads as a clean shape.
		for (int i = 0; i < _ramas.Length; i++)
		{
			if (_rng.Randf() > 0.6f)
			{
				_ramas[i].Points = System.Array.Empty<Vector2>();
				continue;
			}
			Vector2 desde = frente[_rng.RandiRange(1, frente.Length - 2)];
			float hacia = desde.Y < 0f ? -1f : 1f;
			Vector2 dir = new Vector2(_rng.RandfRange(0.1f, 1f), hacia * _rng.RandfRange(0.3f, 1f)).Normalized();
			_ramas[i].Points = Zigzag(desde, desde + dir * _rng.RandfRange(8f, 20f), 3, 3f);
		}
		// Red: bolts licking up off the floor along the tail, never taller than what hurts.
		for (int i = 0; i < _rayosPiso.Length; i++)
		{
			if (!Roja || _rng.Randf() > 0.7f)
			{
				_rayosPiso[i].Points = System.Array.Empty<Vector2>();
				continue;
			}
			float x = -_rng.RandfRange(0f, largoCola * 0.6f);
			Vector2 pie = new(x, h);
			_rayosPiso[i].Points = Zigzag(pie, pie + new Vector2(_rng.RandfRange(-10f, 4f), -Alto * _rng.RandfRange(0.4f, 1f)), 4, 4f);
		}
	}

	private Vector2[] Zigzag(Vector2 a, Vector2 b, int tramos, float desvio)
	{
		var pts = new Vector2[tramos + 1];
		Vector2 normal = (b - a).Orthogonal().Normalized();
		for (int j = 0; j <= tramos; j++)
		{
			float t = j / (float)tramos;
			float libre = j == 0 ? 0f : Mathf.Sin(t * Mathf.Pi * 0.5f + 0.3f);
			pts[j] = a.Lerp(b, t) + normal * _rng.RandfRange(-desvio, desvio) * libre;
		}
		return pts;
	}

	private void AlTocar(Node2D cuerpo)
	{
		if (_gastada)
			return;
		if (_devuelta)
		{
			if (ProjectileReflect.TryHitEnemy(cuerpo, Danio, _direccion, Empuje * 0.5f))
				Apagar();
			return;
		}
		if (cuerpo is not Metroidvania.Player.Player jugador || jugador.GetNodeOrNull<Stats>("Stats") is not { } stats)
			return;
		if (!Roja && ProjectileReflect.TryParry(cuerpo))
		{
			// Turned around: now it's the player's.
			_devuelta = true;
			_direccion = -_direccion;
			Scale = new Vector2(-Scale.X, 1f);
			_recorrido = 0f;
			ProjectileReflect.Retarget(this);
			return;
		}
		if (stats.IsInvulnerable)
			return;
		int antes = stats.CurrentHealth;
		if (Roja)
		{
			// Red can't be parried: the interceptor is set aside for this hit.
			System.Func<bool> interceptor = stats.IncomingHitInterceptor;
			stats.IncomingHitInterceptor = null;
			stats.TakeDamage(Danio, isProjectile: true);
			stats.IncomingHitInterceptor = interceptor;
		}
		else
			stats.TakeDamage(Danio, isProjectile: true);
		if (stats.CurrentHealth < antes)
		{
			jugador.ApplyKnockbackThroughBlock(new Vector2(Mathf.Sign(_direccion.X), -0.3f).Normalized(), Empuje);
			Apagar();
		}
	}

	private void Apagar()
	{
		_gastada = true;
		_chispas.Emitting = false;
		SetDeferred(Area2D.PropertyName.Monitoring, false);
		Tween t = CreateTween();
		t.TweenProperty(this, "modulate:a", 0f, 0.15f);
		t.TweenCallback(Callable.From(QueueFree));
	}
}
