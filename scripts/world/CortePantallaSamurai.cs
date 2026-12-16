using Godot;

namespace Metroidvania.World;

// The samurai leader's screen-wide cut (the 33 % combo). The first version was two straight neon
// lines — a thin static warning and a full-width bar that just appeared — and the author didn't
// like it (2026-12-16: "las líneas rectas que ocupan todo el ancho no me convencen"). Now, in the
// same language as the lightning cross:
//  * Aviso: a slit that tears open from the middle outward, broken into pieces, jagged, flickering,
//    redrawn every few hundredths, spitting sparks along it.
//  * Cortar: the cut SWEEPS across from one side (a bright head leading), slightly bowed, tapered at
//    both ends, its edge trembling; then it tears into fragments that drift apart and fade, with a
//    burst of sparks and light all along. Red ones are angrier (more jitter and forks).
// Procedural (neon rule), additive. Positioned at the middle of the cut, local x from -Largo to +Largo.
public partial class CortePantallaSamurai : Node2D
{
	public Color ColorCorte = new(0.78f, 0.88f, 1f, 1f);
	public float Largo = 1100f;
	public float Furia = 1f;
	public bool DesdeIzquierda = true;

	private const int Puntos = 72;
	private const float Redibujo = 0.04f;
	private readonly RandomNumberGenerator _rng = new();
	private readonly CanvasItemMaterial _aditivo = new() { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
	private Line2D[] _rajas;
	private CpuParticles2D _chispasAviso;
	private float _t;
	private float _proximo;
	private bool _avisando;
	private float _arco;

	public override void _Ready()
	{
		_rng.Randomize();
		ZIndex = 6;
		_arco = _rng.RandfRange(4f, 9f) * (_rng.Randf() < 0.5f ? -1f : 1f);
	}

	// ── The warning slit ────────────────────────────────────────────────────────────────────

	public void Avisar()
	{
		_avisando = true;
		_t = 0f;
		_rajas = new Line2D[5];
		for (int i = 0; i < _rajas.Length; i++)
		{
			_rajas[i] = new Line2D
			{
				Width = 1.6f,
				Material = _aditivo,
				DefaultColor = ColorCorte * new Color(1f, 1f, 1f, 0.8f),
				JointMode = Line2D.LineJointMode.Sharp,
			};
			AddChild(_rajas[i]);
		}
		_chispasAviso = new CpuParticles2D
		{
			Amount = (int)(40 * Furia),
			Lifetime = 0.35f,
			EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
			EmissionRectExtents = new Vector2(10f, 1f),
			Direction = Vector2.Up,
			Spread = 180f,
			Gravity = new Vector2(0f, 120f),
			InitialVelocityMin = 20f,
			InitialVelocityMax = 70f * Furia,
			Texture = GD.Load<Texture2D>("res://resources/particles/SoftDotGradient.tres"),
			ScaleAmountMin = 0.03f,
			ScaleAmountMax = 0.08f,
			Color = ColorCorte,
			Material = _aditivo,
		};
		AddChild(_chispasAviso);
	}

	public override void _Process(double delta)
	{
		if (!_avisando)
			return;
		float dt = (float)delta;
		_t += dt;
		// Tears open from the middle outward, fast, then keeps crawling.
		float abierto = Largo * Mathf.Min(1f, Mathf.Ease(Mathf.Min(1f, _t / 0.22f), 0.4f));
		_chispasAviso.EmissionRectExtents = new Vector2(Mathf.Max(10f, abierto), 1.5f);
		_proximo -= dt;
		if (_proximo > 0f)
			return;
		_proximo = Redibujo;
		// Broken into pieces with irregular gaps, each redrawn jagged.
		float x = -abierto;
		float paso = abierto * 2f / _rajas.Length;
		for (int i = 0; i < _rajas.Length; i++)
		{
			float hueco = _rng.RandfRange(0.04f, 0.18f) * paso;
			float a = x + hueco * 0.5f, b = x + paso - hueco * 0.5f;
			x += paso;
			_rajas[i].Points = Zigzag(a, b, 12, 1.4f * Furia, 0f);
			_rajas[i].Modulate = new Color(1f, 1f, 1f, _rng.RandfRange(0.35f, 1f));
			_rajas[i].Width = _rng.RandfRange(1.1f, 2.2f);
		}
	}

	// ── The cut ─────────────────────────────────────────────────────────────────────────────

	public void Cortar()
	{
		_avisando = false;
		if (_rajas is not null)
			foreach (var r in _rajas)
				r.QueueFree();
		if (IsInstanceValid(_chispasAviso))
		{
			_chispasAviso.Emitting = false;
			GetTree().CreateTimer(0.5f).Timeout += () => { if (IsInstanceValid(_chispasAviso)) _chispasAviso.QueueFree(); };
		}

		var forma = new Curve();
		forma.AddPoint(new Vector2(0f, 0.05f));
		forma.AddPoint(new Vector2(0.12f, 0.8f));
		forma.AddPoint(new Vector2(0.5f, 1f));
		forma.AddPoint(new Vector2(0.88f, 0.8f));
		forma.AddPoint(new Vector2(1f, 0.05f));
		var brillo = new Line2D { Width = 16f, WidthCurve = forma, Material = _aditivo, DefaultColor = ColorCorte * new Color(1f, 1f, 1f, 0.75f), JointMode = Line2D.LineJointMode.Round };
		var nucleo = new Line2D { Width = 4f, WidthCurve = forma, Material = _aditivo, DefaultColor = Colors.White.Lerp(ColorCorte, 0.2f), JointMode = Line2D.LineJointMode.Round };
		AddChild(brillo);
		AddChild(nucleo);
		var cabeza = new PointLight2D
		{
			Texture = GD.Load<Texture2D>("res://resources/particles/SoftDotGradient.tres"),
			Color = ColorCorte,
			Energy = 2.4f,
			TextureScale = 2.2f,
		};
		AddChild(cabeza);

		Vector2[] linea = Zigzag(-Largo, Largo, Puntos, 2.2f * Furia, _arco);
		float sentido = DesdeIzquierda ? 1f : -1f;
		// The sweep: revealed from one side in 0.09 s, the head blazing.
		Tween barrido = CreateTween();
		barrido.TweenMethod(Callable.From<float>(f =>
		{
			int n = Mathf.Clamp((int)(f * Puntos), 2, Puntos);
			var parte = new Vector2[n];
			for (int i = 0; i < n; i++)
				parte[i] = linea[DesdeIzquierda ? i : Puntos - 1 - i];
			brillo.Points = parte;
			nucleo.Points = parte;
			cabeza.Position = parte[n - 1];
		}), 0f, 1f, 0.09f);
		barrido.TweenCallback(Callable.From(() =>
		{
			Chispazo();
			Rasgar(linea);
			if (Furia > 1.1f)
				Ramas(linea);
		}));
		// It trembles a moment, then thins out and goes.
		barrido.TweenMethod(Callable.From<float>(f =>
		{
			var temblor = Zigzag(-Largo, Largo, Puntos, 2.2f * Furia * (1f + f), _arco);
			brillo.Points = temblor;
			nucleo.Points = temblor;
		}), 0f, 1f, 0.06f);
		barrido.TweenProperty(brillo, "width", 0f, 0.14f);
		barrido.Parallel().TweenProperty(nucleo, "width", 0f, 0.1f);
		barrido.Parallel().TweenProperty(cabeza, "energy", 0f, 0.14f);
		barrido.TweenCallback(Callable.From(() => GetTree().CreateTimer(0.6f).Timeout += () => { if (IsInstanceValid(this)) QueueFree(); }));
		_ = sentido;
	}

	// Torn: short pieces of the cut drift apart, turn a little and fade.
	private void Rasgar(Vector2[] linea)
	{
		int piezas = _rng.RandiRange(12, 16);
		for (int k = 0; k < piezas; k++)
		{
			int i = _rng.RandiRange(0, Puntos - 6);
			int largo = _rng.RandiRange(2, 5);
			var pts = new Vector2[largo];
			for (int j = 0; j < largo; j++)
				pts[j] = linea[i + j];
			var trozo = new Line2D
			{
				Points = pts,
				Width = _rng.RandfRange(2f, 5f),
				Material = _aditivo,
				DefaultColor = ColorCorte.Lerp(Colors.White, 0.3f),
			};
			AddChild(trozo);
			Vector2 centro = pts[largo / 2];
			trozo.Position = Vector2.Zero;
			Vector2 deriva = new(_rng.RandfRange(-25f, 25f), _rng.RandfRange(-60f, 60f));
			Tween t = trozo.CreateTween().SetParallel();
			t.TweenProperty(trozo, "position", deriva, 0.45f).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
			t.TweenProperty(trozo, "modulate:a", 0f, 0.45f).SetDelay(0.05f);
			t.TweenProperty(trozo, "width", 0.5f, 0.45f);
			_ = centro;
		}
	}

	// Red ones throw forks off the cut.
	private void Ramas(Vector2[] linea)
	{
		for (int k = 0; k < 6; k++)
		{
			Vector2 desde = linea[_rng.RandiRange(4, Puntos - 5)];
			Vector2 dir = new Vector2(_rng.RandfRange(-0.6f, 0.6f), _rng.Randf() < 0.5f ? -1f : 1f).Normalized();
			var pts = new Vector2[5];
			for (int j = 0; j < pts.Length; j++)
				pts[j] = desde + dir * (j * _rng.RandfRange(6f, 11f)) + new Vector2(_rng.RandfRange(-4f, 4f), 0f);
			var rama = new Line2D { Points = pts, Width = 1.6f, Material = _aditivo, DefaultColor = ColorCorte, JointMode = Line2D.LineJointMode.Sharp };
			AddChild(rama);
			Tween t = rama.CreateTween();
			t.TweenProperty(rama, "modulate:a", 0f, 0.2f).SetDelay(0.05f);
		}
	}

	private void Chispazo()
	{
		var p = new CpuParticles2D
		{
			Emitting = false,
			OneShot = true,
			Amount = (int)(90 * Furia),
			Lifetime = 0.45f,
			Explosiveness = 0.9f,
			EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
			EmissionRectExtents = new Vector2(Largo, 3f),
			Direction = Vector2.Up,
			Spread = 180f,
			Gravity = new Vector2(0f, 260f),
			InitialVelocityMin = 60f,
			InitialVelocityMax = 240f * Furia,
			Texture = GD.Load<Texture2D>("res://resources/particles/SoftDotGradient.tres"),
			ScaleAmountMin = 0.04f,
			ScaleAmountMax = 0.12f,
			Color = ColorCorte,
			Material = _aditivo,
		};
		AddChild(p);
		p.Emitting = true;
		foreach (float x in new[] { -Largo * 0.55f, 0f, Largo * 0.55f })
		{
			var luz = new PointLight2D
			{
				Texture = GD.Load<Texture2D>("res://resources/particles/SoftDotGradient.tres"),
				Color = ColorCorte,
				Energy = 1.6f,
				TextureScale = 3.5f,
				Position = new Vector2(x, 0f),
			};
			AddChild(luz);
			luz.CreateTween().TweenProperty(luz, "energy", 0f, 0.3f);
		}
	}

	// A line from a to b in n points: bowed by `arco` in the middle, each point jittered.
	private Vector2[] Zigzag(float a, float b, int n, float temblor, float arco)
	{
		var pts = new Vector2[n];
		for (int i = 0; i < n; i++)
		{
			float f = i / (float)(n - 1);
			float x = Mathf.Lerp(a, b, f);
			float bow = arco * (1f - Mathf.Pow(2f * f - 1f, 2f));
			pts[i] = new Vector2(x, bow + _rng.RandfRange(-temblor, temblor));
		}
		return pts;
	}
}
