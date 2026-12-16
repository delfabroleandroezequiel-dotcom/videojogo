using Godot;

namespace Metroidvania.World;

// The samurai leader's tell (2026-12-15, user: the static red cross looked cheap, "caótico, como un
// rayo en movimiento en forma de cruz"). Four lightning arms in a cross that never sit still: every
// few hundredths of a second each arm is redrawn jagged, forks spark off it, the arms crawl outward
// and shrink back, the whole thing twitches and flickers, sparks spit from the middle. Procedural
// (neon rule), additive, with its own light for dark rooms.
public partial class RayoCruzSamurai : Node2D
{
	public Color ColorRayo = new(1f, 0.12f, 0.2f, 1f);
	public float Tamano = 1f;
	public float Duracion = 0.5f;
	// Red tells are angrier: more forks, more jitter.
	public float Furia = 1f;
	// Optional shape: arm directions and lengths (default: the cross). The iai's late cuts use the two
	// diagonals of an X; their warning, a single crackling slit.
	public Vector2[] Direcciones;
	public float[] LargosBrazos;
	// Fade-in time and when the fade-out starts (fraction of Duracion).
	public float Entrada = 0.07f;
	public float EmpiezaSalida = 0.65f;

	private const float Redibujo = 0.035f;
	private static readonly Vector2[] Cruz = { Vector2.Right, Vector2.Left, Vector2.Up, Vector2.Down };
	// Horizontal arms longer than the vertical ones, like Eigong's flare.
	private static readonly float[] LargosCruz = { 58f, 58f, 38f, 38f };
	private Vector2[] Brazos;
	private float[] Largos;

	private readonly RandomNumberGenerator _rng = new();
	private Line2D[] _brillo;
	private Line2D[] _nucleo;
	private readonly Line2D[] _ramas = new Line2D[6];
	private PointLight2D _luz;
	private CpuParticles2D _chispas;
	private float _t;
	private float _proximo;

	public override void _Ready()
	{
		_rng.Randomize();
		ZIndex = 6;
		Brazos = Direcciones ?? Cruz;
		Largos = LargosBrazos ?? LargosCruz;
		_brillo = new Line2D[Brazos.Length];
		_nucleo = new Line2D[Brazos.Length];
		var aditivo = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
		var punta = new Curve();
		punta.AddPoint(new Vector2(0f, 1f));
		punta.AddPoint(new Vector2(0.7f, 0.55f));
		punta.AddPoint(new Vector2(1f, 0f));
		for (int i = 0; i < Brazos.Length; i++)
		{
			_brillo[i] = new Line2D { Width = 9f, WidthCurve = punta, Material = aditivo, DefaultColor = ColorRayo * new Color(1f, 1f, 1f, 0.6f), JointMode = Line2D.LineJointMode.Sharp };
			_nucleo[i] = new Line2D { Width = 2.6f, WidthCurve = punta, Material = aditivo, DefaultColor = Colors.White.Lerp(ColorRayo, 0.25f), JointMode = Line2D.LineJointMode.Sharp };
			AddChild(_brillo[i]);
			AddChild(_nucleo[i]);
		}
		for (int i = 0; i < _ramas.Length; i++)
		{
			_ramas[i] = new Line2D { Width = 2f, WidthCurve = punta, Material = aditivo, DefaultColor = ColorRayo.Lerp(Colors.White, 0.35f) };
			AddChild(_ramas[i]);
		}
		_luz = new PointLight2D
		{
			Texture = GD.Load<Texture2D>("res://resources/particles/SoftDotGradient.tres"),
			Color = ColorRayo,
			Energy = 1.6f,
			TextureScale = 1.6f * Tamano,
		};
		AddChild(_luz);
		_chispas = new CpuParticles2D
		{
			Amount = (int)(18 * Furia),
			Lifetime = 0.3f,
			Explosiveness = 0.15f,
			Spread = 180f,
			InitialVelocityMin = 90f * Tamano,
			InitialVelocityMax = 260f * Tamano,
			Gravity = new Vector2(0f, 300f),
			Texture = GD.Load<Texture2D>("res://resources/particles/SoftDotGradient.tres"),
			ScaleAmountMin = 0.04f,
			ScaleAmountMax = 0.1f,
			Color = ColorRayo.Lerp(Colors.White, 0.3f),
			Material = aditivo,
		};
		AddChild(_chispas);
		_chispas.Emitting = true;
		Redibujar(0.15f);
	}

	public override void _Process(double delta)
	{
		_t += (float)delta;
		float k = _t / Mathf.Max(0.01f, Duracion);
		if (k >= 1f)
		{
			QueueFree();
			return;
		}
		_proximo -= (float)delta;
		// Fast flare-out, then it crackles at full size, then it frays away.
		float crecer = Mathf.Clamp(_t / Mathf.Max(0.01f, Entrada), 0f, 1f);
		if (_proximo <= 0f)
		{
			_proximo = Redibujo * _rng.RandfRange(0.6f, 1.3f);
			Redibujar(crecer);
		}
		float fuera = k > EmpiezaSalida ? 1f - (k - EmpiezaSalida) / Mathf.Max(0.01f, 1f - EmpiezaSalida) : 1f;
		Modulate = new Color(1f, 1f, 1f, fuera * _rng.RandfRange(0.65f, 1f));
		_luz.Energy = 1.6f * fuera * _rng.RandfRange(0.5f, 1.3f);
		if (k > 0.7f)
			_chispas.Emitting = false;
	}

	private void Redibujar(float crecer)
	{
		// The whole cross twitches: a small turn and a nudge each redraw.
		Rotation = _rng.RandfRange(-0.16f, 0.16f) * Furia;
		for (int i = 0; i < Brazos.Length; i++)
		{
			// The arms crawl: each redraw picks a new length, longer as it grows in.
			float largo = Largos[i] * Tamano * crecer * _rng.RandfRange(0.7f, 1.25f);
			Vector2[] pts = Zigzag(Vector2.Zero, Brazos[i] * largo, 7, 5.5f * Furia * Tamano);
			_brillo[i].Points = pts;
			_nucleo[i].Points = pts;
			_brillo[i].Width = 9f * Tamano * _rng.RandfRange(0.7f, 1.2f);
		}
		// Forks: off a random point of a random arm, a short crooked branch at an angle.
		for (int i = 0; i < _ramas.Length; i++)
		{
			if (_rng.Randf() > 0.45f * Furia)
			{
				_ramas[i].Points = System.Array.Empty<Vector2>();
				continue;
			}
			int brazo = _rng.RandiRange(0, Brazos.Length - 1);
			Vector2[] base_ = _nucleo[brazo].Points;
			if (base_.Length < 3)
				continue;
			Vector2 desde = base_[_rng.RandiRange(1, base_.Length - 2)];
			Vector2 dir = Brazos[brazo].Rotated(_rng.RandfRange(0.5f, 1.1f) * (_rng.Randf() < 0.5f ? -1f : 1f));
			_ramas[i].Points = Zigzag(desde, desde + dir * _rng.RandfRange(10f, 24f) * Tamano, 4, 3f * Tamano);
		}
	}

	private Vector2[] Zigzag(Vector2 a, Vector2 b, int tramos, float desvio)
	{
		var pts = new Vector2[tramos + 1];
		Vector2 normal = (b - a).Orthogonal().Normalized();
		for (int j = 0; j <= tramos; j++)
		{
			float t = j / (float)tramos;
			// Ends pinned (centre and tip), the middle thrashes.
			float libre = j == 0 || j == tramos ? 0f : Mathf.Sin(t * Mathf.Pi);
			pts[j] = a.Lerp(b, t) + normal * _rng.RandfRange(-desvio, desvio) * libre;
		}
		return pts;
	}
}
