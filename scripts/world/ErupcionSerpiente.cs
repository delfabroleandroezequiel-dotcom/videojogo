using Godot;

namespace Metroidvania.World;

// Lo que vuela cuando la serpiente de la carrera sale del veneno (2026-12-24): piedras, tablones del
// puente, goterones de ácido, espuma y luz. Puro visual, no daña. Todo va con el tiempo del juego, así
// en cámara lenta queda colgado en el aire. `arrastre` = velocidad que hereda de la vagoneta, para que
// los pedazos no se queden atrás de la cámara.
public static class ErupcionSerpiente
{
	private static readonly Color Veneno = new(0.45f, 1f, 0.25f);
	private static readonly GroundSlamFx.Palette Piedra = new()
	{
		Hot = new Color(0.4f, 0.9f, 0.2f), Core = new Color(0.85f, 1f, 0.6f), Rock = new Color(0.33f, 0.29f, 0.27f),
		Dust = new Color(0.4f, 0.45f, 0.32f, 0.6f), Light = Veneno,
	};

	public static Texture2D Punto => GD.Load<Texture2D>("res://resources/particles/SoftDotGradient.tres");
	public static CanvasItemMaterial Aditivo => new() { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };

	// Burbujeo previo en la superficie del veneno. Queda como hijo de `padre`; lo apaga quien lo pide.
	public static CpuParticles2D Hervor(Node padre)
	{
		CpuParticles2D p = Gotas(70, 0.6f, 60f, 260f, 0.12f, 0.4f, 45f);
		p.EmissionRectExtents = new Vector2(110f, 6f);
		p.OneShot = false;
		p.Explosiveness = 0f;
		padre.AddChild(p);
		p.Emitting = true;
		return p;
	}

	public static void Estallar(Node escena, Vector2 origen, float arrastre, float fuerza)
	{
		for (int i = 0; i < Mathf.RoundToInt(20 * fuerza); i++)
			Lanzar(escena, GroundSlamFx.MakeRock((float)GD.RandRange(7.0, 24.0), Piedra), origen, arrastre, fuerza);

		var viga = GD.Load<Texture2D>("res://assets/sprites/deco/MinaKit/VigaMadera.png");
		for (int i = 0; i < Mathf.RoundToInt(6 * fuerza); i++)
		{
			// Cada tablón es un pedazo distinto de la viga del puente.
			float ancho = viga.GetWidth(), corte = ancho * (float)GD.RandRange(0.16, 0.3);
			var tabla = new Sprite2D
			{
				Texture = viga, RegionEnabled = true, Scale = Vector2.One * 0.6f, Modulate = new Color(0.75f, 0.7f, 0.66f),
				RegionRect = new Rect2((float)GD.RandRange(0.0, ancho - corte), 0f, corte, viga.GetHeight()),
			};
			Lanzar(escena, tabla, origen, arrastre, fuerza);
		}

		for (int i = 0; i < Mathf.RoundToInt(26 * fuerza); i++)
		{
			// Goterón deforme: un cuerpo estirado con la cola deshecha en pedazos, no una bolita.
			var gota = new Node2D();
			float e = (float)GD.RandRange(0.12, 0.42);
			int trozos = GD.RandRange(4, 6);
			for (int k = 0; k < trozos; k++)
			{
				float q = 1f - k / (float)trozos;
				gota.AddChild(new Sprite2D
				{
					Texture = Punto, Material = Aditivo, Modulate = Veneno * (0.45f + 0.4f * q),
					Position = new Vector2((float)GD.RandRange(-9.0, 9.0), k * 34f * (float)GD.RandRange(0.7, 1.2)) * e * 1.6f,
					Scale = new Vector2(e * q * (float)GD.RandRange(0.7, 1.1), e * (0.7f + q) * (float)GD.RandRange(0.8, 1.3)),
				});
			}
			gota.AddChild(new Sprite2D { Texture = Punto, Material = Aditivo, Modulate = new Color(0.8f, 1f, 0.55f, 0.8f), Scale = new Vector2(e * 0.3f, e * 0.6f) });
			Lanzar(escena, gota, origen, arrastre, fuerza * 1.1f, girar: false);
		}

		// La columna de veneno que levanta al salir.
		foreach ((int n, float vMin, float vMax, float eMax, float abre) in new[] { (110, 260f, 820f, 0.85f, 24f), (90, 150f, 620f, 0.4f, 65f) })
		{
			CpuParticles2D p = Gotas(Mathf.RoundToInt(n * fuerza), 1.1f, vMin * fuerza, vMax * fuerza, 0.15f, eMax, abre);
			escena.AddChild(p);
			p.GlobalPosition = origen;
			// Con arrastre: las partículas nacen en el mundo y la gravedad en x las lleva para adelante.
			p.Gravity = new Vector2(arrastre * 0.9f, 900f);
			p.Emitting = true;
			p.Finished += p.QueueFree;
		}

		var luz = new PointLight2D { Texture = Punto, Color = Veneno, Energy = 3f * fuerza, TextureScale = 14f };
		escena.AddChild(luz);
		luz.GlobalPosition = origen + new Vector2(0f, -120f);
		Tween t = luz.CreateTween();
		t.TweenProperty(luz, "energy", 0f, 0.9f);
		t.TweenCallback(Callable.From(luz.QueueFree));
	}

	// Salpicadura chica (un escupitajo que revienta).
	public static void Salpicar(Node padre, Vector2 donde, float arrastre, float abre = 180f)
	{
		CpuParticles2D p = Gotas(26, 0.45f, 80f, 300f, 0.1f, 0.35f, abre);
		p.EmissionRectExtents = new Vector2(8f, 8f);
		padre.AddChild(p);
		p.GlobalPosition = donde;
		p.Gravity = new Vector2(arrastre * 2f, 700f);
		p.Emitting = true;
		p.Finished += p.QueueFree;
	}

	private static CpuParticles2D Gotas(int n, float vida, float vMin, float vMax, float eMin, float eMax, float abre)
	{
		var rampa = new Gradient();
		rampa.SetColor(0, Veneno with { A = 0.9f });
		rampa.SetColor(1, Veneno with { A = 0f });
		return new CpuParticles2D
		{
			Texture = Punto, Material = Aditivo, Amount = Mathf.Max(1, n), Lifetime = vida, OneShot = true, Explosiveness = 0.85f,
			Emitting = false, LocalCoords = false, ZIndex = 5, EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
			EmissionRectExtents = new Vector2(70f, 8f), Direction = Vector2.Up, Spread = abre,
			InitialVelocityMin = vMin, InitialVelocityMax = vMax, Gravity = new Vector2(0f, 900f),
			ScaleAmountMin = eMin, ScaleAmountMax = eMax, ColorRamp = rampa,
		};
	}

	private static void Lanzar(Node escena, Node2D pieza, Vector2 origen, float arrastre, float fuerza, bool girar = true)
	{
		pieza.ZIndex = 6;
		escena.AddChild(pieza);
		Vector2 desde = origen + new Vector2((float)GD.RandRange(-70.0, 70.0), (float)GD.RandRange(-20.0, 10.0));
		pieza.GlobalPosition = desde;
		// Abanico hacia arriba, para todos lados; algunas pasan por encima del jugador.
		Vector2 v = Vector2.Up.Rotated((float)GD.RandRange(-1.1, 1.1)) * (float)GD.RandRange(520.0, 1250.0) * Mathf.Sqrt(fuerza)
			+ new Vector2(arrastre * (float)GD.RandRange(0.55, 1.0), 0f);
		float vida = (float)GD.RandRange(1.1, 1.7), giro = girar ? (float)GD.RandRange(-9.0, 9.0) : 0f;
		Tween t = pieza.CreateTween();
		t.TweenMethod(Callable.From<float>(s =>
		{
			pieza.GlobalPosition = desde + v * s + new Vector2(0f, 600f * s * s);
			pieza.Rotation = girar ? giro * s : (v + new Vector2(0f, 1200f * s)).Angle() + Mathf.Pi / 2f;
		}), 0f, vida, vida);
		t.Parallel().TweenProperty(pieza, "modulate:a", 0f, 0.35f).SetDelay(vida - 0.35f);
		t.TweenCallback(Callable.From(pieza.QueueFree));
	}
}
