using Godot;
using Metroidvania.Shared;

namespace Metroidvania.World;

// Géiser de veneno de la carrera de vagoneta (greybox, 2026-12-18): sale del veneno que corre debajo
// de la vía y sube por encima de ella; se esquiva saltando con la vagoneta. No va a ritmo fijo: se
// dispara cuando llega el jugador (la carrera va a velocidad constante), así reaparecer en un punto
// de control lo encuentra siempre igual. Aviso → burbujea el veneno y se marca la columna fantasma a
// la altura de la vía (se ve desde lejos, con sonido); Subida → la columna sube del veneno; Disparo →
// pega mientras dura. Las fases van por distancia al jugador, no por reloj.
// Origen = el punto de la vía; el veneno está Profundidad px más abajo.
[Tool]
public partial class GeiserVeneno : Node2D
{
	private float _profundidad = 192f;
	private float _alto = 84f;
	private float _ancho = 44f;

	[Export]
	public float Profundidad
	{
		get => _profundidad;
		set { _profundidad = Mathf.Max(16f, value); QueueRedraw(); }
	}

	// Hasta dónde sube la columna por encima de la vía (la cubierta está a 30; parado llega a 94).
	[Export]
	public float Alto
	{
		get => _alto;
		set { _alto = Mathf.Max(40f, value); QueueRedraw(); }
	}

	[Export]
	public float Ancho
	{
		get => _ancho;
		set { _ancho = Mathf.Max(16f, value); QueueRedraw(); }
	}

	// Segundos de aviso antes de que suba (a la velocidad de la carrera: 1.5 s ≈ 450 px antes).
	[Export] public float Aviso = 1.5f;
	// Lo que tarda la columna en subir del veneno a la punta.
	[Export] public float Subida = 0.18f;
	[Export] public float Duracion = 0.7f;
	// La columna ya está arriba cuando al jugador le faltan estos px para llegar.
	[Export] public float Adelanto = 90f;
	// Velocidad de la vagoneta en la carrera (para calcular cuándo avisar).
	[Export] public float VelocidadCarrera = 300f;
	[Export] public int Danio = 20;

	private enum Fase { Esperando, Avisando, Subiendo, Disparando, Terminado }

	private Fase _fase = Fase.Esperando;
	private float _timer;
	private Hazard _zona;
	private Node2D _jugador;

	private static readonly Color Veneno = new(0.45f, 1f, 0.25f);
	private static readonly Color VenenoOscuro = new(0.15f, 0.45f, 0.12f);

	// Visual por código (2026-12-19, pedido del autor: nada de rectángulos ni sprites): puntos suaves
	// aditivos como el ácido. Burbujeo y luz de aviso en el veneno; el chorro es un río de gotas que
	// sube (tarda Subida en llegar arriba, así que se lo ve salir), con espuma que revienta en la
	// punta y gotas que caen por los costados.
	private static Texture2D _punto;
	private static Texture2D Punto => _punto ??= GD.Load<Texture2D>("res://resources/particles/SoftDotGradient.tres");
	private static CanvasItemMaterial _aditivo;
	private static CanvasItemMaterial Aditivo => _aditivo ??= new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };

	private CpuParticles2D _burbujas, _chorro, _nucleo, _espuma, _gotas;
	private PointLight2D _luz;

	public override void _Ready()
	{
		QueueRedraw();
		if (Engine.IsEditorHint())
			return;
		_zona = Hazard.CreateArea(this, false, Danio, 0f);
		float alto = _profundidad + _alto;
		_zona.AddChild(new CollisionShape2D
		{
			Shape = new RectangleShape2D { Size = new Vector2(_ancho, alto) },
			Position = new Vector2(0f, _profundidad - alto / 2f),
		});
		_zona.Monitoring = false;
		ZIndex = 3; // por encima del veneno y de la vía: el aviso tiene que verse
		ArmarVisual();
	}

	private CpuParticles2D Particulas(string nombre, int cantidad, float vida)
	{
		var p = new CpuParticles2D
		{
			Name = nombre, Texture = Punto, Material = Aditivo, Emitting = false, Amount = Mathf.Max(1, cantidad),
			Lifetime = vida, EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle, LocalCoords = false,
		};
		AddChild(p);
		return p;
	}

	private static Gradient Desvanecer(Color c, float a0, float a1)
	{
		var g = new Gradient();
		g.SetColor(0, c with { A = a0 });
		g.SetColor(1, c with { A = a1 });
		return g;
	}

	private void ArmarVisual()
	{
		float alto = _profundidad + _alto;
		float anchoK = _ancho / 44f; // la cortina es muchos chorros juntos
		float vel = alto / Mathf.Max(0.05f, Subida);

		_burbujas = Particulas("Burbujas", (int)(10 * anchoK), 0.5f);
		_burbujas.Position = new Vector2(0f, _profundidad);
		_burbujas.EmissionRectExtents = new Vector2(_ancho * 0.45f, 3f);
		_burbujas.Direction = Vector2.Up; _burbujas.Spread = 35f;
		_burbujas.InitialVelocityMin = 30f; _burbujas.InitialVelocityMax = 110f;
		_burbujas.Gravity = new Vector2(0f, 300f);
		_burbujas.ScaleAmountMin = 0.1f; _burbujas.ScaleAmountMax = 0.22f; // el punto mide 64 px
		_burbujas.ColorRamp = Desvanecer(Veneno, 0.9f, 0f);

		// El cuerpo: muchas gotas grandes que suben rápido y se pisan entre sí.
		_chorro = Particulas("Chorro", (int)(90 * anchoK), Subida * 1.15f);
		_chorro.Position = new Vector2(0f, _profundidad);
		_chorro.EmissionRectExtents = new Vector2(_ancho * 0.36f, 4f);
		_chorro.Direction = Vector2.Up; _chorro.Spread = 2.5f;
		_chorro.InitialVelocityMin = vel * 0.9f; _chorro.InitialVelocityMax = vel * 1.05f;
		_chorro.Gravity = Vector2.Zero;
		_chorro.ScaleAmountMin = 0.45f; _chorro.ScaleAmountMax = 0.75f;
		_chorro.ColorRamp = Desvanecer(Veneno * 0.8f, 0.85f, 0.6f);

		// El centro más claro, más angosto: da lectura de "columna" sin bordes rectos.
		_nucleo = Particulas("Nucleo", (int)(50 * anchoK), Subida * 1.1f);
		_nucleo.Position = new Vector2(0f, _profundidad);
		_nucleo.EmissionRectExtents = new Vector2(_ancho * 0.18f, 4f);
		_nucleo.Direction = Vector2.Up; _nucleo.Spread = 1.5f;
		_nucleo.InitialVelocityMin = vel; _nucleo.InitialVelocityMax = vel * 1.1f;
		_nucleo.Gravity = Vector2.Zero;
		_nucleo.ScaleAmountMin = 0.25f; _nucleo.ScaleAmountMax = 0.4f;
		_nucleo.ColorRamp = Desvanecer(new Color(0.85f, 1f, 0.6f), 0.9f, 0.7f);

		// La punta revienta: espuma que sale para los lados y cae.
		_espuma = Particulas("Espuma", (int)(28 * anchoK), 0.55f);
		_espuma.Position = new Vector2(0f, -_alto);
		_espuma.EmissionRectExtents = new Vector2(_ancho * 0.4f, 6f);
		_espuma.Direction = Vector2.Up; _espuma.Spread = 75f;
		_espuma.InitialVelocityMin = 60f; _espuma.InitialVelocityMax = 190f;
		_espuma.Gravity = new Vector2(0f, 700f);
		_espuma.ScaleAmountMin = 0.12f; _espuma.ScaleAmountMax = 0.28f;
		_espuma.ColorRamp = Desvanecer(Veneno, 1f, 0f);

		// Gotas que se desprenden de los costados y caen al veneno.
		_gotas = Particulas("Gotas", (int)(14 * anchoK), 0.7f);
		_gotas.Position = new Vector2(0f, -_alto * 0.3f);
		_gotas.EmissionRectExtents = new Vector2(_ancho * 0.55f, alto * 0.35f);
		_gotas.Direction = Vector2.Down; _gotas.Spread = 20f;
		_gotas.InitialVelocityMin = 20f; _gotas.InitialVelocityMax = 80f;
		_gotas.Gravity = new Vector2(0f, 900f);
		_gotas.ScaleAmountMin = 0.06f; _gotas.ScaleAmountMax = 0.11f;
		_gotas.ColorRamp = Desvanecer(Veneno, 0.9f, 0.2f);

		_luz = new PointLight2D
		{
			Texture = Punto, Color = Veneno, Energy = 0f, Position = new Vector2(0f, _profundidad - 20f),
			TextureScale = Mathf.Min(8f, 2f + anchoK), Enabled = true,
		};
		AddChild(_luz);
	}

	// Distancia (en x) que le falta al jugador para llegar al géiser.
	private float Falta() => GlobalPosition.X - _jugador.GlobalPosition.X;

	public override void _PhysicsProcess(double delta)
	{
		if (Engine.IsEditorHint())
			return;
		float dt = (float)delta;
		switch (_fase)
		{
			case Fase.Esperando:
				_jugador ??= GetTree().GetFirstNodeInGroup("player") as Node2D;
				if (_jugador != null && Falta() <= VelocidadCarrera * (Aviso + Subida) + Adelanto
					&& _jugador.GlobalPosition.X < GlobalPosition.X + 40f && Mathf.Abs(_jugador.GlobalPosition.Y - GlobalPosition.Y) < 400f)
				{
					_fase = Fase.Avisando;
					_burbujas.Emitting = true;
					Sfx.PlayIfExistsAt(this, "Bosses/AranaGigante", "Burbujeo", 900f);
				}
				break;
			case Fase.Avisando:
				if (!IsInstanceValid(_jugador) || Falta() <= VelocidadCarrera * Subida + Adelanto)
				{
					_fase = Fase.Subiendo;
					_timer = Subida;
					_chorro.Emitting = true;
					_nucleo.Emitting = true;
					Sfx.PlayAt(this, "Magic", "Waterspray", 1000f);
				}
				break;
			case Fase.Subiendo:
				_timer -= dt;
				if (_timer <= 0f)
				{
					_fase = Fase.Disparando;
					_timer = Duracion;
					_zona.SetDeferred(Area2D.PropertyName.Monitoring, true);
					_espuma.Emitting = true;
					_gotas.Emitting = true;
				}
				break;
			case Fase.Disparando:
				_timer -= dt;
				if (_timer <= 0f)
				{
					_fase = Fase.Terminado;
					_zona.SetDeferred(Area2D.PropertyName.Monitoring, false);
					foreach (var p in new[] { _burbujas, _chorro, _nucleo, _espuma, _gotas })
						p.Emitting = false;
				}
				break;
		}
		ActualizarLuz(dt);
	}

	private void ActualizarLuz(float dt)
	{
		float meta = _fase switch
		{
			Fase.Avisando => 0.35f + 0.25f * Mathf.Sin(Time.GetTicksMsec() * 0.018f),
			Fase.Subiendo or Fase.Disparando => 1.1f,
			_ => 0f,
		};
		_luz.Energy = Mathf.MoveToward(_luz.Energy, meta, dt * 4f);
		// La luz sube con el chorro.
		float y = _fase is Fase.Subiendo or Fase.Disparando ? -_alto * 0.4f : _profundidad - 20f;
		_luz.Position = new Vector2(0f, Mathf.MoveToward(_luz.Position.Y, y, dt * 1200f));
	}

	public override void _Draw()
	{
		// Solo en el editor: dónde está y hasta dónde llega.
		if (Engine.IsEditorHint())
			DrawRect(new Rect2(-_ancho / 2f, -_alto, _ancho, _profundidad + _alto), new Color(Veneno, 0.25f), false, 2f);
	}
}
