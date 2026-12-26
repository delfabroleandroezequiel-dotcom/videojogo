using Godot;
using Metroidvania.Save;
using Metroidvania.Shared;

namespace Metroidvania.World;

// La serpiente gigante de la carrera de vagoneta (2026-12-18; arte PixelLab 2026-12-19: cabeza y cuello
// de 256 px, animaciones "persigue" en loop y "muerde": cuadros 0-4 abren la boca de aviso, 5-8 cierran).
// En el segundo escalón (2026-12-24) hierve el veneno, el juego entra en cámara lenta y ella revienta
// desde abajo tirando escombros y ácido (al reintentar, lo mismo pero rápido). Después persigue: se acerca sola, cada vez
// más rápido, y cada golpe en la cabeza la hace retroceder. Si alcanza al jugador se lo come (muerte).
// En el tercer escalón (EscupirDesdeX) además escupe veneno, de a uno y después en ráfagas, que se
// devuelve con parry. Desde DueloDesdeX (2026-12-25) ya no hay obstáculos: alterna ráfagas largas con la
// zambullida: se hunde, el hervor corre por debajo hasta vos y sale a morder. Con parry a la mordida
// sale despedida en cámara lenta; sin parry duele, pero no mata.
// Al llegar a RetirarEnX se hunde y desaparece. No se puede matar.
// Distancia = de la cabeza (su centro) al jugador, medida hacia atrás.
public partial class SerpienteCarrera : CharacterBody2D
{
	[Export] public NodePath Vagoneta;
	// Sale cuando la vagoneta pasa esta x, y se hunde cuando el jugador pasa RetirarEnX.
	[Export] public float ActivarEnX;
	[Export] public float RetirarEnX = float.MaxValue;
	// Sin configurar (0) no sale nunca: antes, con los valores perdidos en el mapa, salía en el escalón 1.
	[Export] public float DistanciaInicial = 430f;
	[Export] public float DistanciaMaxima = 560f;
	// px/s que se acerca al empezar y al final de la persecución (sube con el tiempo).
	[Export] public float Acercamiento = 50f;
	[Export] public float AcercamientoFinal = 80f;
	[Export] public float SegundosHastaFinal = 90f;
	[Export] public float Empuje = 260f;
	// Con la boca abierta (DistanciaAviso) se acerca más despacio: es la ventana para pegarle. El hocico
	// también cuenta como cabeza (CollisionShape2D), así que la espada llega apenas abre la boca.
	// Antes quedaba ~0.5 s y no había forma de zafar (2026-12-23, autor).
	[Export] public float FrenoBocaAbierta = 0.7f;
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
	[ExportGroup("Entrada")]
	// Dónde revienta (px detrás del jugador; la pantalla llega a unos 490) y cuánto hierve antes.
	[Export] public float DistanciaEntrada = 270f;
	[Export] public float SegundosHervor = 1.1f;
	[Export] public float EscalaLenta = 0.22f;
	[Export] public float SegundosLenta = 2.6f; // reales
	[ExportGroup("Escupitajo")]
	[Export] public float EscupirDesdeX;
	[Export] public float EscupirCadaMin = 4f;
	[Export] public float EscupirCadaMax = 6.5f;
	[Export] public float EscupirAviso = 0.75f;
	[Export] public float EscupirVuelo = 0.8f;
	[Export] public int EscupirDanio = 15;
	// Devuelto con parry la aleja más que un espadazo.
	[Export] public float EmpujeParry = 340f;
	[ExportGroup("Rafagas")]
	// Entre una bola y la siguiente: más que el freno del parry, menos que la recuperación por errarlo.
	[Export] public float RafagaCada = 0.5f;
	// Dentro de una ráfaga cada bola devuelta empuja menos que una suelta (se suman).
	[Export] public float EmpujeRafaga = 130f;
	[ExportGroup("Duelo final")]
	[Export] public float DueloDesdeX;
	[Export] public float DueloPausa = 0.9f;
	[Export] public float ZambullidaHundirse = 0.55f;
	// Lo que tarda el hervor en llegar abajo tuyo (la primera vez, un poco más: hay que aprenderlo).
	[Export] public float ZambullidaAcecho = 1.3f;
	[Export] public float ZambullidaAcechoPrimera = 1.8f;
	// Desde que asoma con la boca abierta hasta que cierra: la ventana para el parry.
	[Export] public float ZambullidaMordida = 0.5f;
	[Export] public int ZambullidaDanio = 30;
	[ExportGroup("")]
	// Lo que grita el prota la primera vez que la ve salir (no se repite al reaparecer), con el rugido ya sonando.
	[Export] public string FraseAlVerla = "PENSAR_SERPIENTE_DIOS";
	[Export] public float FraseDemora = 0.5f;

	// Tema de la persecución (2026-12-25): entra con la erupción y se apaga cuando se retira o te come.
	[Export(PropertyHint.File, "*.ogg,*.mp3")] public string Musica = "res://assets/audio/Musica/Carrera/Persecucion.ogg";
	[Export] public float MusicaDb = -7f;
	private MusicCrossfader _musica;

	private const string Carpeta = "res://assets/external/Chars/PixelLab/SerpienteCarrera/Silueta/";
	private Texture2D[] _persigue;
	private Texture2D[] _muerde;
	// Silueta (2026-12-23, elegida por el autor; tools/arte/silueta_serpiente.py): el cuerpo casi negro y,
	// encima, ojo/dientes/baba/filo en una capa sin sombra que se ve igual en lo oscuro.
	private Texture2D[] _persigueBrillo;
	private Texture2D[] _muerdeBrillo;
	private Sprite2D _brillo;
	private Sprite2D _sprite;
	private float _reloj;
	private float _destello;
	// Rugido continuo (2026-12-24): dos reproductores hijos que se van pisando, así no hay silencio entre
	// un rugido y otro, y viajan con ella (un sonido suelto en el mundo se queda atrás a 560 px/s).
	private readonly AudioStreamPlayer2D[] _voces = new AudioStreamPlayer2D[2];
	private int _voz;
	private float _faltaRugido;
	private float _volumenRugido;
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

	private enum Estado { Dormida, Hirviendo, Reventando, Saliendo, Persiguiendo, Comiendo, Hundiendose, Ida, Zambullendose, Acechando, Emergiendo, Rechazada, Volviendo }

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
	private bool _completa;  // la entrada con cámara lenta (solo la primera vez)
	private bool _lenta;     // el TimeScale es nuestro
	private bool _rompioVia; // ya estalló el puente (segunda explosión, a la altura de la vía)
	private float _rodando;
	private CpuParticles2D _hervor;
	private float _proximoEscupitajo = 2.5f;
	private float _cargando; // > 0: boca abierta, por escupir
	private int _porEscupir;   // bolas que faltan de la ráfaga en curso
	private bool _enRafaga;    // la tirada actual es de más de una
	private int _tiradas;      // cuántas tiradas van (las ráfagas crecen)
	private int _ataquesDuelo;
	private float _pausaDuelo = 0.6f;
	private bool _yaZambullo;
	private float _duracion;   // del estado actual, para los pasos de la zambullida
	private float _desde;      // distancia al empezar el paso
	private float _rastro;
	private Node2D _bolaBoca; // varios grumos que tiemblan, no un círculo


	public override void _Ready()
	{
		_vagoneta = GetNodeOrNull<MineCart>(Vagoneta);
		_stats = GetNode<Stats>("Stats");
		_stats.MinHealth = 1;
		_stats.HitTaken += _ => Golpeada(Empuje);
		_forma = GetNode<CollisionShape2D>("CollisionShape2D");
		_forma.SetDeferred(CollisionShape2D.PropertyName.Disabled, true);
		Visible = false;
		_persigue = Cuadros("persigue_", 8);
		_muerde = Cuadros("muerde_", 9);
		_persigueBrillo = Cuadros("persigue_", 8, "_brillo");
		_muerdeBrillo = Cuadros("muerde_", 9, "_brillo");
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
		_brillo = new Sprite2D
		{
			Name = "Brillo", Centered = false, Scale = _sprite.Scale, RegionEnabled = true,
			Material = new CanvasItemMaterial { LightMode = CanvasItemMaterial.LightModeEnum.Unshaded },
		};
		AddChild(_brillo);
		_luzAura = new PointLight2D
		{
			Name = "LuzAura", Texture = GD.Load<Texture2D>("res://resources/particles/SoftDotGradient.tres"),
			TextureScale = 6f, Color = AuraColor, Energy = 0.9f,
		};
		AddChild(_luzAura);
		_bolaBoca = new Node2D { Name = "BolaBoca", Position = Boca, Visible = false };
		for (int i = 0; i < 6; i++)
			_bolaBoca.AddChild(new Sprite2D
			{
				Texture = ErupcionSerpiente.Punto, Material = ErupcionSerpiente.Aditivo,
				Modulate = i == 5 ? new Color(0.9f, 1f, 0.6f, 0.8f) : new Color(0.3f, 0.75f, 0.15f, 0.7f),
			});
		AddChild(_bolaBoca);
		for (int i = 0; i < _voces.Length; i++)
			AddChild(_voces[i] = new AudioStreamPlayer2D { Name = $"Rugido{i}", MaxDistance = 2200f, Attenuation = 0.8f, PanningStrength = 0.6f });
	}

	public override void _ExitTree()
	{
		if (_lenta)
			Engine.TimeScale = 1.0;
	}

	// El hocico, desde el centro de la cabeza.
	private static readonly Vector2 Boca = new(70f, 22f);

	// Hundida no ruge: el silencio también avisa.
	private bool EnCarrera => _estado is Estado.Reventando or Estado.Saliendo or Estado.Persiguiendo or Estado.Emergiendo or Estado.Rechazada or Estado.Volviendo;

	private void Rugir(float dt)
	{
		if (!EnCarrera)
		{
			foreach (var v in _voces)
				if (v.Playing)
				{
					v.VolumeDb -= 40f * dt;
					if (v.VolumeDb < -45f)
						v.Stop();
				}
			return;
		}
		// Más fuerte cuanto más cerca está.
		_volumenRugido = _estado == Estado.Persiguiendo ? Mathf.Lerp(3f, -7f, Mathf.Clamp(_distancia / DistanciaMaxima, 0f, 1f)) : 4f;
		foreach (var v in _voces)
			v.VolumeDb = Mathf.MoveToward(v.VolumeDb, _volumenRugido, 12f * dt);
		_faltaRugido -= dt;
		if (_faltaRugido > 0f)
			return;
		AudioStream s = GD.Randf() < 0.6f ? Sfx.Load("Bosses/AranaGigante", "Rugido") : Sfx.Load("Voice/JefeLoboFuego", "Rugido");
		if (s is null)
			return;
		AudioStreamPlayer2D voz = _voces[_voz];
		_voz = 1 - _voz;
		voz.Stream = s;
		voz.PitchScale = (float)GD.RandRange(0.58, 0.74); // grave: es enorme
		voz.VolumeDb = _volumenRugido;
		voz.Play();
		_faltaRugido = Mathf.Max(0.4f, (float)s.GetLength() / voz.PitchScale * 0.72f);
	}

	private static Texture2D[] Cuadros(string prefijo, int n, string sufijo = "")
	{
		var t = new Texture2D[n];
		for (int i = 0; i < n; i++)
			t[i] = GD.Load<Texture2D>(Carpeta + prefijo + i + sufijo + ".png");
		return t;
	}

	public override void _PhysicsProcess(double delta)
	{
		float dt = (float)delta;
		_jugador ??= GetTree().GetFirstNodeInGroup("player") as Node2D;
		if (_jugador == null || _vagoneta == null)
			return;
		float real = _lenta ? dt / EscalaLenta : dt;
		_sacudon = Mathf.MoveToward(_sacudon, 0f, dt * 30f);
		Rugir(real);

		switch (_estado)
		{
			case Estado.Dormida:
				if (ActivarEnX <= 0f || !_vagoneta.IsRolling)
					return;
				// Un momento andando antes de salir: al reaparecer en el escalón 3 ya pasó la bajada.
				_rodando += dt;
				if (_rodando < 1.5f || _vagoneta.GlobalPosition.X < ActivarEnX || _jugador.GlobalPosition.X >= RetirarEnX)
					return;
				_completa = !SaveManager.Instance.CarreraSerpienteVista;
				_estado = Estado.Hirviendo;
				_timer = _completa ? SegundosHervor : SegundosHervor * 0.5f;
				_distancia = DistanciaEntrada;
				_hervor = ErupcionSerpiente.Hervor(GetParent());
				Sfx.PlayAt(_jugador, "Magic", "Rock Wall", 1800f);
				// Desde el hervor la música de la mina se calla, así el tema entra de golpe al reventar.
				_musica = new MusicCrossfader { Name = "MusicaPersecucion", VolumeDb = MusicaDb };
				AddChild(_musica);
				_musica.AddToGroup(MusicCrossfader.FightMusicGroup);
				(_jugador as Metroidvania.Player.Player)?.ShakeCamera(3f, _timer);
				return;
			case Estado.Hirviendo:
				// El veneno hierve cada vez más debajo de donde va a salir.
				_timer -= dt;
				_hervor.GlobalPosition = PuntoVeneno();
				if (_timer > 0f)
					return;
				Reventar();
				break;
			case Estado.Reventando:
				_timer -= real;
				// Otro freno del juego (pegar, recibir un golpe) devuelve el tiempo a 1: se vuelve a pedir.
				if (Engine.TimeScale > EscalaLenta)
					Engine.TimeScale = EscalaLenta;
				float pasado = SegundosLenta - _timer;
				_altura = Mathf.Ease(Mathf.Clamp(pasado / (SegundosLenta * 0.55f), 0f, 1f), 0.35f) * 1.12f;
				if (!_rompioVia && _altura > 0.35f)
				{
					// La cabeza atraviesa el puente: acá es donde los pedazos llenan la pantalla.
					_rompioVia = true;
					ErupcionSerpiente.Estallar(GetParent(), PuntoVeneno() - new Vector2(0f, ProfundidadVeneno), _vagoneta.RailVelocity.X, 0.9f);
					Sfx.PlayAt(_jugador, "Magic", "Rock Meteor Throw", 1800f);
					(_jugador as Metroidvania.Player.Player)?.ShakeCamera(10f, 0.35f);
				}
				if (_timer <= 0f)
				{
					_lenta = false;
					Engine.TimeScale = 1.0;
					Salir();
				}
				break;
			case Estado.Saliendo:
				_timer -= dt;
				if (1.1f - _timer >= FraseDemora && FraseAlVerla != "" && _completa)
				{
					_completa = false;
					(_jugador as Metroidvania.Player.Player)?.SayThought(new[] { FraseAlVerla }, ignoreCooldown: true);
				}
				_altura = Mathf.MoveToward(_altura, 1f, dt * 3f);
				_distancia = Mathf.MoveToward(_distancia, DistanciaInicial, (DistanciaInicial - DistanciaEntrada) / 1.1f * dt);
				if (_timer <= 0f)
				{
					_estado = Estado.Persiguiendo;
					_altura = 1f;
					_forma.SetDeferred(CollisionShape2D.PropertyName.Disabled, false);
				}
				break;
			case Estado.Persiguiendo:
				_tiempo += dt;
				if (EnDuelo && Duelo(dt))
					break; // se zambulló
				Escupir(dt);
				// Abre la boca (aviso): ruge una vez cada vez que se acerca de nuevo.
				if (_distancia < DistanciaAviso && !_avisoSonado)
				{
					_faltaRugido = 0f; // ruge encima, sin esperar turno
					_avisoSonado = true;
				}
				else if (_distancia > DistanciaAviso + 60f)
					_avisoSonado = false;
				float vel = Mathf.Lerp(Acercamiento, AcercamientoFinal, Mathf.Clamp(_tiempo / SegundosHastaFinal, 0f, 1f));
				if (_distancia < DistanciaAviso)
					vel *= FrenoBocaAbierta;
				if (EnDuelo && _distancia > 400f)
					vel = Mathf.Max(vel, 170f); // en el duelo vuelve enseguida a la pantalla
				if (_cargando > 0f || _porEscupir > 0 || !_jugador.IsPhysicsProcessing()) // electrocutado: ya perdió, no lo come además
					vel = 0f; // mientras escupe no se acerca
				_distancia -= vel * dt;
				if (_jugador.GlobalPosition.X >= RetirarEnX)
				{
					_estado = Estado.Hundiendose;
					_musica?.Stop(3.5f);
					_timer = 1.2f;
					Sfx.PlayAt(this, "Footsteps/Water", "Water Land", 1600f);
					_forma.SetDeferred(CollisionShape2D.PropertyName.Disabled, true);
				}
				else if (_distancia <= DistanciaMordida)
					Comer();
				break;
			case Estado.Zambullendose:
				_timer -= dt;
				_altura = Mathf.Lerp(1f, AlturaHundida, Mathf.Ease(1f - Mathf.Max(0f, _timer) / _duracion, 1.8f));
				if (_timer <= 0f)
				{
					Pasar(Estado.Acechando, _yaZambullo ? ZambullidaAcecho : ZambullidaAcechoPrimera);
					_yaZambullo = true;
					_rastro = 0f;
					_hervor = ErupcionSerpiente.Hervor(GetParent());
					Sfx.PlayAt(_jugador, "Bosses/AranaGigante", "Burbujeo", 1800f, 4f);
				}
				break;
			case Estado.Acechando:
				_timer -= dt;
				// Arranca despacio y se apura al final.
				_distancia = Mathf.Lerp(_desde, DistanciaAsoma, Mathf.Ease(1f - Mathf.Max(0f, _timer) / _duracion, 1.6f));
				_hervor.GlobalPosition = PuntoVeneno();
				_rastro -= dt;
				if (_rastro <= 0f)
				{
					// El puente salta y chorrea por donde pasa: se ve venir sin mirar el fondo.
					_rastro = 0.11f;
					ErupcionSerpiente.Salpicar(GetParent(), PuntoVeneno() - new Vector2(0f, ProfundidadVeneno - 12f), _vagoneta.RailVelocity.X, 35f);
					Temblar(1.5f + 3f * (1f - _timer / _duracion), 0.14f);
				}
				if (_timer <= 0f)
				{
					ApagarHervor();
					ErupcionSerpiente.Estallar(GetParent(), PuntoVeneno() - new Vector2(0f, ProfundidadVeneno), _vagoneta.RailVelocity.X, 0.6f);
					Sfx.PlayAt(_jugador, "Footsteps/Water", "Water Jump", 1800f, 3f);
					_faltaRugido = 0f;
					Pasar(Estado.Emergiendo, ZambullidaMordida);
				}
				break;
			case Estado.Emergiendo:
				_timer -= dt;
				float sale = 1f - Mathf.Max(0f, _timer) / _duracion;
				// Asoma de un salto, queda un instante con la boca abierta y se tira.
				_altura = Mathf.Lerp(AlturaHundida, 1f, Mathf.Ease(Mathf.Clamp(sale / 0.45f, 0f, 1f), 0.4f));
				_distancia = Mathf.Lerp(DistanciaAsoma, DistanciaMordida, Mathf.Ease(Mathf.Clamp((sale - 0.55f) / 0.45f, 0f, 1f), 2.4f));
				if (_timer <= 0f)
					Morder();
				break;
			case Estado.Rechazada:
				_timer -= real;
				if (_lenta && Engine.TimeScale > EscalaLenta)
					Engine.TimeScale = EscalaLenta;
				_distancia = Mathf.Lerp(_desde, DistanciaMaxima, Mathf.Ease(1f - Mathf.Max(0f, _timer) / _duracion, 0.45f));
				if (_lenta && _timer < _duracion * 0.35f)
				{
					_lenta = false;
					Engine.TimeScale = 1.0;
				}
				if (_timer <= 0f)
					Perseguir();
				break;
			case Estado.Volviendo:
				_timer -= dt;
				_distancia = Mathf.Lerp(_desde, 330f, Mathf.Ease(1f - Mathf.Max(0f, _timer) / _duracion, 0.6f));
				if (_timer <= 0f)
					Perseguir();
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

		// Sigue la vía por donde está ella, no por donde va la vagoneta: así baja el escalón detrás tuyo.
		float via = _vagoneta.AlturaViaEn(_jugador.GlobalPosition.X - _distancia);
		float alturaJugador = via - _vagoneta.DeckHeight - 40f;
		float alturaVeneno = via + ProfundidadVeneno;
		GlobalPosition = new Vector2(_jugador.GlobalPosition.X - _distancia, Mathf.Lerp(alturaVeneno, alturaJugador, _altura))
			+ new Vector2((float)GD.RandRange(-_sacudon, _sacudon), 0f);
		ActualizarSprite(dt, alturaVeneno);
	}

	private Vector2 PuntoVeneno()
	{
		float x = _jugador.GlobalPosition.X - _distancia;
		return new Vector2(x, _vagoneta.AlturaViaEn(x) + ProfundidadVeneno);
	}

	private void Reventar()
	{
		ApagarHervor();
		Visible = true;
		_altura = 0f;
		_tiempo = 0f;
		ErupcionSerpiente.Estallar(GetParent(), PuntoVeneno() - new Vector2(0f, _completa ? 0f : ProfundidadVeneno), _vagoneta.RailVelocity.X, _completa ? 1f : 0.6f);
		Sfx.PlayAt(_jugador, "Footsteps/Water", "Water Jump", 1800f, 3f);
		Sfx.PlayAt(_jugador, "Magic", "Rock Meteor Swarm", 1800f);
		_faltaRugido = 0f;
		if (ResourceLoader.Exists(Musica))
			_musica.Play(GD.Load<AudioStream>(Musica), 0.05f);
		if (!_completa)
		{
			(_jugador as Metroidvania.Player.Player)?.ShakeCamera(6f, 0.4f);
			_altura = 0.3f;
			Salir();
			return;
		}
		SaveManager.Instance.CarreraSerpienteVista = true;
		(_jugador as Metroidvania.Player.Player)?.ShakeCamera(9f, 0.5f);
		_estado = Estado.Reventando;
		_timer = SegundosLenta;
		_lenta = true;
		Engine.TimeScale = EscalaLenta;
	}

	private void ApagarHervor()
	{
		_hervor.Emitting = false;
		_hervor.GetTree().CreateTimer(1.0).Timeout += _hervor.QueueFree;
	}

	private void Temblar(float fuerza, float segundos) => (_jugador as Metroidvania.Player.Player)?.ShakeCamera(fuerza, segundos);

	// --- Duelo final ---
	// Bien por debajo del veneno: con 0 la cabeza todavía asomaría la mitad.
	private const float AlturaHundida = -0.6f;
	private const float DistanciaAsoma = 165f;

	private bool EnDuelo => DueloDesdeX > 0f && _jugador.GlobalPosition.X >= DueloDesdeX;

	private void Pasar(Estado estado, float segundos)
	{
		_estado = estado;
		_timer = _duracion = segundos;
		_desde = _distancia;
	}

	private void Perseguir()
	{
		_estado = Estado.Persiguiendo;
		_altura = 1f;
		_pausaDuelo = DueloPausa;
		_forma.SetDeferred(CollisionShape2D.PropertyName.Disabled, false);
	}

	// Alterna: ráfaga, zambullida, ráfaga más larga, zambullida... Devuelve true si se zambulló.
	private bool Duelo(float dt)
	{
		if (_cargando > 0f || _porEscupir > 0)
			return false;
		// Las bolas del tramo anterior o de la ráfaga tienen que haber llegado (y vuelto).
		_pausaDuelo -= dt;
		float resta = RetirarEnX - _jugador.GlobalPosition.X;
		if (_pausaDuelo > 0f || _distancia > 450f)
			return false;
		if (_ataquesDuelo % 2 == 1)
		{
			// No empezar una que no termina antes de que se retire.
			if (resta < _vagoneta.Speed * 4f)
				return false;
			_ataquesDuelo++;
			_forma.SetDeferred(CollisionShape2D.PropertyName.Disabled, true);
			_bolaBoca.Visible = false;
			Pasar(Estado.Zambullendose, ZambullidaHundirse);
			Sfx.PlayAt(this, "Footsteps/Water", "Water Land", 1600f, 3f);
			return true;
		}
		if (_distancia < DistanciaAviso + 20f || resta < _vagoneta.Speed * 4f)
			return false;
		Cargar(Mathf.Min(5, 3 + _ataquesDuelo / 2));
		_ataquesDuelo++;
		return false;
	}

	private void Morder()
	{
		_reloj = 0f;
		Sfx.PlayAt(_jugador, "Voice/SerpienteCarrera", "Tarascon", 1800f);
		// Saltando justo también se zafa: la boca pasa por debajo.
		bool alcanza = Mathf.Abs(_jugador.GlobalPosition.Y - GlobalPosition.Y) < 75f;
		if (alcanza && ProjectileReflect.TryParry(_jugador))
		{
			Temblar(10f, 0.4f);
			ErupcionSerpiente.Estallar(GetParent(), GlobalPosition + Boca, _vagoneta.RailVelocity.X, 0.45f);
			_sacudon = 14f;
			_destello = 0.3f;
			_faltaRugido = 0f;
			_lenta = true;
			Engine.TimeScale = EscalaLenta;
			Pasar(Estado.Rechazada, 1.1f);
			return;
		}
		if (alcanza && _jugador.GetNodeOrNull<Stats>("Stats") is { IsInvulnerable: false } stats)
		{
			stats.TakeDamage(ZambullidaDanio, isProjectile: true);
			Temblar(8f, 0.3f);
		}
		Pasar(Estado.Volviendo, 0.8f);
	}

	private void Cargar(int bolas)
	{
		_porEscupir = bolas;
		_enRafaga = bolas > 1;
		_cargando = EscupirAviso;
	}

	private void Salir()
	{
		_estado = Estado.Saliendo;
		_timer = 1.1f;
	}

	// Escalón 3: abre la boca con una bola de ácido que crece (aviso) y escupe. Nunca cuando el golpe
	// llegaría junto con un obstáculo: no se puede hacer parry y agacharse a la vez.
	private void Escupir(float dt)
	{
		if (EscupirDesdeX <= 0f || _jugador.GlobalPosition.X < EscupirDesdeX || _jugador.GlobalPosition.X > RetirarEnX - 1500f)
		{
			_cargando = 0f;
			_porEscupir = 0;
			_bolaBoca.Visible = false;
			return;
		}
		if (_cargando > 0f)
		{
			_cargando -= dt;
			float k = 1f - Mathf.Clamp(_cargando / EscupirAviso, 0f, 1f); // entre bola y bola casi no se achica
			_bolaBoca.Visible = _cargando > 0f;
			_bolaBoca.Scale = Vector2.One * (0.3f + 0.9f * k);
			foreach (Node n in _bolaBoca.GetChildren())
				if (n is Sprite2D grumo)
				{
					grumo.Position = new Vector2((float)GD.RandRange(-13.0, 13.0), (float)GD.RandRange(-11.0, 11.0));
					grumo.Scale = new Vector2((float)GD.RandRange(0.35, 0.75), (float)GD.RandRange(0.35, 0.75));
				}
			if (_cargando > 0f)
				return;
			var bola = new EscupitajoSerpiente { Vagoneta = _vagoneta, Serpiente = this, Vuelo = EscupirVuelo, Danio = EscupirDanio, AlVolver = Devuelta(_enRafaga ? EmpujeRafaga : EmpujeParry) };
			GetParent().AddChild(bola);
			bola.Lanzar(GlobalPosition + Boca, new Vector2(_jugador.GlobalPosition.X, _vagoneta.PosicionEnVia.Y - _vagoneta.DeckHeight - 34f));
			Sfx.PlayAt(this, "Bosses/AranaGigante", "Escupitajo", 1800f);
			if (--_porEscupir > 0)
			{
				_cargando = RafagaCada;
				return;
			}
			_proximoEscupitajo = (float)GD.RandRange(EscupirCadaMin, EscupirCadaMax);
			// Que la última llegue, y vuelva, antes del próximo ataque.
			_pausaDuelo = EscupirVuelo + 0.45f + DueloPausa;
			return;
		}
		if (EnDuelo)
			return; // ahí manda Duelo()
		_proximoEscupitajo -= dt;
		// De a una al principio, después de a dos y de a tres.
		int bolas = _tiradas < 1 ? 1 : _tiradas < 3 ? 2 : 3;
		// Ni con la boca ya abierta para morder (ahí se le pega) ni desde fuera de la pantalla.
		if (_proximoEscupitajo > 0f || _distancia < DistanciaAviso + 40f || _distancia > 440f || HayObstaculoAlLlegar((bolas - 1) * RafagaCada))
			return;
		_tiradas++;
		Cargar(bolas);
	}

	private System.Action Devuelta(float empuje) => () => Golpeada(empuje, corta: false);

	// `rafaga` = segundos entre la primera bola y la última.
	private bool HayObstaculoAlLlegar(float rafaga)
	{
		if (GetNodeOrNull("../../Trampas") is not { } trampas)
			return false;
		float vel = _vagoneta.Speed, llega = _jugador.GlobalPosition.X + vel * (EscupirAviso + EscupirVuelo);
		foreach (Node n in trampas.GetChildren())
			if (n is ObstaculoCarrera or GeiserVeneno)
			{
				float x = ((Node2D)n).GlobalPosition.X;
				if (x > llega - vel * 0.65f && x < llega + vel * (rafaga + 0.65f))
					return true;
			}
		return false;
	}

	private void ActualizarSprite(float dt, float alturaVeneno)
	{
		_reloj += dt;
		_destello = Mathf.Max(0f, _destello - dt);
		bool mordiendo;
		int n;
		// Cierra la boca al comer, y también después de la mordida del duelo.
		if (_estado == Estado.Comiendo || (_estado == Estado.Volviendo && _reloj < 0.35f))
			(mordiendo, n) = (true, Mathf.Min(_muerde.Length - 1, 5 + (int)(_reloj * 14f)));
		else
		{
			// Cerca del jugador abre la boca de a poco (cuadros 0-4 de "muerde"): es el aviso.
			float abierta = _estado == Estado.Persiguiendo
				? Mathf.Clamp((DistanciaAviso - _distancia) / (DistanciaAviso - DistanciaMordida), 0f, 1f)
				: _estado is Estado.Emergiendo or Estado.Rechazada ? 1f
				: _estado == Estado.Reventando ? Mathf.Clamp(_altura * 1.4f - 0.4f, 0f, 1f) : 0f; // sale con la boca abierta
			if (_cargando > 0f)
				abierta = Mathf.Max(abierta, 1f - _cargando / EscupirAviso); // en ráfaga no llega a cerrarla
			mordiendo = abierta > 0.05f;
			n = mordiendo ? Mathf.Clamp(Mathf.RoundToInt(abierta * 4f), 0, 4) : (int)(_reloj * CuadrosPorSegundo) % _persigue.Length;
		}
		Texture2D cuadro = (mordiendo ? _muerde : _persigue)[n];
		_brillo.Texture = (mordiendo ? _muerdeBrillo : _persigueBrillo)[n];
		_sprite.Texture = cuadro;
		// Temblor: unos px al azar cada cuadro (más fuerte recién golpeada).
		float t = Temblor + _sacudon * 0.3f;
		Vector2 tiembla = new((float)GD.RandRange(-t, t), (float)GD.RandRange(-t, t));
		_sprite.Position = -CentroCabeza * EscalaArte + tiembla.Round();
		// Lo que queda por debajo del veneno no se dibuja.
		float arriba = GlobalPosition.Y + _sprite.Position.Y;
		float visible = Mathf.Clamp((alturaVeneno - arriba) / EscalaArte, 0f, 256f);
		_sprite.RegionRect = new Rect2(0f, 0f, 256f, visible);
		_brillo.Position = _sprite.Position;
		_brillo.RegionRect = _sprite.RegionRect;
		// Aclarar el negro no se nota: al pegarle, el cuerpo se transparenta y deja ver el aura de atrás.
		_sprite.Modulate = new Color(1f, 1f, 1f, _destello > 0f ? 0.94f : 1f);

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

	private void Golpeada(float empuje, bool corta = true)
	{
		if (_estado != Estado.Persiguiendo)
			return;
		_distancia = Mathf.Min(DistanciaMaxima, _distancia + empuje);
		_sacudon = 8f;
		_destello = 0.12f;
		if (corta) // un espadazo le corta el escupitajo; una bola devuelta no, o la ráfaga nunca se completa
		{
			_cargando = 0f;
			_porEscupir = 0;
			_bolaBoca.Visible = false;
		}
		// Sin sonido propio: suena el impacto de espada, como con cualquier enemigo. El quejido de la araña
		// que iba acá era lo raro (2026-12-24, autor); la voz ya es el rugido continuo.
	}

	private void Comer()
	{
		_estado = Estado.Comiendo;
		_reloj = 0f;
		_musica?.Stop(0.6f);
		Sfx.Play(this, "Voice/SerpienteCarrera", "Tarascon"); // sin posición: es el sonido de tu muerte
		_jugador.GetNodeOrNull<Stats>("Stats")?.Kill();
	}
}
