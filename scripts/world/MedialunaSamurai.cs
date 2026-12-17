using Godot;

namespace Metroidvania.World;

// The samurai's katana crescent for the three-hit combo (2026-12-16: the old thin arc trail, the
// same for all three hits, didn't convince the author). A solid crescent that is swept out behind
// the blade: thick right behind the edge, tapering to a hair at the tail, its outer rim ragged and
// trembling (no perfect geometry), a hot white core inside a coloured glow. Once the swing ends it
// thins from the inside out, drifts a little along the swing and breaks into sparks.
// Angles in degrees around Centro: 0 = right, -90 = up, +90 = down. An ellipse (RadioX/RadioY) lets
// a flat horizontal cut read as a sweep across the body. Placed in world space by the caller.
public partial class MedialunaSamurai : Node2D
{
	public Color ColorCorte = new(0.78f, 0.88f, 1f, 1f);
	public float RadioX = 90f;
	public float RadioY = 90f;
	public float Desde = -120f;
	public float Hasta = 60f;
	public float Grosor = 22f;
	public float Barrido = 0.08f;
	public float Vida = 0.3f;
	public float Furia = 1f;

	private const int Pasos = 40;
	private readonly RandomNumberGenerator _rng = new();
	private readonly float[] _ruido = new float[Pasos + 1];
	private float _t;
	private float _redibujo;
	private bool _chispas;

	public override void _Ready()
	{
		_rng.Randomize();
		ZIndex = 6;
		Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
		NuevoRuido();
		var luz = new PointLight2D
		{
			Texture = GD.Load<Texture2D>("res://resources/particles/SoftDotGradient.tres"),
			Color = ColorCorte,
			Energy = 1.8f,
			TextureScale = Mathf.Max(RadioX, RadioY) / 40f,
		};
		AddChild(luz);
		luz.CreateTween().TweenProperty(luz, "energy", 0f, Barrido + Vida);
	}

	private void NuevoRuido()
	{
		for (int i = 0; i <= Pasos; i++)
			_ruido[i] = _rng.RandfRange(-1f, 1f);
	}

	public override void _Process(double delta)
	{
		float dt = (float)delta;
		_t += dt;
		_redibujo -= dt;
		if (_redibujo <= 0f)
		{
			_redibujo = 0.033f;
			NuevoRuido();
		}
		if (!_chispas && _t >= Barrido)
		{
			_chispas = true;
			Chispas();
		}
		if (_t > Barrido + Vida + 0.05f)
		{
			QueueFree();
			return;
		}
		QueueRedraw();
	}

	private Vector2 Borde(float grados, float extra)
	{
		float a = Mathf.DegToRad(grados);
		return new Vector2(Mathf.Cos(a) * (RadioX + extra), Mathf.Sin(a) * (RadioY + extra));
	}

	public override void _Draw()
	{
		// Head: where the blade is now. Tail: chases the head, so the crescent grows and then shrinks.
		float barrido = Mathf.Clamp(_t / Barrido, 0f, 1f);
		float cabeza = Mathf.Lerp(Desde, Hasta, Mathf.Ease(barrido, 0.5f));
		float muere = Mathf.Clamp((_t - Barrido) / Vida, 0f, 1f);
		float cola = Mathf.Lerp(Desde, cabeza, Mathf.Clamp(muere * 1.15f, 0f, 1f) * 0.85f);
		if (Mathf.Abs(cabeza - cola) < 1f)
			return;
		float grosor = Grosor * (1f - muere * 0.8f);
		float alfa = 1f - Mathf.Ease(muere, 1.6f);
		// Drift along the swing while it fades.
		Vector2 deriva = (Borde(Hasta, 0f) - Borde(Desde, 0f)).Normalized() * 14f * muere;

		var fuera = new Vector2[Pasos + 1];
		var dentro = new Vector2[Pasos + 1];
		var nucleoFuera = new Vector2[Pasos + 1];
		var nucleoDentro = new Vector2[Pasos + 1];
		for (int i = 0; i <= Pasos; i++)
		{
			float f = i / (float)Pasos; // 0 = tail, 1 = head
			float g = Mathf.Lerp(cola, cabeza, f);
			// Thick right behind the edge, a hair at the tail; a short rounded nose at the head.
			float perfil = Mathf.Pow(f, 1.4f) * Mathf.Min(1f, (1f - f) * 9f + 0.25f);
			float ancho = grosor * perfil;
			float temblor = _ruido[i] * 1.6f * Furia * (0.4f + f);
			fuera[i] = Borde(g, temblor) + deriva;
			dentro[i] = Borde(g, -ancho + temblor * 0.5f) + deriva;
			nucleoFuera[i] = Borde(g, -ancho * 0.12f + temblor * 0.6f) + deriva;
			nucleoDentro[i] = Borde(g, -ancho * 0.45f + temblor * 0.3f) + deriva;
		}
		DibujarFranja(fuera, dentro, ColorCorte * new Color(1f, 1f, 1f, 0.55f * alfa));
		DibujarFranja(nucleoFuera, nucleoDentro, Colors.White.Lerp(ColorCorte, 0.2f) * new Color(1f, 1f, 1f, alfa));
		// The hot edge itself.
		DrawPolyline(fuera, Colors.White * new Color(1f, 1f, 1f, 0.9f * alfa), 1.5f, true);
	}

	// Quad by quad: the trembling rim makes the whole outline self-intersect, and a single
	// polygon then fails to triangulate (only the edge line showed).
	private void DibujarFranja(Vector2[] a, Vector2[] b, Color c)
	{
		var cuad = new Vector2[4];
		var colores = new[] { c, c, c, c };
		for (int i = 0; i < a.Length - 1; i++)
		{
			cuad[0] = a[i];
			cuad[1] = a[i + 1];
			cuad[2] = b[i + 1];
			cuad[3] = b[i];
			// DrawPrimitive draws the two triangles as given, no triangulation to fail.
			DrawPrimitive(cuad, colores, null);
		}
	}

	// When the swing lands: sparks shed along the arc, flung outward.
	private void Chispas()
	{
		var p = new CpuParticles2D
		{
			Emitting = false,
			OneShot = true,
			Amount = (int)(26 * Furia),
			Lifetime = 0.4f,
			Explosiveness = 0.85f,
			EmissionShape = CpuParticles2D.EmissionShapeEnum.Points,
			Spread = 50f,
			Gravity = new Vector2(0f, 300f),
			InitialVelocityMin = 70f,
			InitialVelocityMax = 200f * Furia,
			Texture = GD.Load<Texture2D>("res://resources/particles/SoftDotGradient.tres"),
			ScaleAmountMin = 0.04f,
			ScaleAmountMax = 0.1f,
			Color = ColorCorte,
		};
		var puntos = new Vector2[12];
		var normales = new Vector2[12];
		for (int i = 0; i < puntos.Length; i++)
		{
			float g = Mathf.Lerp(Desde, Hasta, (i + 0.5f) / puntos.Length);
			puntos[i] = Borde(g, 0f);
			normales[i] = puntos[i].Normalized();
		}
		p.EmissionPoints = puntos;
		p.EmissionNormals = normales;
		p.Direction = Vector2.Right;
		AddChild(p);
		p.Emitting = true;
	}
}
