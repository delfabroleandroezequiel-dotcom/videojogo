using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Metroidvania.Player;
using Metroidvania.Shared;

namespace Metroidvania.World;

// White lightning "in accordion" (user, 2026-12-11), the Capataz's phase-two signature: when both
// fists (or the meteor) hit the floor, the floor cracks open with a white glow on both sides and short
// bolts erupt along it, one after another, travelling away from him; a held beat with the cracks
// pulsing; then the wave comes back towards him and closes in a last burst right next to him.
// Each bolt is low (a bit taller than Delfrad), so the answer is to jump it: twice from afar, once
// (the close) from up in his face, where the outgoing wave never reaches. Built in code, no sprites
// (enemy FX are procedural): a fixed jagged bolt per column that re-kinks a few times while it lives,
// a hot base, a light, sparks and rock chips. Spawn it with Lanzar at the impact point on the floor.
public partial class OlaRayos : Node2D
{
	public Stats Atacante;
	public float DanioMultiplicador = 0.8f;
	// First column this far from the impact, then one every Paso.
	public float Inicio = 140f;
	public float Paso = 74f;
	public int Columnas = 8;
	public float DemoraPaso = 0.055f;
	public float Pausa = 0.5f;
	public float VidaColumna = 0.32f;
	public float Alto = 64f;
	public float Ancho = 24f;
	// The close: a last pair this far from him.
	public float Cierre = 58f;
	public Color ColorBrillo = new(0.66f, 0.76f, 1f, 1f);
	public Color ColorNucleo = new(1f, 1f, 1f, 1f);
	public string SonidosCategoria = "Voice/Capataz";

	private float _limiteIzq = float.NegativeInfinity;
	private float _limiteDer = float.PositiveInfinity;
	private readonly Line2D[] _grietaBrillo = new Line2D[2];
	private readonly Line2D[] _grietaNucleo = new Line2D[2];
	private readonly RandomNumberGenerator _rng = new();
	private CanvasItemMaterial _aditivo;
	private Texture2D _punto;
	private float _alcance;

	public static OlaRayos Lanzar(Node2D padre, Vector2 puntoEnElSuelo, Stats atacante, System.Action<OlaRayos> ajustar = null)
	{
		// Placed before it enters the tree: _Ready measures the walls from here.
		var ola = new OlaRayos { Name = "OlaRayos", Atacante = atacante, ZIndex = 4, Position = padre.ToLocal(puntoEnElSuelo) };
		ajustar?.Invoke(ola);
		padre.AddChild(ola);
		return ola;
	}

	// Total time from the impact until the close has burnt out (the Capataz stays down this long).
	public float Duracion => Columnas * DemoraPaso * 2f + Pausa + VidaColumna;

	public override void _Ready()
	{
		_rng.Randomize();
		_aditivo = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
		_punto = GD.Load<Texture2D>("res://resources/particles/SoftDotGradient.tres");
		_alcance = Inicio + Paso * (Columnas - 1);
		MedirParedes();
		for (int s = 0; s < 2; s++)
		{
			_grietaBrillo[s] = new Line2D { Width = 10f, DefaultColor = ColorBrillo with { A = 0.3f }, Material = _aditivo, JointMode = Line2D.LineJointMode.Round, Modulate = new Color(1f, 1f, 1f, 0f) };
			_grietaNucleo[s] = new Line2D { Width = 1.4f, DefaultColor = ColorNucleo, Material = _aditivo, Modulate = new Color(1f, 1f, 1f, 0f) };
			AddChild(_grietaBrillo[s]);
			AddChild(_grietaNucleo[s]);
		}
		_ = Correr();
	}

	// Walls cut the wave short: a ray each way at shin height.
	private void MedirParedes()
	{
		var space = GetWorld2D().DirectSpaceState;
		Vector2 desde = GlobalPosition + new Vector2(0f, -20f);
		for (int s = -1; s <= 1; s += 2)
		{
			var q = PhysicsRayQueryParameters2D.Create(desde, desde + new Vector2(s * (_alcance + 40f), 0f), 1u);
			var hit = space.IntersectRay(q);
			if (hit.Count == 0)
				continue;
			float x = ((Vector2)hit["position"]).X - GlobalPosition.X - s * Ancho * 0.6f;
			if (s < 0)
				_limiteIzq = x;
			else
				_limiteDer = x;
		}
	}

	// Inside the walls and with floor under it (no bolts hanging off a ledge or over a pit).
	private bool Cabe(float x)
	{
		if (x <= _limiteIzq || x >= _limiteDer)
			return false;
		Vector2 p = GlobalPosition + new Vector2(x, -6f);
		var q = PhysicsRayQueryParameters2D.Create(p, p + new Vector2(0f, 16f), 1u | PhysicsLayers.OneWayPlatforms);
		return GetWorld2D().DirectSpaceState.IntersectRay(q).Count > 0;
	}

	private async Task Correr()
	{
		Destello();
		Sfx.PlayIfExistsAt(this, SonidosCategoria, "Trueno", 2600f);
		var ida = new HashSet<Node2D>();
		var vuelta = new HashSet<Node2D>();
		// Out.
		for (int i = 0; i < Columnas; i++)
		{
			float d = Inicio + i * Paso;
			AbrirGrieta(d + Paso * 0.6f);
			for (int s = -1; s <= 1; s += 2)
				if (Cabe(s * d))
					Columna(s * d, ida, i % 2 == 0);
			if (!await Esperar(DemoraPaso))
				return;
		}
		// The held beat: the cracks breathe, and brighten just before the wave comes back.
		for (int s = 0; s < 2; s++)
		{
			Pulso(_grietaBrillo[s], 0.35f, 1f);
			Pulso(_grietaNucleo[s], 0.4f, 1f);
		}
		if (!await Esperar(Pausa))
			return;
		// Back in.
		Sfx.PlayIfExistsAt(this, SonidosCategoria, "Rayo", 2200f);
		for (int i = Columnas - 1; i >= 0; i--)
		{
			float d = Inicio + i * Paso;
			for (int s = -1; s <= 1; s += 2)
				if (Cabe(s * d))
					Columna(s * d, vuelta, i % 2 == 1);
			if (!await Esperar(DemoraPaso))
				return;
		}
		// The close, right next to him.
		for (int s = -1; s <= 1; s += 2)
			if (Cabe(s * Cierre))
				Columna(s * Cierre, vuelta, true, 1.12f);
		Sfx.PlayIfExistsAt(this, SonidosCategoria, "Rayo", 2200f);
		if (!await Esperar(VidaColumna + 0.05f))
			return;
		Tween apagar = CreateTween();
		for (int s = 0; s < 2; s++)
		{
			apagar.Parallel().TweenProperty(_grietaBrillo[s], "modulate:a", 0f, 0.45f);
			apagar.Parallel().TweenProperty(_grietaNucleo[s], "modulate:a", 0f, 0.45f);
		}
		apagar.TweenInterval(0.2f);
		apagar.TweenCallback(Callable.From(QueueFree));
	}

	private void Pulso(Line2D linea, float bajo, float alto)
	{
		Tween t = linea.CreateTween();
		t.TweenProperty(linea, "modulate:a", bajo, Pausa * 0.55f);
		t.TweenProperty(linea, "modulate:a", alto, Pausa * 0.45f).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.In);
	}

	private async Task<bool> Esperar(float s)
	{
		await ToSignal(GetTree().CreateTimer(s, false, true), SceneTreeTimer.SignalName.Timeout);
		return IsInstanceValid(this) && !IsQueuedForDeletion();
	}

	// The cracks run out along the floor just ahead of the bolts: a broken, kinked hairline (bright
	// where it's open, dark where it isn't) in a soft glow.
	private void AbrirGrieta(float hasta)
	{
		for (int s = 0; s < 2; s++)
		{
			float sign = s == 0 ? -1f : 1f;
			float lim = sign < 0 ? -_limiteIzq : _limiteDer;
			float fin = Mathf.Min(hasta, lim);
			var pts = new List<Vector2>();
			var grad = new Gradient();
			grad.RemovePoint(1);
			float y = 0f;
			for (float x = 18f; x <= fin; x += 6f)
			{
				// Fixed per x, so growing doesn't re-kink what's already open.
				y = Mathf.Clamp(y + Ruido(x * sign) * 2.2f, -3f, 0.5f);
				pts.Add(new Vector2(sign * x, y - 1f));
			}
			if (pts.Count < 2)
				continue;
			grad.SetColor(0, ColorNucleo with { A = 0.9f });
			for (int i = 1; i < pts.Count; i++)
			{
				float x = 18f + i * 6f;
				float n = Mathf.Abs(Ruido(x * sign * 0.37f + 5.1f));
				grad.AddPoint(i / (float)(pts.Count - 1), ColorNucleo with { A = n < 0.3f ? 0.08f : 0.35f + n * 0.65f });
			}
			_grietaBrillo[s].Points = pts.ToArray();
			_grietaNucleo[s].Points = pts.ToArray();
			_grietaNucleo[s].Gradient = grad;
			_grietaBrillo[s].Modulate = Colors.White;
			_grietaNucleo[s].Modulate = Colors.White;
		}
	}

	private static float Ruido(float x) => Mathf.Sin(x * 12.9898f) * 43758.547f % 1f;

	// The impact itself: a flat white flash on the floor and a hard light.
	private void Destello()
	{
		var flash = new Sprite2D
		{
			Texture = _punto,
			Material = _aditivo,
			Modulate = ColorNucleo,
			Scale = new Vector2(1.4f, 0.35f),
			Position = new Vector2(0f, -4f),
		};
		AddChild(flash);
		Tween t = flash.CreateTween();
		t.TweenProperty(flash, "scale", new Vector2(4.2f, 0.6f), 0.28f).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
		t.Parallel().TweenProperty(flash, "modulate:a", 0f, 0.32f);
		t.TweenCallback(Callable.From(flash.QueueFree));
		var luz = new PointLight2D
		{
			Texture = GD.Load<Texture2D>("res://resources/lighting/PointLightGradient.tres"),
			Color = ColorBrillo.Lerp(ColorNucleo, 0.5f),
			Energy = 2.6f,
			TextureScale = 3.2f,
			Position = new Vector2(0f, -30f),
		};
		AddChild(luz);
		Tween tl = luz.CreateTween();
		tl.TweenProperty(luz, "energy", 0f, 0.45f).SetEase(Tween.EaseType.Out);
		tl.TweenCallback(Callable.From(luz.QueueFree));
	}

	private void Columna(float x, HashSet<Node2D> golpeados, bool conLuz, float escala = 1f)
	{
		var c = new ColumnaRayo
		{
			Ola = this,
			Golpeados = golpeados,
			Alto = Alto * escala,
			ConLuz = conLuz,
			Position = new Vector2(x, 0f),
		};
		AddChild(c);
	}

	// One bolt out of the crack.
	private partial class ColumnaRayo : Node2D
	{
		public OlaRayos Ola;
		public HashSet<Node2D> Golpeados;
		public float Alto;
		public bool ConLuz;

		private Node2D _cuerpo;
		private Line2D _brillo, _rayo, _nucleo, _rama, _hebra;
		private Sprite2D _base, _punta, _halo;
		private float _t;
		private float _redibujo;
		private float _alto;
		private Hitbox _golpe;
		private readonly RandomNumberGenerator _rng = new();

		public override void _Ready()
		{
			_rng.Randomize();
			_cuerpo = new Node2D();
			AddChild(_cuerpo);
			var curva = new Curve();
			curva.AddPoint(new Vector2(0f, 1f));
			curva.AddPoint(new Vector2(0.75f, 0.7f));
			curva.AddPoint(new Vector2(1f, 0.2f));
			// A tall soft halo behind it all, so it lights the air and not just a line.
			float alto = Ola._punto.GetHeight();
			_halo = new Sprite2D { Texture = Ola._punto, Material = Ola._aditivo, Modulate = Ola.ColorBrillo with { A = 0.55f }, Position = new Vector2(0f, -Alto * 0.45f) };
			_halo.Scale = new Vector2(Ola.Ancho * 2.4f / alto, Alto * 1.5f / alto);
			_cuerpo.AddChild(_halo);
			_brillo = Linea(24f, Ola.ColorBrillo with { A = 0.36f }, curva);
			_hebra = Linea(2.6f, Ola.ColorBrillo.Lerp(Ola.ColorNucleo, 0.3f) with { A = 0.75f }, curva);
			_rayo = Linea(7f, Ola.ColorBrillo.Lerp(Ola.ColorNucleo, 0.5f), curva);
			_nucleo = Linea(2.6f, Ola.ColorNucleo, curva);
			_rama = Linea(2.2f, Ola.ColorBrillo.Lerp(Ola.ColorNucleo, 0.3f) with { A = 0.85f }, null);

			// Hot spot where it leaves the floor, and a small spark on the tip.
			_base = new Sprite2D { Texture = Ola._punto, Material = Ola._aditivo, Modulate = Ola.ColorNucleo, Scale = new Vector2(0.7f, 0.24f), Position = new Vector2(0f, -2f) };
			_punta = new Sprite2D { Texture = Ola._punto, Material = Ola._aditivo, Modulate = Ola.ColorBrillo, Scale = Vector2.One * 0.12f };
			_cuerpo.AddChild(_base);
			_cuerpo.AddChild(_punta);

			if (ConLuz)
			{
				var luz = new PointLight2D
				{
					Texture = GD.Load<Texture2D>("res://resources/lighting/PointLightGradient.tres"),
					Color = Ola.ColorBrillo,
					Energy = 1.5f,
					TextureScale = 1.1f,
					Position = new Vector2(0f, -Alto * 0.5f),
				};
				AddChild(luz);
				luz.CreateTween().TweenProperty(luz, "energy", 0f, Ola.VidaColumna).SetEase(Tween.EaseType.In);
			}

			Chispas();
			Esquirlas();

			_golpe = new Hitbox { Name = "Golpe", CollisionLayer = 0, CollisionMask = 2, KnockbackForce = 180f };
			_golpe.AddChild(new CollisionShape2D
			{
				Name = "CollisionShape2D",
				Shape = new RectangleShape2D { Size = new Vector2(Ola.Ancho, Alto) },
				Position = new Vector2(0f, -Alto * 0.5f),
				Disabled = true,
			});
			// One bolt per wave: the next column of the same wave can't hit the same body again.
			_golpe.TargetFilter = b => !Golpeados.Contains(b);
			_golpe.HitTarget += b => Golpeados.Add(b);
			AddChild(_golpe);
			if (IsInstanceValid(Ola.Atacante))
				_golpe.Activate(Ola.Atacante, damageMultiplier: Ola.DanioMultiplicador);
			Redibujar();
		}

		private Line2D Linea(float ancho, Color color, Curve curva)
		{
			var l = new Line2D
			{
				Width = ancho,
				DefaultColor = color,
				Material = Ola._aditivo,
				WidthCurve = curva,
				JointMode = Line2D.LineJointMode.Round,
				BeginCapMode = Line2D.LineCapMode.Round,
				EndCapMode = Line2D.LineCapMode.Round,
			};
			_cuerpo.AddChild(l);
			return l;
		}

		public override void _Process(double delta)
		{
			float dt = (float)delta;
			_t += dt;
			float vida = Ola.VidaColumna;
			// Erupts in a few frames, holds, then flickers out.
			_alto = Alto * Mathf.Min(1f, _t / 0.05f);
			float fin = vida - 0.12f;
			float a = _t < fin ? 1f : Mathf.Max(0f, 1f - (_t - fin) / 0.12f) * (_rng.Randf() < 0.35f ? 0.3f : 1f);
			_cuerpo.Modulate = new Color(1f, 1f, 1f, a);
			_redibujo -= dt;
			if (_redibujo <= 0f && _t < vida)
				Redibujar();
			if (_t >= fin && _golpe.IsActive)
				_golpe.Deactivate();
			// The sparks and chips outlive the bolt.
			if (_t >= vida + 0.6f)
				QueueFree();
		}

		private void Redibujar()
		{
			_redibujo = 0.04f;
			float h = Mathf.Max(6f, _alto);
			int n = Mathf.Max(3, Mathf.CeilToInt(h / 9f));
			var pts = new Vector2[n + 1];
			for (int i = 0; i <= n; i++)
			{
				float k = i / (float)n;
				float j = i == 0 ? 0f : _rng.RandfRange(-5.5f, 5.5f) * (0.5f + k);
				pts[i] = new Vector2(j, -h * k);
			}
			_brillo.Points = pts;
			_rayo.Points = pts;
			_nucleo.Points = pts;
			// A second, thinner strand wrapped round the first.
			var hebra = new Vector2[n + 1];
			for (int i = 0; i <= n; i++)
				hebra[i] = i == 0 || i == n ? pts[i] : pts[i] + new Vector2(_rng.RandfRange(-6f, 6f), _rng.RandfRange(-2f, 2f));
			_hebra.Points = hebra;
			_nucleo.DefaultColor = Ola.ColorNucleo with { A = _rng.RandfRange(0.8f, 1f) };
			_halo.Modulate = Ola.ColorBrillo with { A = _rng.RandfRange(0.4f, 0.6f) };
			_punta.Position = pts[n];
			_base.Scale = new Vector2(0.65f + _rng.Randf() * 0.2f, 0.22f + _rng.Randf() * 0.06f);
			// A short fork off the upper half now and then.
			if (_rng.Randf() < 0.6f)
			{
				int at = _rng.RandiRange(n / 2, n - 1);
				float lado = _rng.Randf() < 0.5f ? -1f : 1f;
				Vector2 o = pts[at];
				_rama.Points = new[] { o, o + new Vector2(lado * _rng.RandfRange(7f, 12f), -_rng.RandfRange(4f, 9f)), o + new Vector2(lado * _rng.RandfRange(13f, 20f), -_rng.RandfRange(2f, 12f)) };
				_rama.Visible = true;
			}
			else
			{
				_rama.Visible = false;
			}
		}

		private void Chispas()
		{
			var p = new CpuParticles2D
			{
				Emitting = false,
				OneShot = true,
				Amount = 10,
				Lifetime = 0.4f,
				Explosiveness = 0.9f,
				Direction = Vector2.Up,
				Spread = 55f,
				InitialVelocityMin = 90f,
				InitialVelocityMax = 230f,
				Gravity = new Vector2(0f, 520f),
				Texture = Ola._punto,
				Material = Ola._aditivo,
				ScaleAmountMin = 0.04f,
				ScaleAmountMax = 0.08f,
				Color = Ola.ColorNucleo,
				ColorRamp = new Gradient { Colors = new[] { Ola.ColorNucleo, Ola.ColorBrillo, Ola.ColorBrillo with { A = 0f } }, Offsets = new[] { 0f, 0.4f, 1f } },
				Position = new Vector2(0f, -3f),
				LocalCoords = false,
			};
			AddChild(p);
			p.Emitting = true;
		}

		// Bits of rock kicked out of the crack: weight, not just light.
		private void Esquirlas()
		{
			var p = new CpuParticles2D
			{
				Emitting = false,
				OneShot = true,
				Amount = 6,
				Lifetime = 0.55f,
				Explosiveness = 1f,
				Direction = Vector2.Up,
				Spread = 40f,
				InitialVelocityMin = 120f,
				InitialVelocityMax = 220f,
				Gravity = new Vector2(0f, 900f),
				Texture = Ola._punto,
				ScaleAmountMin = 0.03f,
				ScaleAmountMax = 0.06f,
				Color = new Color(0.32f, 0.27f, 0.25f, 1f),
				Position = new Vector2(0f, -2f),
				LocalCoords = false,
			};
			AddChild(p);
			p.Emitting = true;
		}
	}
}
