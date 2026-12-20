using Godot;
using Metroidvania.Shared;

namespace Metroidvania.World;

// La serpiente gigante de la carrera de vagoneta (2026-12-18; arte PixelLab 2026-12-19: cabeza y cuello
// de 256 px, animaciones "persigue" en loop y "muerde": cuadros 0-4 abren la boca de aviso, 5-8 cierran).
// En el tercer escalón salta del veneno detrás de la vagoneta y la persigue: se acerca sola, cada vez
// más rápido, y cada golpe en la cabeza la hace retroceder. Si alcanza al jugador se lo come (muerte).
// Al llegar a RetirarEnX se hunde y desaparece. No se puede matar.
// Distancia = de la cabeza (su centro) al jugador, medida hacia atrás.
public partial class SerpienteCarrera : CharacterBody2D
{
	[Export] public NodePath Vagoneta;
	// Sale cuando la vagoneta pasa esta x, y se hunde cuando el jugador pasa RetirarEnX.
	[Export] public float ActivarEnX;
	[Export] public float RetirarEnX = float.MaxValue;
	[Export] public float DistanciaInicial = 620f;
	[Export] public float DistanciaMaxima = 680f;
	// px/s que se acerca al empezar y al final de la persecución (sube con el tiempo).
	[Export] public float Acercamiento = 60f;
	[Export] public float AcercamientoFinal = 110f;
	[Export] public float SegundosHastaFinal = 50f;
	[Export] public float Empuje = 190f;
	// A esta distancia la boca alcanza al jugador.
	[Export] public float DistanciaMordida = 78f;
	// Por debajo de esta distancia abre la boca (aviso).
	[Export] public float DistanciaAviso = 210f;
	// Cuánto más abajo que la vía está el veneno (de ahí sale y ahí se hunde).
	[Export] public float ProfundidadVeneno = 192f;
	// Arte: escala del sprite y el punto del cuadro (256x256) que cae en el centro de la cabeza.
	[Export] public float EscalaArte = 1.5f;
	[Export] public Vector2 CentroCabeza = new(180f, 72f);
	[Export] public float CuadrosPorSegundo = 9f;

	private const string Carpeta = "res://assets/external/Chars/PixelLab/SerpienteCarrera/";
	private Texture2D[] _persigue;
	private Texture2D[] _muerde;
	private Sprite2D _sprite;
	private float _reloj;
	private float _destello;
	// Sonido (2026-12-19): rugidos y quejidos de la araña gigante, chapuzones de Footsteps/Water y la
	// mordida de Combat. Pocos y con pausa, para que no se vuelva ruido.
	private float _proximoRugido = 4f;
	private float _pausaQuejido;
	private bool _avisoSonado;

	// Aura como la del Capataz (2026-12-19, pedido del autor): copias neón del mismo cuadro, un poco
	// más grandes y respirando, y todo tiembla unos px: el temblor y el brillo tapan lo "liso" del arte IA.
	[Export] public Color AuraColor = new(0.45f, 1f, 0.25f, 1f);
	[Export] public float AuraIntensidad = 1.6f;
	[Export] public float Temblor = 1.6f;
	private static readonly float[] AuraCrece = { 0.025f, 0.05f, 0.08f };
	private static readonly float[] AuraAlfa = { 0.32f, 0.17f, 0.08f };
	private Sprite2D[] _aura;
	private PointLight2D _luzAura;

	private enum Estado { Dormida, Saliendo, Persiguiendo, Comiendo, Hundiendose, Ida }

	private Estado _estado = Estado.Dormida;
	private MineCart _vagoneta;
	private Node2D _jugador;
	private Stats _stats;
	private CollisionShape2D _forma;
	private float _distancia;
	private float _tiempo;
	private float _timer;
	private float _sacudon;
	private float _altura;   // 0 = en el veneno, 1 = a la altura del jugador


	public override void _Ready()
	{
		_vagoneta = GetNodeOrNull<MineCart>(Vagoneta);
		_stats = GetNode<Stats>("Stats");
		_stats.MinHealth = 1;
		_stats.HitTaken += _ => Golpeada();
		_forma = GetNode<CollisionShape2D>("CollisionShape2D");
		_forma.SetDeferred(CollisionShape2D.PropertyName.Disabled, true);
		Visible = false;
		_persigue = Cuadros("persigue_", 8);
		_muerde = Cuadros("muerde_", 9);
		// Recortado por abajo en la línea del veneno (RegionRect), así sale y se hunde de verdad.
		_sprite = new Sprite2D
		{
			Name = "Sprite",
			Centered = false,
			Scale = new Vector2(EscalaArte, EscalaArte),
			Position = -CentroCabeza * EscalaArte,
			RegionEnabled = true,
			Texture = _persigue[0],
		};
		_aura = new Sprite2D[AuraCrece.Length];
		for (int l = 0; l < _aura.Length; l++)
		{
			_aura[l] = new Sprite2D
			{
				Name = $"Aura{l}", Centered = false, RegionEnabled = true,
				Material = Metroidvania.Player.NeonSilhouette.CreateMaterial(AuraColor, AuraIntensidad),
			};
			AddChild(_aura[l]);
		}
		AddChild(_sprite); // encima de las auras
		_luzAura = new PointLight2D
		{
			Name = "LuzAura", Texture = GD.Load<Texture2D>("res://resources/particles/SoftDotGradient.tres"),
			TextureScale = 6f, Color = AuraColor, Energy = 0.9f,
		};
		AddChild(_luzAura);
	}

	private static Texture2D[] Cuadros(string prefijo, int n)
	{
		var t = new Texture2D[n];
		for (int i = 0; i < n; i++)
			t[i] = GD.Load<Texture2D>(Carpeta + prefijo + i + ".png");
		return t;
	}

	public override void _PhysicsProcess(double delta)
	{
		float dt = (float)delta;
		_jugador ??= GetTree().GetFirstNodeInGroup("player") as Node2D;
		if (_jugador == null || _vagoneta == null)
			return;
		_sacudon = Mathf.MoveToward(_sacudon, 0f, dt * 30f);
		_pausaQuejido = Mathf.Max(0f, _pausaQuejido - dt);

		switch (_estado)
		{
			case Estado.Dormida:
				if (_vagoneta.IsRolling && _vagoneta.GlobalPosition.X >= ActivarEnX && _jugador.GlobalPosition.X < RetirarEnX)
				{
					_estado = Estado.Saliendo;
					_timer = 1.1f;
					_distancia = DistanciaInicial;
					_tiempo = 0f;
					Visible = true;
					Sfx.PlayAt(this, "Footsteps/Water", "Water Jump", 1600f);
					Sfx.PlayAt(this, "Bosses/AranaGigante", "Rugido", 1800f);
				}
				return;
			case Estado.Saliendo:
				_timer -= dt;
				_altura = Mathf.SmoothStep(0f, 1f, 1f - _timer / 1.1f);
				if (_timer <= 0f)
				{
					_estado = Estado.Persiguiendo;
					_altura = 1f;
					_forma.SetDeferred(CollisionShape2D.PropertyName.Disabled, false);
				}
				break;
			case Estado.Persiguiendo:
				_tiempo += dt;
				_proximoRugido -= dt;
				if (_proximoRugido <= 0f)
				{
					Sfx.PlayAt(this, "Bosses/AranaGigante", "Rugido", 1600f, -5f);
					_proximoRugido = (float)GD.RandRange(7.0, 11.0);
				}
				// Abre la boca (aviso): suena una vez cada vez que se acerca de nuevo.
				if (_distancia < DistanciaAviso && !_avisoSonado)
				{
					Sfx.PlayAt(this, "Bosses/AranaGigante", "Carga", 1400f);
					_avisoSonado = true;
				}
				else if (_distancia > DistanciaAviso + 60f)
					_avisoSonado = false;
				float vel = Mathf.Lerp(Acercamiento, AcercamientoFinal, Mathf.Clamp(_tiempo / SegundosHastaFinal, 0f, 1f));
				_distancia -= vel * dt;
				if (_jugador.GlobalPosition.X >= RetirarEnX)
				{
					_estado = Estado.Hundiendose;
					_timer = 1.2f;
					Sfx.PlayAt(this, "Footsteps/Water", "Water Land", 1600f);
					_forma.SetDeferred(CollisionShape2D.PropertyName.Disabled, true);
				}
				else if (_distancia <= DistanciaMordida)
					Comer();
				break;
			case Estado.Comiendo:
				_distancia = Mathf.MoveToward(_distancia, 0f, 600f * dt);
				break;
			case Estado.Hundiendose:
				_timer -= dt;
				_distancia += 250f * dt;
				_altura = Mathf.Clamp(_timer / 1.2f, 0f, 1f);
				if (_timer <= 0f)
				{
					_estado = Estado.Ida;
					Visible = false;
				}
				break;
			case Estado.Ida:
				return;
		}

		float alturaJugador = _vagoneta.AlturaCubierta - 40f;
		float alturaVeneno = _vagoneta.GlobalPosition.Y + ProfundidadVeneno;
		GlobalPosition = new Vector2(_jugador.GlobalPosition.X - _distancia, Mathf.Lerp(alturaVeneno, alturaJugador, _altura))
			+ new Vector2((float)GD.RandRange(-_sacudon, _sacudon), 0f);
		ActualizarSprite(dt, alturaVeneno);
	}

	private void ActualizarSprite(float dt, float alturaVeneno)
	{
		_reloj += dt;
		_destello = Mathf.Max(0f, _destello - dt);
		Texture2D cuadro;
		if (_estado == Estado.Comiendo)
			cuadro = _muerde[Mathf.Min(_muerde.Length - 1, 5 + (int)(_reloj * 14f))];
		else
		{
			// Cerca del jugador abre la boca de a poco (cuadros 0-4 de "muerde"): es el aviso.
			float abierta = _estado == Estado.Persiguiendo
				? Mathf.Clamp((DistanciaAviso - _distancia) / (DistanciaAviso - DistanciaMordida), 0f, 1f) : 0f;
			cuadro = abierta > 0.05f
				? _muerde[Mathf.Clamp(Mathf.RoundToInt(abierta * 4f), 0, 4)]
				: _persigue[(int)(_reloj * CuadrosPorSegundo) % _persigue.Length];
		}
		_sprite.Texture = cuadro;
		// Temblor: unos px al azar cada cuadro (más fuerte recién golpeada).
		float t = Temblor + _sacudon * 0.3f;
		Vector2 tiembla = new((float)GD.RandRange(-t, t), (float)GD.RandRange(-t, t));
		_sprite.Position = -CentroCabeza * EscalaArte + tiembla.Round();
		// Lo que queda por debajo del veneno no se dibuja.
		float arriba = GlobalPosition.Y + _sprite.Position.Y;
		float visible = Mathf.Clamp((alturaVeneno - arriba) / EscalaArte, 0f, 256f);
		_sprite.RegionRect = new Rect2(0f, 0f, 256f, visible);
		_sprite.Modulate = _destello > 0f ? new Color(2.2f, 2.2f, 2.2f) : Colors.White;

		float respira = 1f + 0.35f * Mathf.Sin(_reloj * 6f) + 0.12f * Mathf.Sin(_reloj * 19f);
		for (int l = 0; l < _aura.Length; l++)
		{
			float k = 1f + AuraCrece[l] * respira;
			float e = EscalaArte * k;
			_aura[l].Texture = cuadro;
			_aura[l].Scale = new Vector2(e, e);
			// Crece desde el centro de la cabeza, y cada capa tiembla por su cuenta.
			_aura[l].Position = -CentroCabeza * e + new Vector2((float)GD.RandRange(-2.5, 2.5), (float)GD.RandRange(-2.5, 2.5));
			float visibleAura = Mathf.Clamp((alturaVeneno - (GlobalPosition.Y + _aura[l].Position.Y)) / e, 0f, 256f);
			_aura[l].RegionRect = new Rect2(0f, 0f, 256f, visibleAura);
			_aura[l].Modulate = new Color(1f, 1f, 1f, Mathf.Min(1f, AuraAlfa[l] * (0.8f + 0.2f * respira)));
		}
		_luzAura.Energy = 0.7f + 0.25f * respira;
	}

	private void Golpeada()
	{
		if (_estado != Estado.Persiguiendo)
			return;
		_distancia = Mathf.Min(DistanciaMaxima, _distancia + Empuje);
		_sacudon = 8f;
		_destello = 0.12f;
		if (_pausaQuejido <= 0f)
		{
			Sfx.PlayAt(this, "Bosses/AranaGigante", "Quejido", 1400f, -3f);
			_pausaQuejido = 1.4f;
		}
	}

	private void Comer()
	{
		_estado = Estado.Comiendo;
		_reloj = 0f;
		Sfx.PlayAt(this, "Combat/Mordida", "Mordida", 1400f);
		_jugador.GetNodeOrNull<Stats>("Stats")?.Kill();
	}
}
