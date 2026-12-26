using Godot;
using Metroidvania.Player;
using Metroidvania.Shared;

namespace Metroidvania.World;

// Caer de la vagoneta a la vía: está electrificada (2026-12-25, pedido del autor). El jugador queda
// clavado en el lugar, se sacude con sus propias poses de golpe y, a destellos, se le ve el esqueleto
// (cuadros de PixelLab hechos sobre esas mismas poses). Puro visual: congela al jugador y avisa al
// terminar; quien la pide decide qué pasa después.
public partial class ElectrocucionVia : Node2D
{
	private const string Carpeta = "res://assets/external/Chars/PixelLab/Electrocucion/";
	public const float Duracion = 0.95f;
	// El final: carbonizado y humeando, ya sin corriente.
	private const float Quemado = 0.24f;
	private const float CadaCuadro = 0.055f;
	private static readonly Color Rayo = new(0.45f, 0.85f, 1f);
	private static readonly (string anim, int cuadro)[] Poses = { ("hurt", 0), ("hurt", 1), ("air_hurt", 0), ("knockdown_start", 1) };
	// Los cuadros del esqueleto son el recorte de 64x64 desde (68, 34) del cuadro de 192x128.
	private static readonly Vector2 CentroRecorte = new(68f + 32f - 96f, 34f + 32f - 64f);

	private readonly Texture2D[] _cuerpo = new Texture2D[Poses.Length];
	private readonly Texture2D[] _huesos = new Texture2D[Poses.Length];
	private readonly Line2D[] _arcos = new Line2D[10];
	private Sprite2D _sprite;
	private Sprite2D _aura;
	private Material _paleta;
	private PointLight2D _luz;
	private CpuParticles2D _chispas;
	private Vector2 _base;
	private float _tiempo;
	private float _falta;
	private int _paso;
	private bool _quemado;
	private System.Action _alTerminar;

	// Null si el jugador no tiene el sprite esperado.
	public static ElectrocucionVia Crear(Metroidvania.Player.Player jugador, System.Action alTerminar)
	{
		if (jugador.GetNodeOrNull<Node2D>("Visual") is not { } visual || visual.GetNodeOrNull<AnimatedSprite2D>("CharacterSprite") is not { } sprite)
			return null;
		var e = new ElectrocucionVia { Name = "Electrocucion", ZIndex = 6, _alTerminar = alTerminar };
		for (int i = 0; i < Poses.Length; i++)
		{
			e._cuerpo[i] = sprite.SpriteFrames.GetFrameTexture(Poses[i].anim, Poses[i].cuadro);
			e._huesos[i] = GD.Load<Texture2D>($"{Carpeta}huesos_{i}.png");
		}
		e._paleta = sprite.Material;
		jugador.GetParent().AddChild(e);
		e.GlobalPosition = jugador.GlobalPosition;
		// Mismo lugar, escala y lado que el sprite del jugador.
		e._sprite.Scale = sprite.Scale * visual.Scale;
		e._aura.Scale = e._sprite.Scale * 1.08f;
		e._base = sprite.Position * visual.Scale;
		visual.Visible = false;
		jugador.ShakeCamera(7f, Duracion);
		jugador.Velocity = Vector2.Zero;
		if (jugador.GetNodeOrNull<Stats>("Stats") is { } stats)
			stats.GodMode = true; // la sala se recarga enseguida: nada más lo puede matar en el medio
		jugador.SetPhysicsProcess(false);
		jugador.SetProcessInput(false);
		Sfx.PlayAt(e, "Trampas/Electricidad", "Descarga", 1600f);
		return e;
	}

	public override void _Ready()
	{
		_aura = new Sprite2D { Material = NeonSilhouette.CreateMaterial(Rayo, 1.5f), Modulate = new Color(1f, 1f, 1f, 0.5f) };
		AddChild(_aura);
		for (int i = 0; i < _arcos.Length; i++)
			AddChild(_arcos[i] = TrapKit.Line(System.Array.Empty<Vector2>(), i % 2 == 0 ? 4.5f : 1.3f, i % 2 == 0 ? Rayo with { A = 0.3f } : new Color(0.9f, 1f, 1f)));
		// Delante de los rayos: si no, tapaban el esqueleto.
		_sprite = new Sprite2D();
		AddChild(_sprite);
		AddChild(_luz = TrapKit.Light(Rayo, 2f, 3f));
		var rampa = new Gradient();
		rampa.SetColor(0, new Color(1f, 1f, 0.85f));
		rampa.SetColor(1, Rayo with { A = 0f });
		AddChild(_chispas = new CpuParticles2D
		{
			Position = new Vector2(0f, 30f), Amount = 40, Lifetime = 0.45f, Texture = TrapKit.Dot(), Material = TrapKit.Additive(),
			Direction = Vector2.Up, Spread = 75f, Gravity = new Vector2(0f, 900f), InitialVelocityMin = 120f, InitialVelocityMax = 380f,
			ScaleAmountMin = 0.03f, ScaleAmountMax = 0.09f, ColorRamp = rampa,
		});
	}

	public override void _Process(double delta)
	{
		float dt = (float)(delta / Mathf.Max(Engine.TimeScale, 0.05)); // dura lo mismo en cámara lenta
		_tiempo += dt;
		if (_tiempo >= Duracion)
		{
			SetProcess(false);
			_alTerminar?.Invoke();
			return;
		}
		if (_tiempo > Duracion - Quemado)
		{
			if (!_quemado)
				Quemar();
			return;
		}
		_falta -= dt;
		if (_falta > 0f)
			return;
		_falta = CadaCuadro * (float)GD.RandRange(0.8, 1.3);
		_paso++;
		// Un cuadro de cuerpo, uno de huesos; la pose cambia cada dos.
		bool huesos = _paso % 2 == 0;
		int pose = _paso / 2 % Poses.Length;
		_sprite.Texture = huesos ? _huesos[pose] : _cuerpo[pose];
		_sprite.Offset = huesos ? CentroRecorte : Vector2.Zero;
		_sprite.Material = huesos ? new CanvasItemMaterial { LightMode = CanvasItemMaterial.LightModeEnum.Unshaded } : _paleta;
		_aura.Texture = _cuerpo[pose];
		_aura.Visible = !huesos;
		// Rígido y despegado del piso, a los tirones.
		Vector2 sacudida = new((float)GD.RandRange(-3.0, 3.0), (float)GD.RandRange(-5.0, -1.0));
		_sprite.Position = _aura.Position = _base + sacudida.Round();
		_luz.Energy = (float)GD.RandRange(1.2, 2.8);
		Arcos();
	}

	// Cinco rayos (halo + centro): tres suben de la vía al cuerpo y dos se escapan por el riel.
	private void Arcos()
	{
		for (int r = 0; r < _arcos.Length / 2; r++)
		{
			bool riel = r >= 3;
			float lado = r % 2 == 0 ? 1f : -1f;
			Vector2 a = riel ? new Vector2(lado * 10f, 32f) : new Vector2((float)GD.RandRange(-46.0, 46.0), 32f);
			Vector2 b = riel ? new Vector2(lado * (float)GD.RandRange(70.0, 170.0), 31f) : new Vector2((float)GD.RandRange(-12.0, 12.0), (float)GD.RandRange(-30.0, 12.0));
			const int tramos = 7;
			var p = new Vector2[tramos + 1];
			Vector2 normal = (b - a).Normalized().Orthogonal();
			float quiebre = riel ? 4f : 9f;
			for (int i = 0; i <= tramos; i++)
				p[i] = a.Lerp(b, i / (float)tramos) + (i is 0 or tramos ? Vector2.Zero : normal * (float)GD.RandRange(-quiebre, quiebre));
			_arcos[r * 2].Points = p;
			_arcos[r * 2 + 1].Points = p;
		}
	}

	private void Quemar()
	{
		_quemado = true;
		_chispas.Emitting = false;
		// Un borde tenue alrededor del cuerpo negro: en lo oscuro, solo no se veía.
		_aura.Visible = true;
		_aura.Texture = _cuerpo[3];
		_aura.Position = _base;
		_aura.Modulate = new Color(1f, 1f, 1f, 0.3f);
		foreach (Line2D l in _arcos)
			l.Visible = false;
		_luz.Energy = 0.25f;
		_sprite.Texture = _cuerpo[3];
		_sprite.Offset = Vector2.Zero;
		_sprite.Material = _paleta;
		_sprite.Modulate = new Color(0.12f, 0.11f, 0.13f);
		_sprite.Position = _base;
		var rampa = new Gradient();
		rampa.SetColor(0, new Color(0.35f, 0.35f, 0.38f, 0.55f));
		rampa.SetColor(1, new Color(0.2f, 0.2f, 0.22f, 0f));
		AddChild(new CpuParticles2D
		{
			Amount = 18, Lifetime = 0.6f, Texture = TrapKit.Dot(), EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle, EmissionRectExtents = new Vector2(9f, 22f),
			Direction = Vector2.Up, Spread = 20f, Gravity = new Vector2(0f, -60f), InitialVelocityMin = 25f, InitialVelocityMax = 70f,
			ScaleAmountMin = 0.15f, ScaleAmountMax = 0.4f, ColorRamp = rampa, Preprocess = 0.15f,
		});
	}
}
