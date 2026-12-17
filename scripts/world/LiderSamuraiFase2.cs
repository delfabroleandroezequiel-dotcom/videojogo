using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Metroidvania.Player;
using Metroidvania.Shared;

namespace Metroidvania.World;

// Phase 2 of the samurai leader (author, 2026-12-16). When his health runs out the first time he
// doesn't die: he drops to one knee, his own shadow walks out of the dark and settles over him, and
// as it touches him he laughs like the madman he is. He gets up with half his health and the shadow
// burning round him. From there:
//  * Three shadow moves join his phase-1 kit: Clones (two shadows of him cut through you from both
//    sides), Paso por la sombra (he sinks into his shadow, slides under you and comes up cutting)
//    and Apagón (the lights die and he cuts out of the dark: white, white, red).
//  * At TranceUmbral: the trance, like the Capataz's. Five violet diamonds over his head; he can't
//    be hurt, every hit breaks one, and his shadows keep cutting at you meanwhile. When the last one
//    breaks he wraps himself in a defensive shadow (like the player's Coraza): untouchable for
//    CorazaSegundos while he keeps attacking, and when it wears off he's spent — on one knee,
//    panting (PixelLab "cansado") — the window to punish.
//  * At UltimoUmbral: his last effort. Immortal, he holds the trance and four shadows charge at you
//    from different directions in a pattern; white ones can be parried, red ones can't. Only a
//    parried shadow hurts him, until he dies.
public partial class LiderSamurai
{
	[ExportGroup("Fase 2")]
	[Export(PropertyHint.Range, "0,1")] public float FaseVida = 0.5f;
	[Export(PropertyHint.Range, "0,1")] public float TranceUmbral = 0.3f;
	[Export(PropertyHint.Range, "0,1")] public float UltimoUmbral = 0.1f;
	[Export] public Color Violeta = new(0.62f, 0.3f, 1f, 1f);
	[Export] public int RombosTrance = 5;
	[Export] public float TranceCadencia = 1.7f;
	[Export] public float CorazaSegundos = 7f;
	[Export] public float CansadoSegundos = 4.5f;
	// What a parried shadow takes off him in the last effort, as a fraction of his max health.
	[Export(PropertyHint.Range, "0,1")] public float ParrySombraDanio = 0.025f;
	[Export] public float SombraCooldown = 3.5f;
	[Export] public float ClonDanio = 0.9f;
	[Export] public float PasoDanio = 1.1f;
	[Export] public float ApagonDanio = 1f;
	[Export] public float EmbestidaDanio = 0.9f;
	[Export] public float VelocidadEmbestida = 1250f;

	private bool _fase2;
	private bool _faseando;
	private bool _tranceHecho;
	private bool _enTrance;
	private bool _coraza;
	private float _corazaT;
	private bool _cansado;
	private bool _ultimoEsfuerzo;
	private bool _muerto;
	private bool _apagado;
	private int _rombos;
	private float _rombosCd;
	private float _sombraCd;
	private uint _capaCuerpo;
	private Node2D _rombosVisual;
	private Node2D _charco;
	private PointLight2D _luzSombra;
	private readonly List<SombraSamurai> _sombras = new();
	private readonly Dictionary<PointLight2D, float> _lucesArena = new();
	private AnimatedSprite2D[] _auraSombra;
	private float _auraFuerza = 1f;
	private float _auraT;
	private static readonly float[] AuraCrece = { 0.014f, 0.03f, 0.05f };
	private static readonly float[] AuraAlfa = { 0.32f, 0.17f, 0.08f };

	// Something scripted is running: the AI loop and the phase-1 stagger keep out.
	private bool Especial => _faseando || _enTrance || _cansado || _ultimoEsfuerzo || _muerto;

	private void PrepararFase2()
	{
		_capaCuerpo = CollisionLayer;
		// Phase 1 can't kill him: the last point of health is the phase change.
		Stats.MinHealth = 1;
		Stats.HealthChanged += AlCambiarVida;
		Stats.IncomingHitInterceptor = InterceptarGolpe;
		_rombosVisual = new Node2D { Name = "RombosTrance", Position = new Vector2(0f, -128f), ZIndex = 4 };
		AddChild(_rombosVisual);
	}

	private int Umbral(float fraccion) => Mathf.Max(1, Mathf.RoundToInt(Stats.MaxHealth * fraccion));

	private void AlCambiarVida(int actual, int max)
	{
		if (_muerto || !_peleando)
			return;
		if (!_fase2 && !_faseando && actual <= 1)
		{
			_faseando = true;
			Callable.From(() => { _ = Faseo(); }).CallDeferred();
		}
		else if (_fase2 && !_tranceHecho && actual <= Umbral(TranceUmbral))
		{
			_tranceHecho = true;
			Callable.From(() => { _ = Trance(); }).CallDeferred();
		}
		else if (_fase2 && _tranceHecho && !_enTrance && !_ultimoEsfuerzo && actual <= Umbral(UltimoUmbral))
		{
			_ultimoEsfuerzo = true;
			Callable.From(() => { _ = UltimoEsfuerzo(); }).CallDeferred();
		}
	}

	// true = the hit is stopped (no damage, no HitTaken).
	private bool InterceptarGolpe()
	{
		if (_enTrance)
		{
			RomperRombo();
			return true;
		}
		if (_coraza || _ultimoEsfuerzo || _faseando)
		{
			Rebote();
			return true;
		}
		return false;
	}

	private void ProcesarFase2(float dt)
	{
		_sombraCd -= dt;
		_rombosCd -= dt;
		if (_coraza && !_cansado)
		{
			_corazaT -= dt;
			if (_corazaT <= 0f)
				_ = Cansado();
		}
	}

	// Cuts whatever he's doing (a scripted beat takes over).
	private int Abortar()
	{
		_abortSerial++;
		_airborne = false;
		_hoja.Deactivate();
		Velocity = Vector2.Zero;
		_empujeT = 0f;
		GlobalPosition = new Vector2(GlobalPosition.X, _pisoY);
		Visual.Modulate = Colors.White;
		Visual.Scale = new Vector2(FacingRight ? 1 : -1, 1);
		if (Sprite is not null)
		{
			Sprite.SelfModulate = Colors.White;
			Sprite.Offset = Vector2.Zero;
		}
		CollisionLayer = _capaCuerpo;
		Stats.ExternalInvulnerable = false;
		_sellos = 0;
		DibujarSellos();
		LimpiarSombras();
		if (IsInstanceValid(_charco))
			_charco.QueueFree();
		if (_apagado)
			Apagar(false);
		_busy = true;
		return _abortSerial;
	}

	private void LimpiarSombras()
	{
		foreach (var s in _sombras)
			if (IsInstanceValid(s))
				s.Romper(0.6f);
		_sombras.Clear();
	}

	// ── The phase change ────────────────────────────────────────────────────────────────────

	private async Task Faseo()
	{
		int serial = Abortar();
		_sombraCd = 0f;
		Stats.ExternalInvulnerable = true;
		var player = PlayerReads.Find(this);
		player?.HoldForCutscene(true);
		player?.FocusCameraDuringCutscene(GlobalPosition + new Vector2(0f, -60f), 0.6f, 1.15f);
		FaceTowardsPlayer();
		_music?.Stop(2.5f);

		// Down on one knee, leaning on the katana.
		if (!await PlayFrames("cansado", 0, 4, 8f))
			return;

		// His own shadow walks out of the dark behind him.
		float detras = FacingRight ? -1f : 1f;
		float desdeX = LimiteX(GlobalPosition.X, GlobalPosition.X + detras * 380f);
		var sombra = NuevaSombra(new Vector2(desdeX, _pisoY - SombraSamurai.MedioCuerpo));
		sombra?.Mirar(detras < 0f);
		float t = 0f;
		int jadeo = 5;
		float paso = 0f;
		while (IsInstanceValid(sombra) && Mathf.Abs(sombra.GlobalPosition.X - GlobalPosition.X) > 14f)
		{
			if (!await Frame())
				return;
			float dt = (float)GetPhysicsProcessDeltaTime();
			t += dt;
			paso += dt;
			sombra.GlobalPosition = new Vector2(Mathf.MoveToward(sombra.GlobalPosition.X, GlobalPosition.X, 95f * dt), sombra.GlobalPosition.Y);
			sombra.Cuadro("walk", (int)(t * 8f) % 8);
			if (paso >= 0.14f)
			{
				paso = 0f;
				jadeo = jadeo >= 16 ? 5 : jadeo + 1;
				MostrarCuadro("cansado", jadeo);
			}
		}

		// It settles over him — and he laughs.
		_sombras.Remove(sombra);
		if (IsInstanceValid(sombra))
		{
			Tween fundir = sombra.CreateTween().SetParallel();
			fundir.TweenProperty(sombra, "global_position", GlobalPosition + new Vector2(0f, -SombraSamurai.MedioCuerpo), 0.35f);
			fundir.TweenProperty(sombra, "modulate:a", 0f, 0.5f);
			fundir.Chain().TweenCallback(Callable.From(sombra.QueueFree));
		}
		if (Sprite is not null)
			Sprite.SelfModulate = new Color(0.3f, 0.15f, 0.45f);
		Particulas(GlobalPosition + new Vector2(0f, -50f), Violeta, 30, 160f, 0.9f);
		Particulas(GlobalPosition + new Vector2(0f, -50f), new Color(0.03f, 0.01f, 0.05f, 0.9f), 30, 110f, 1f);
		player?.ShakeCamera(5f, 0.6f);
		float risa = Hablar("BARK_SAMURAI_RISA_FASE", sombra: true);
		EncenderAura();
		// Shaking with laughter, still down.
		t = 0f;
		while (t < 2.4f)
		{
			if (!await Frame())
				return;
			t += (float)GetPhysicsProcessDeltaTime();
			if (Sprite is not null)
				Sprite.Offset = new Vector2(_rng.RandfRange(-1.2f, 1.2f), _rng.RandfRange(-0.8f, 0.8f));
		}
		if (Sprite is not null)
		{
			Sprite.Offset = Vector2.Zero;
			Sprite.CreateTween().TweenProperty(Sprite, "self_modulate", Colors.White, 1f);
		}
		// He gets up with half his health.
		for (int f = 4; f >= 0; f--)
		{
			MostrarCuadro("cansado", f);
			if (!await Esperar(0.1f))
				return;
		}
		player?.HoldForCutscene(false);
		player?.FocusCameraDuringCutscene(null);
		int meta = Umbral(FaseVida);
		Tween vida = CreateTween();
		vida.TweenMethod(Callable.From<int>(v => Stats.SetCurrentHealth(v)), Stats.CurrentHealth, meta, 1.6f);
		if (!await Esperar(1.7f) || serial != _abortSerial)
			return;
		_vidaPrevia = Stats.CurrentHealth;
		Stats.MinHealth = Umbral(TranceUmbral);
		_fase2 = true;
		_faseando = false;
		_tramo = 2;
		_tramoAnunciado = 2;
		Stats.ExternalInvulnerable = false;
		AudioStream tema = BossMusicFase2 ?? BossMusic;
		if (tema is AudioStreamMP3 mp3 && tema == BossMusicFase2)
			mp3.Loop = true;
		if (tema is not null && _music is not null)
		{
			// The phase-2 track is mastered ~1.6 dB hotter than the first one and was burying
			// his screams (author, 2026-12-16: "la voz de 2da y del faseo está bajita").
			if (tema == BossMusicFase2)
				_music.VolumeDb = MusicVolumeDb - 2.5f;
			_music.Play(tema, 1.5f);
		}
		_sombraCd = 0.5f;
		Volver(0.3f);
	}

	// ── New moves ───────────────────────────────────────────────────────────────────────────

	private void SumarMovimientosSombra(Dictionary<Mov, float> puntos, float dist)
	{
		if (!_fase2 || _sombraCd > 0f)
			return;
		puntos[Mov.Clones] = 2.1f;
		puntos[Mov.PasoSombra] = dist > 140f ? 2.2f : 1.2f;
		puntos[Mov.Apagon] = 1.8f;
	}

	private async Task EjecutarSombra(Mov m, Metroidvania.Player.Player player)
	{
		_sombraCd = SombraCooldown;
		switch (m)
		{
			case Mov.Clones:
				await Clones(player);
				break;
			case Mov.PasoSombra:
				await PasoSombra(player);
				break;
			case Mov.Apagon:
				await Apagon(player);
				break;
		}
	}

	// Two shadows tear out of him and cut through you, one from each side.
	private async Task Clones(Metroidvania.Player.Player player)
	{
		int serial = _abortSerial;
		FaceTowardsPlayer();
		Brillo(Violeta, 0.6f);
		if (!await PlayFrames("talisman", 0, 8, 16f))
			return;
		Particulas(GlobalPosition + new Vector2(0f, -50f), Violeta, 20, 150f, 0.6f);
		float px = player.GlobalPosition.X;
		float y = _pisoY - SombraSamurai.MedioCuerpo;
		bool primeroIzq = _rng.Randf() < 0.5f;
		float a = LimiteX(px, px + (primeroIzq ? -300f : 300f));
		float b = LimiteX(px, px + (primeroIzq ? 300f : -300f));
		var uno = CargaSombra(new Vector2(a, y), true, 0f, 0.55f, VelocidadEmbestida, 200f, ClonDanio, false, serial);
		var dos = CargaSombra(new Vector2(b, y), _rng.Randf() < 0.5f, 0.5f, 0.55f, VelocidadEmbestida, 200f, ClonDanio, false, serial);
		await Task.WhenAll(uno, dos);
		if (serial != _abortSerial || !IsInstanceValid(this))
			return;
		if (_rng.Randf() < 0.45f)
			await Iai(player);
	}

	// He sinks into his own shadow, it slides under you, boils, and he comes up cutting.
	private async Task PasoSombra(Metroidvania.Player.Player player)
	{
		if (GetParent() is not Node sala)
			return;
		FaceTowardsPlayer();
		Brillo(Violeta, 0.4f);
		Stats.ExternalInvulnerable = true;
		CollisionLayer = 0;
		_charco = Charco();
		sala.AddChild(_charco);
		_charco.GlobalPosition = new Vector2(GlobalPosition.X, _pisoY);
		Particulas(GlobalPosition + new Vector2(0f, -30f), new Color(0.03f, 0.01f, 0.05f, 0.9f), 26, 90f, 0.7f);
		Tween hundir = Visual.CreateTween().SetParallel();
		hundir.TweenProperty(Visual, "scale:y", 0.05f, 0.3f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
		hundir.TweenProperty(Visual, "modulate:a", 0f, 0.3f);
		if (!await Esperar(0.35f))
			return;
		float t = 0f;
		while (t < 1.4f)
		{
			if (!await Frame())
				return;
			float dt = (float)GetPhysicsProcessDeltaTime();
			t += dt;
			float objetivo = LimiteX(GlobalPosition.X, player.GlobalPosition.X);
			float x = Mathf.MoveToward(GlobalPosition.X, objetivo, 430f * dt);
			GlobalPosition = new Vector2(x, _pisoY);
			if (IsInstanceValid(_charco))
				_charco.GlobalPosition = new Vector2(x, _pisoY);
			if (Mathf.Abs(x - objetivo) < 6f)
				break;
		}
		// The tell: the puddle boils white.
		Destello(GlobalPosition + new Vector2(0f, -12f), Blanco, 0.4f, 1f);
		Luz(GlobalPosition + new Vector2(0f, -20f), Violeta, 1.4f, 0.5f);
		if (IsInstanceValid(_charco))
			_charco.CreateTween().TweenProperty(_charco, "scale", new Vector2(1.4f, 1.6f), 0.4f);
		if (!await Esperar(0.42f))
			return;
		FaceTowardsPlayer();
		Visual.Scale = new Vector2(FacingRight ? 1 : -1, 1);
		Visual.Modulate = Colors.White;
		if (IsInstanceValid(_charco))
			Desvanecer(_charco, 0.3f);
		_charco = null;
		CollisionLayer = _capaCuerpo;
		Stats.ExternalInvulnerable = false;
		Particulas(GlobalPosition + new Vector2(0f, -40f), Violeta, 22, 200f, 0.6f);
		Sfx.PlayAt(this, "Combat/Sword", "Sword Attack", 2000f);
		Estela(Blanco, new Vector2(0f, -50f), 78f, 60f, -80f, 0.12f);
		if (!await Golpe("tajo_ascendente", 6, 9, 16f, new Vector2(90f, 160f), new Vector2(24f, -75f), PasoDanio))
			return;
		await PlayFrames("tajo_ascendente", 10, 12, 12f);
	}

	private Node2D Charco()
	{
		var raiz = new Node2D { Name = "CharcoSombra", ZIndex = 3 };
		var puntos = new Vector2[18];
		for (int i = 0; i < puntos.Length; i++)
		{
			float a = i * Mathf.Tau / puntos.Length;
			puntos[i] = new Vector2(Mathf.Cos(a) * 46f, Mathf.Sin(a) * 7f);
		}
		raiz.AddChild(new Polygon2D { Polygon = puntos, Color = new Color(0.02f, 0.01f, 0.04f, 0.95f) });
		var borde = new Line2D
		{
			Points = puntos,
			Closed = true,
			Width = 2f,
			DefaultColor = Violeta,
			Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
		};
		raiz.AddChild(borde);
		raiz.AddChild(new PointLight2D
		{
			Texture = GD.Load<Texture2D>("res://resources/lighting/PointLightGradient.tres"),
			Color = Violeta, Energy = 0.9f, TextureScale = 1.2f,
		});
		ShadowInk.Attach(raiz);
		return raiz;
	}

	// The lights die; he cuts out of the dark three times (white, white, red), each one shown a
	// moment before by the cross and his shape lit violet.
	private async Task Apagon(Metroidvania.Player.Player player)
	{
		FaceTowardsPlayer();
		if (!await PlayFrames("talisman", 0, 8, 14f))
			return;
		Apagar(true);
		Stats.ExternalInvulnerable = true;
		CollisionLayer = 0;
		Tween irse = Visual.CreateTween();
		irse.TweenProperty(Visual, "modulate:a", 0f, 0.3f);
		if (!await Esperar(0.8f))
			return;
		float lado = _rng.Randf() < 0.5f ? -1f : 1f;
		for (int i = 0; i < 3; i++)
		{
			bool rojo = i == 2;
			Color c = rojo ? Rojo : Blanco;
			float px = player.GlobalPosition.X;
			GlobalPosition = new Vector2(LimiteX(px, px + lado * 180f), _pisoY);
			lado = -lado;
			FaceTowardsPlayer();
			MostrarCuadro("iai", 6);
			Visual.Modulate = new Color(1f, 1f, 1f, 0.45f);
			Luz(GlobalPosition + new Vector2(0f, -60f), Violeta, 1.1f, 0.6f);
			Destello(PuntoHoja(new Vector2(6f, -40f)), c, 0.45f, 1f);
			if (!await Esperar(0.5f))
				return;
			Visual.Modulate = Colors.White;
			Luz(GlobalPosition + new Vector2(0f, -50f), c, 2f, 0.5f);
			float dir = FacingRight ? 1f : -1f;
			float desde = GlobalPosition.X;
			float objetivo = LimiteX(desde, player.GlobalPosition.X + dir * 140f);
			Sfx.PlayAt(this, "Combat/Sword", "Sword Attack", 2000f);
			MostrarCuadro("iai", 8);
			if (!rojo)
			{
				_hojaForma.Size = new Vector2(70f, 70f);
				_hoja.Position = new Vector2(dir * 20f, -38f);
				_hoja.Activate(Stats, damageMultiplier: ApagonDanio);
			}
			bool golpeo = false;
			float t = 0f, dur = Mathf.Max(0.1f, Mathf.Abs(objetivo - desde) / 1600f);
			Vector2 inicio = GlobalPosition;
			while (t < dur)
			{
				if (!await Frame())
					return;
				t += (float)GetPhysicsProcessDeltaTime();
				GlobalPosition = new Vector2(Mathf.Lerp(desde, objetivo, Mathf.Clamp(t / dur, 0f, 1f)), GlobalPosition.Y);
				Postimagen(c);
				if (rojo && !golpeo)
					golpeo = GolpeArea(player, new Rect2(GlobalPosition + new Vector2(-40f, -80f), new Vector2(80f, 80f)), true, ApagonDanio, GlobalPosition);
			}
			_hoja.Deactivate();
			var estela = Estela(c, Vector2.Zero, 0f, 0f, 0f, 0f, mantener: true);
			if (estela is not null)
			{
				estela.PlayThrust(inicio + new Vector2(0f, -36f), GlobalPosition + new Vector2(0f, -36f), 0.01f, 0.18f);
				GetTree().CreateTimer(0.9f).Timeout += () => { if (IsInstanceValid(estela)) estela.QueueFree(); };
			}
			Tween fuera = Visual.CreateTween();
			fuera.TweenProperty(Visual, "modulate:a", 0f, 0.2f);
			if (!await Esperar(0.45f))
				return;
		}
		Apagar(false);
		Visual.CreateTween().TweenProperty(Visual, "modulate:a", 1f, 0.4f);
		CollisionLayer = _capaCuerpo;
		Stats.ExternalInvulnerable = false;
		Sprite?.Play("idle");
		// The lights back, him standing there: the opening.
		await Esperar(0.6f);
	}

	private void Apagar(bool oscuro)
	{
		_apagado = oscuro;
		if (IsInstanceValid(_tinte))
		{
			Color destino = oscuro ? _tinteOriginal * TinteRojo * new Color(0.25f, 0.25f, 0.3f, 1f) : _tinteOriginal * TinteRojo;
			_tinte.CreateTween().TweenProperty(_tinte, "color", destino, oscuro ? 0.35f : 0.9f);
		}
		if (_lucesArena.Count == 0 && GetParent()?.GetNodeOrNull("ArenaSamurai") is Node deco)
			foreach (Node n in deco.GetChildren())
				if (n is PointLight2D l)
					_lucesArena[l] = l.Energy;
		foreach (var (luz, energia) in _lucesArena)
			if (IsInstanceValid(luz))
				luz.CreateTween().TweenProperty(luz, "energy", oscuro ? 0f : energia, oscuro ? 0.35f : 0.9f);
	}

	// ── A shadow's charge (clones, trance, last effort) ─────────────────────────────────────

	private SombraSamurai NuevaSombra(Vector2 en, bool blanca = false)
	{
		if (GetParent() is not Node sala || Sprite?.SpriteFrames is null)
			return null;
		var s = new SombraSamurai { Name = "SombraSamurai", Frames = Sprite.SpriteFrames, Escala = SpriteScale, Borde = Violeta, Blanca = blanca, ZIndex = ZIndex + 1 };
		sala.AddChild(s);
		s.GlobalPosition = en;
		_sombras.Add(s);
		return s;
	}

	// Appears at `inicio`, winds up (the cross is the tell: white = parry, red = jump or dodge), then
	// charges at where you were and past. Returns 2 if it was parried, 1 if it hit, 0 otherwise.
	// `parryDania`: a parried shadow costs him health (the last effort).
	private async Task<int> CargaSombra(Vector2 inicio, bool blanca, float retraso, float aviso, float velocidad, float pasada, float danio, bool parryDania, int serial)
	{
		if (retraso > 0f && !await Esperar(retraso))
			return 0;
		if (serial != _abortSerial)
			return 0;
		var player = PlayerReads.Find(this);
		var s = NuevaSombra(inicio, blanca);
		if (s is null || player is null)
			return 0;
		Color c = blanca ? Blanco : Rojo;
		bool suelo = inicio.Y >= _pisoY - SombraSamurai.MedioCuerpo - 4f;
		Vector2 Objetivo() => suelo
			? new Vector2(player.GlobalPosition.X, inicio.Y)
			: CuerpoJugador(player).GetCenter();
		Vector2 dir = (Objetivo() - inicio).Normalized();
		if (dir == Vector2.Zero)
			dir = Vector2.Right;
		Destello(inicio + new Vector2(dir.X * 8f, -10f), c, aviso * 0.85f, 0.9f);
		float t = 0f;
		while (t < aviso)
		{
			if (!await Frame() || !IsInstanceValid(s))
				return 0;
			t += (float)GetPhysicsProcessDeltaTime();
			dir = (Objetivo() - s.GlobalPosition).Normalized();
			if (dir == Vector2.Zero)
				dir = Vector2.Right;
			if (suelo)
				s.Mirar(dir.X >= 0f);
			else
				s.Apuntar(dir);
			s.Cuadro("iai", Mathf.Min(7, (int)(t / aviso * 8f)));
		}
		if (suelo)
			dir = new Vector2(Mathf.Sign(dir.X) == 0 ? 1f : Mathf.Sign(dir.X), 0f);
		float recorrido = s.GlobalPosition.DistanceTo(Objetivo()) + pasada;
		if (suelo)
		{
			float fin = LimiteX(s.GlobalPosition.X, s.GlobalPosition.X + dir.X * recorrido);
			recorrido = Mathf.Abs(fin - s.GlobalPosition.X);
		}
		Sfx.PlayAt(s, "Combat/Sword", "Sword Attack", 2000f);
		s.Cuadro("iai", 8);
		s.Apuntar(dir);
		s.Brillar(2f);
		float hecho = 0f;
		int res = 0;
		Vector2 desde = s.GlobalPosition;
		while (hecho < recorrido)
		{
			if (!await Frame() || !IsInstanceValid(s))
				return res;
			float paso = velocidad * (float)GetPhysicsProcessDeltaTime();
			s.GlobalPosition += dir * paso;
			hecho += paso;
			if (_rng.Randf() < 0.7f)
				Particulas(s.GlobalPosition, blanca ? Blanco : Rojo, 2, 40f, 0.3f);
			if (res == 0)
			{
				res = GolpeSombra(player, new Rect2(s.GlobalPosition - new Vector2(34f, 34f), new Vector2(68f, 68f)), blanca, danio, s.GlobalPosition);
				if (res == 2)
				{
					_sombras.Remove(s);
					s.Romper(1.5f);
					Luz(s.GlobalPosition, Blanco, 2f, 0.3f);
					player.ShakeCamera(4f, 0.2f);
					if (parryDania)
						DanioPorParry();
					return 2;
				}
			}
			// Air charges end on the floor.
			if (!suelo && s.GlobalPosition.Y >= _pisoY - 10f)
				break;
		}
		var estela = Estela(c, Vector2.Zero, 0f, 0f, 0f, 0f, mantener: true);
		if (estela is not null)
		{
			estela.PlayThrust(desde, s.GlobalPosition, 0.01f, 0.16f);
			GetTree().CreateTimer(0.9f).Timeout += () => { if (IsInstanceValid(estela)) estela.QueueFree(); };
		}
		_sombras.Remove(s);
		s.Romper(0.8f);
		return res;
	}

	// Like GolpeArea, but tells a parry apart: 2 = parried (white only), 1 = hit, 0 = nothing.
	private int GolpeSombra(Metroidvania.Player.Player player, Rect2 zona, bool blanca, float danio, Vector2 desde)
	{
		if (!zona.Intersects(CuerpoJugador(player)))
			return 0;
		var stats = player.GetNodeOrNull<Stats>("Stats");
		if (stats is null || stats.IsInvulnerable)
			return 0;
		int antes = stats.CurrentHealth;
		int cantidad = Mathf.RoundToInt(Stats.AttackPower * danio);
		if (blanca)
		{
			// Any parry counts, perfect or not (author, 2026-12-16): the imperfect one lets a chip
			// of damage through, so "health unchanged" missed it. Watch the player's own parry
			// interceptor instead — it returns true whenever the block stopped the hit.
			// (Only with the guard up: the carapace and shadow guard also stop hits, not parries.)
			bool parada = false;
			bool enGuardia = player.IsBlocking;
			System.Func<bool> propio = stats.IncomingHitInterceptor;
			if (propio is not null)
				stats.IncomingHitInterceptor = () =>
				{
					bool frenado = propio();
					parada = frenado && enGuardia;
					return frenado;
				};
			stats.TakeDamage(cantidad);
			stats.IncomingHitInterceptor = propio;
			if (parada)
				return 2;
		}
		else
		{
			System.Func<bool> interceptor = stats.IncomingHitInterceptor;
			stats.IncomingHitInterceptor = null;
			stats.TakeDamage(cantidad);
			stats.IncomingHitInterceptor = interceptor;
		}
		if (stats.CurrentHealth >= antes)
			return 0;
		Vector2 lejos = (player.GlobalPosition - desde).Normalized();
		player.ApplyKnockbackThroughBlock(lejos == Vector2.Zero ? Vector2.Up : lejos, 260f);
		return 1;
	}

	// A parried shadow: the blow goes back into him.
	private void DanioPorParry()
	{
		int d = Mathf.Max(1, Mathf.RoundToInt(Stats.MaxHealth * ParrySombraDanio));
		System.Func<bool> interceptor = Stats.IncomingHitInterceptor;
		Stats.IncomingHitInterceptor = null;
		Stats.TakeDamage(d + Stats.Defense, ignoreInvulnerability: true, armInvulnerability: false);
		if (IsInstanceValid(this) && !_muerto)
			Stats.IncomingHitInterceptor = interceptor;
		_vidaPrevia = Stats.CurrentHealth;
		Brillo(Violeta, 0.3f);
		Particulas(GlobalPosition + new Vector2(0f, -55f), Violeta, 18, 180f, 0.5f);
		Sfx.PlayAt(this, "Combat/Sword", "Sword Parry", 2000f, 3f);
	}

	// A hit that bounces off the shadow on him.
	private void Rebote()
	{
		if (_rombosCd > 0f)
			return;
		_rombosCd = 0.15f;
		Particulas(GlobalPosition + new Vector2(FacingRight ? -10f : 10f, -55f), Violeta, 10, 160f, 0.35f);
		Sfx.PlayAt(this, "Combat/Sword", "Sword Parry", 2000f, -4f);
	}

	// ── The trance ──────────────────────────────────────────────────────────────────────────

	private async Task Trance()
	{
		int serial = Abortar();
		_enTrance = true;
		_rombos = RombosTrance;
		DibujarRombos();
		FaceTowardsPlayer();
		Hablar("BARK_SAMURAI_F2_TRANCE", sombra: true);
		Tween sube = CreateTween();
		sube.TweenMethod(Callable.From<float>(v => _auraFuerza = v), _auraFuerza, 2.6f, 0.6f);
		Particulas(GlobalPosition + new Vector2(0f, -60f), Violeta, 26, 170f, 0.8f);
		PlayerReads.Find(this)?.ShakeCamera(4f, 0.4f);
		if (!await PlayFrames("talisman", 0, 8, 12f))
			return;
		var player = PlayerReads.Find(this);
		float proximo = 0.5f;
		float lado = _rng.Randf() < 0.5f ? -1f : 1f;
		while (_enTrance)
		{
			if (!await Frame())
				return;
			proximo -= (float)GetPhysicsProcessDeltaTime();
			MostrarCuadro("talisman", 8);
			if (Sprite is not null)
				Sprite.Offset = new Vector2(_rng.RandfRange(-1f, 1f), 0f);
			if (proximo <= 0f && player is not null)
			{
				proximo = TranceCadencia;
				float px = player.GlobalPosition.X;
				_ = CargaSombra(new Vector2(LimiteX(px, px + lado * 300f), _pisoY - SombraSamurai.MedioCuerpo),
					_rng.Randf() < 0.65f, 0f, 0.6f, VelocidadEmbestida, 200f, ClonDanio, false, serial);
				lado = -lado;
			}
		}
		// Broken out of it: the shadows come apart, he reels...
		if (Sprite is not null)
			Sprite.Offset = Vector2.Zero;
		LimpiarSombras();
		Particulas(GlobalPosition + new Vector2(0f, -60f), Violeta, 40, 260f, 0.8f);
		PlayerReads.Find(this)?.ShakeCamera(6f, 0.35f);
		Sfx.PlayAt(this, "Combat/Sword", "Sword Parry", 2000f, 4f);
		if (!await PlayFrames("herido", 3, 8, 12f))
			return;
		// ...and wraps himself in his shadow.
		_coraza = true;
		_corazaT = CorazaSegundos;
		Tween coraza = CreateTween();
		coraza.TweenMethod(Callable.From<float>(v => _auraFuerza = v), _auraFuerza, 4f, 0.4f);
		if (Sprite is not null)
			Sprite.CreateTween().TweenProperty(Sprite, "self_modulate", new Color(0.55f, 0.45f, 0.75f), 0.4f);
		Particulas(GlobalPosition + new Vector2(0f, -50f), new Color(0.03f, 0.01f, 0.05f, 0.9f), 34, 120f, 0.9f);
		Volver(0.3f);
	}

	private void RomperRombo()
	{
		if (_rombosCd > 0f || _rombos <= 0)
			return;
		_rombosCd = 0.18f;
		_rombos--;
		Vector2 en = _rombosVisual.GlobalPosition + new Vector2((_rombos - (RombosTrance - 1) * 0.5f) * 16f, 0f);
		Particulas(en, Violeta, 14, 150f, 0.4f);
		Luz(en, Violeta, 1.4f, 0.3f);
		Sfx.PlayAt(this, "Combat/Sword", "Sword Parry", 2000f, 2f);
		DibujarRombos();
		if (_rombos <= 0)
			_enTrance = false;
	}

	private void DibujarRombos()
	{
		foreach (Node n in _rombosVisual.GetChildren())
			n.QueueFree();
		var aditivo = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
		for (int i = 0; i < _rombos; i++)
		{
			var rombo = new Node2D { Position = new Vector2((i - (RombosTrance - 1) * 0.5f) * 16f, 0f) };
			rombo.AddChild(new Polygon2D
			{
				Polygon = new[] { new Vector2(0f, -8f), new Vector2(5f, 0f), new Vector2(0f, 8f), new Vector2(-5f, 0f) },
				Color = Violeta,
				Material = aditivo,
			});
			rombo.AddChild(new Polygon2D
			{
				Polygon = new[] { new Vector2(0f, -4f), new Vector2(2.5f, 0f), new Vector2(0f, 4f), new Vector2(-2.5f, 0f) },
				Color = Colors.White,
				Material = aditivo,
			});
			_rombosVisual.AddChild(rombo);
		}
	}

	// The shadow wears off: on one knee, panting. The window.
	private async Task Cansado()
	{
		int serial = Abortar();
		_coraza = false;
		_cansado = true;
		Stats.MinHealth = Umbral(UltimoUmbral);
		Tween baja = CreateTween();
		baja.TweenMethod(Callable.From<float>(v => _auraFuerza = v), _auraFuerza, 0.6f, 0.5f);
		Particulas(GlobalPosition + new Vector2(0f, -50f), Violeta, 16, 90f, 0.8f);
		if (!await PlayFrames("cansado", 0, 4, 8f))
			return;
		float t = 0f;
		int f = 5;
		while (t < CansadoSegundos)
		{
			MostrarCuadro("cansado", f);
			if (!await Esperar(0.13f))
				return;
			t += 0.13f;
			f = f >= 16 ? 5 : f + 1;
		}
		for (int k = 4; k >= 0; k--)
		{
			MostrarCuadro("cansado", k);
			if (!await Esperar(0.09f))
				return;
		}
		if (serial != _abortSerial)
			return;
		_cansado = false;
		_auraFuerza = 1f;
		Volver(0.4f);
	}

	// ── Last effort ─────────────────────────────────────────────────────────────────────────

	private async Task UltimoEsfuerzo()
	{
		int serial = Abortar();
		_cansado = false;
		_coraza = false;
		_enTrance = false;
		Stats.MinHealth = 0;
		FaceTowardsPlayer();
		Hablar("BARK_SAMURAI_F2_ULTIMO", sombra: true);
		Tween sube = CreateTween();
		sube.TweenMethod(Callable.From<float>(v => _auraFuerza = v), _auraFuerza, 3.4f, 0.6f);
		if (Sprite is not null)
			Sprite.SelfModulate = Colors.White;
		Particulas(GlobalPosition + new Vector2(0f, -60f), Violeta, 40, 220f, 0.9f);
		PlayerReads.Find(this)?.ShakeCamera(6f, 0.6f);
		if (!await PlayFrames("talisman", 0, 8, 10f))
			return;
		int patron = _rng.RandiRange(0, 2);
		while (serial == _abortSerial && !_muerto)
		{
			var player = PlayerReads.Find(this);
			if (player is null)
				return;
			Task<int>[] oleada = Oleada(player, patron, serial);
			// Holding the trance while they fly, trembling.
			while (!TodasTerminadas(oleada))
			{
				if (!await Frame())
					return;
				MostrarCuadro("talisman", 8);
				if (Sprite is not null)
					Sprite.Offset = new Vector2(_rng.RandfRange(-1.5f, 1.5f), 0f);
			}
			patron = (patron + 1 + _rng.RandiRange(0, 1)) % 3;
			if (!await Esperar(0.9f))
				return;
		}
	}

	private static bool TodasTerminadas(Task<int>[] tareas)
	{
		foreach (var t in tareas)
			if (!t.IsCompleted)
				return false;
		return true;
	}

	// Four shadows from four places (low left, high left, high right, low right), in one of three
	// patterns. At least one is always white, so there's always a way to hurt him.
	private Task<int>[] Oleada(Metroidvania.Player.Player player, int patron, int serial)
	{
		float px = player.GlobalPosition.X;
		float suelo = _pisoY - SombraSamurai.MedioCuerpo;
		float alto = _pisoY - 230f;
		Vector2[] lugares =
		{
			new(LimiteX(px, px - 340f), suelo),
			new(LimiteX(px, px - 230f), alto),
			new(LimiteX(px, px + 230f), alto),
			new(LimiteX(px, px + 340f), suelo),
		};
		bool[] blancas = new bool[4];
		float[] retrasos = new float[4];
		switch (patron)
		{
			case 0: // round the clock, one after another
				for (int i = 0; i < 4; i++)
					retrasos[i] = i * 0.55f;
				blancas[_rng.RandiRange(0, 3)] = true;
				if (_rng.Randf() < 0.5f)
					blancas[_rng.RandiRange(0, 3)] = true;
				if (_rng.Randf() < 0.5f)
				{
					System.Array.Reverse(lugares);
				}
				break;
			case 1: // the two low ones together (red: jump), then the two high ones (white: parry)
				retrasos = new[] { 0f, 0.9f, 0.9f + 0.35f, 0f };
				blancas = new[] { false, true, true, false };
				break;
			default: // crossing: low left, high right, high left, low right
				lugares = new[] { lugares[0], lugares[2], lugares[1], lugares[3] };
				for (int i = 0; i < 4; i++)
					retrasos[i] = i * 0.45f;
				blancas = new[] { _rng.Randf() < 0.5f, true, _rng.Randf() < 0.4f, false };
				break;
		}
		var tareas = new Task<int>[4];
		for (int i = 0; i < 4; i++)
			tareas[i] = CargaSombra(lugares[i], blancas[i], retrasos[i], 0.6f, VelocidadEmbestida, 220f, EmbestidaDanio, true, serial);
		return tareas;
	}

	// ── His burning shadow ──────────────────────────────────────────────────────────────────

	private void EncenderAura()
	{
		if (Sprite is null || _auraSombra is not null)
			return;
		_auraSombra = new AnimatedSprite2D[AuraCrece.Length];
		for (int l = 0; l < _auraSombra.Length; l++)
		{
			_auraSombra[l] = new AnimatedSprite2D
			{
				Name = $"AuraSombra{l}",
				SpriteFrames = Sprite.SpriteFrames,
				Material = NeonSilhouette.CreateMaterial(Violeta, 1.6f),
				ZIndex = -1,
			};
			Visual.AddChild(_auraSombra[l]);
			Visual.MoveChild(_auraSombra[l], 0);
		}
		_luzSombra = new PointLight2D
		{
			Name = "LuzSombra",
			Texture = GD.Load<Texture2D>("res://resources/lighting/PointLightGradient.tres"),
			Color = Violeta,
			Energy = 0f,
			TextureScale = 2.4f,
			Position = new Vector2(0f, -60f),
		};
		AddChild(_luzSombra);
		_luzSombra.CreateTween().TweenProperty(_luzSombra, "energy", 0.9f, 0.6f);
		ShadowInk.Attach(this);
	}

	public override void _Process(double delta)
	{
		if (_auraSombra is null || Sprite is null)
			return;
		_auraT += (float)delta;
		float r = 1f + 0.35f * Mathf.Sin(_auraT * 6f) + 0.12f * Mathf.Sin(_auraT * 19f);
		float pies = 60f * Sprite.Scale.Y;
		for (int l = 0; l < _auraSombra.Length; l++)
		{
			float k = 1f + AuraCrece[l] * r * _auraFuerza;
			var a = _auraSombra[l];
			a.Animation = Sprite.Animation;
			a.Frame = Sprite.Frame;
			a.Offset = Sprite.Offset;
			a.Scale = Sprite.Scale * k;
			a.Position = Sprite.Position - new Vector2(0f, pies * (k - 1f));
			a.Modulate = new Color(1f, 1f, 1f, Mathf.Min(1f, AuraAlfa[l] * (0.8f + 0.2f * r) * Mathf.Min(_auraFuerza, 2.2f)));
		}
		if (IsInstanceValid(_luzSombra))
			_luzSombra.TextureScale = 2.2f + 0.25f * _auraFuerza;
	}

	private void TerminarFase2()
	{
		_muerto = true;
		_enTrance = false;
		_coraza = false;
		_cansado = false;
		_rombos = 0;
		DibujarRombos();
		LimpiarSombras();
		if (_apagado)
			Apagar(false);
		if (IsInstanceValid(_charco))
			_charco.QueueFree();
		CollisionLayer = _capaCuerpo;
		Stats.IncomingHitInterceptor = null;
		if (Sprite is not null)
			Sprite.Offset = Vector2.Zero;
		if (_auraSombra is not null)
			foreach (var a in _auraSombra)
				a.CreateTween().TweenProperty(a, "self_modulate:a", 0f, 1.2f);
		_luzSombra?.CreateTween().TweenProperty(_luzSombra, "energy", 0f, 1.5f);
	}
}
