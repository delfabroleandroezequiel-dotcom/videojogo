using Godot;

namespace Metroidvania.World;

// Contrapeso de mina: dos plataformas colgadas de una misma soga que pasa por dos poleas. Parado
// en una, se hunde y la otra sube lo mismo; al bajarte vuelven solas a su equilibrio. Obliga a
// plataformear: pararte en A sube a B hasta una cornisa, pero si te quedás quieto A te mete en lo
// que haya abajo (ácido, pinchos). Saltar de A a B en el momento justo es la forma de llegar arriba.
//
// El nodo está en el medio de la viga de las poleas. Las plataformas cuelgan a ±Separacion/2,
// `Cuerda` px por debajo cuando están en equilibrio. `Equilibrio` corre ese punto de reposo
// (positivo = A descansa más abajo y B más arriba, como si A tuviera lastre).
[Tool]
public partial class Contrapeso : Node2D
{
	private float _separacion = 192f;
	[Export] public float Separacion { get => _separacion; set { _separacion = value; QueueRedraw(); } }

	private float _cuerda = 192f;
	[Export] public float Cuerda { get => _cuerda; set { _cuerda = value; QueueRedraw(); } }

	private float _rango = 128f;
	// Cuánto puede bajar (y subir) cada plataforma desde el centro.
	[Export] public float Rango { get => _rango; set { _rango = Mathf.Max(0f, value); QueueRedraw(); } }

	private float _equilibrio;
	[Export] public float Equilibrio { get => _equilibrio; set { _equilibrio = value; QueueRedraw(); } }

	[Export] public float AnchoPlataforma = 80f;
	[Export] public float VelocidadHundir = 120f;
	[Export] public float VelocidadVolver = 50f;
	// Un instante antes de empezar a hundirse, para que el salto a la otra se pueda leer.
	[Export] public float Demora = 0.15f;

	[ExportGroup("Arte")]
	[Export] public Texture2D ArtePlataforma;
	[Export] public Texture2D ArtePolea;
	[Export] public float EscalaPlataforma = 0.7f;
	// Fila del dibujo (px de la textura) donde está la cara de arriba del tablón.
	[Export] public float BordePlataforma = 30f;
	[Export] public float EscalaPolea = 0.5f;
	[Export] public Color ColorSoga = new(0.55f, 0.45f, 0.3f, 1f);

	private sealed class Lado
	{
		public AnimatableBody2D Cuerpo;
		public Area2D Sensor;
		public Node2D Jugador;
		public float Pisado;
	}

	private Lado _a, _b;
	private Sprite2D _poleaA, _poleaB;
	private float _d; // cuánto bajó A respecto del centro (B subió lo mismo)

	public override void _Ready()
	{
		_d = Mathf.Clamp(_equilibrio, -_rango, _rango);
		if (Engine.IsEditorHint())
			return;
		_a = NuevoLado();
		_b = NuevoLado();
		_poleaA = NuevaPolea(-_separacion / 2f);
		_poleaB = NuevaPolea(_separacion / 2f);
		Colocar();
	}

	private Sprite2D NuevaPolea(float x)
	{
		if (ArtePolea == null)
			return null;
		var s = new Sprite2D { Texture = ArtePolea, Position = new Vector2(x, 0f), Scale = Vector2.One * EscalaPolea, TextureFilter = TextureFilterEnum.Nearest, ZIndex = 1 };
		AddChild(s);
		return s;
	}

	private Lado NuevoLado()
	{
		var l = new Lado();
		l.Cuerpo = new AnimatableBody2D { SyncToPhysics = true, CollisionMask = 0 };
		l.Cuerpo.AddChild(new CollisionShape2D
		{
			Shape = new RectangleShape2D { Size = new Vector2(AnchoPlataforma, 12f) },
			OneWayCollision = true,
			Position = new Vector2(0f, 6f),
		});
		if (ArtePlataforma != null)
		{
			var spr = new Sprite2D { Texture = ArtePlataforma, Scale = Vector2.One * EscalaPlataforma, TextureFilter = TextureFilterEnum.Nearest };
			spr.Offset = new Vector2(0f, ArtePlataforma.GetHeight() * 0.5f - BordePlataforma);
			l.Cuerpo.AddChild(spr);
		}
		else
		{
			l.Cuerpo.AddChild(new Polygon2D
			{
				Color = new Color(0.62f, 0.46f, 0.27f),
				Polygon = new[] { new Vector2(-AnchoPlataforma / 2, 0), new Vector2(AnchoPlataforma / 2, 0), new Vector2(AnchoPlataforma / 2, 12), new Vector2(-AnchoPlataforma / 2, 12) },
			});
		}
		// Sensor fino justo arriba del tablón: quién está parado encima.
		l.Sensor = new Area2D { CollisionLayer = 0, CollisionMask = 2, Monitorable = false };
		l.Sensor.AddChild(new CollisionShape2D
		{
			Shape = new RectangleShape2D { Size = new Vector2(AnchoPlataforma - 4f, 14f) },
			Position = new Vector2(0f, -7f),
		});
		l.Cuerpo.AddChild(l.Sensor);
		l.Sensor.BodyEntered += b => { if (b.IsInGroup("player")) l.Jugador = b; };
		l.Sensor.BodyExited += b => { if (b == l.Jugador) l.Jugador = null; };
		AddChild(l.Cuerpo);
		return l;
	}

	private static bool Parado(Lado l) =>
		l.Jugador is CharacterBody2D c && IsInstanceValid(c) && c.IsOnFloor() && c.Velocity.Y >= -1f;

	public override void _PhysicsProcess(double delta)
	{
		if (Engine.IsEditorHint())
			return;
		float dt = (float)delta;
		bool enA = Parado(_a), enB = Parado(_b);
		_a.Pisado = enA ? _a.Pisado + dt : 0f;
		_b.Pisado = enB ? _b.Pisado + dt : 0f;
		float objetivo = Mathf.Clamp(_equilibrio, -_rango, _rango);
		float vel = VelocidadVolver;
		if (enA && _a.Pisado >= Demora) { objetivo = _rango; vel = VelocidadHundir; }
		else if (enB && _b.Pisado >= Demora) { objetivo = -_rango; vel = VelocidadHundir; }
		_d = Mathf.MoveToward(_d, objetivo, vel * dt);
		Colocar();
	}

	private void Colocar()
	{
		_a.Cuerpo.Position = new Vector2(-_separacion / 2f, _cuerda + _d);
		_b.Cuerpo.Position = new Vector2(_separacion / 2f, _cuerda - _d);
		if (_poleaA != null) _poleaA.Rotation = _d / 24f;
		if (_poleaB != null) _poleaB.Rotation = _d / 24f;
		QueueRedraw();
	}

	public override void _Draw()
	{
		float ya = _cuerda + _d, yb = _cuerda - _d;
		float h = AnchoPlataforma / 2f - 6f;
		// Viga entre poleas y las dos sogas de cada plataforma (a sus ganchos).
		DrawLine(new Vector2(-_separacion / 2f, 0f), new Vector2(_separacion / 2f, 0f), ColorSoga, 3f);
		foreach (var (x, y) in new[] { (-_separacion / 2f, ya), (_separacion / 2f, yb) })
		{
			DrawLine(new Vector2(x, 0f), new Vector2(x - h, y - 2f), ColorSoga, 2f);
			DrawLine(new Vector2(x, 0f), new Vector2(x + h, y - 2f), ColorSoga, 2f);
		}
		if (Engine.IsEditorHint())
		{
			foreach (float x in new[] { -_separacion / 2f, _separacion / 2f })
			{
				DrawCircle(new Vector2(x, 0f), 8f, Colors.Orange);
				DrawLine(new Vector2(x, _cuerda - _rango), new Vector2(x, _cuerda + _rango), new Color(1f, 1f, 0f, 0.5f), 1f);
			}
			DrawRect(new Rect2(-_separacion / 2f - AnchoPlataforma / 2f, ya, AnchoPlataforma, 12f), Colors.SaddleBrown);
			DrawRect(new Rect2(_separacion / 2f - AnchoPlataforma / 2f, yb, AnchoPlataforma, 12f), Colors.SaddleBrown);
		}
	}
}
