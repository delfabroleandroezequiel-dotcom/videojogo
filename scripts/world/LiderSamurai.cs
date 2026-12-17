using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Metroidvania.Items;
using Metroidvania.Player;
using Metroidvania.Save;
using Metroidvania.Shared;

namespace Metroidvania.World;

// The bandit leader, the red-haired samurai of MinaN13 (the zone's main boss). User's direction
// (2026-12-11): the first phase copies a lot from Eigong (Nine Sols); the second, bestial one takes
// Kenshin as reference — replaced (2026-12-16) by the shadow phase in LiderSamuraiFase2.cs. Built 2026-12-15 from the Eigong
// analysis in Referencias/Eigong/Moveset_Eigong.md, adapted to our kit (parry-only defence, roll,
// dash, single jump ~89 px):
//  * The fight is REACTIVE, like Eigong's: almost everything is parried, and the real damage goes in
//    at fixed openings (when she cuts through you, after the orb, after the red dive, the pause).
//  * WHITE = can be parried. RED = can't (a red cross flashes on the tell): jump it or dodge it.
//  * Sellos (Eigong's internal damage + talisman): every parried hit plants a seal on her (up to
//    SelloMax). The next hit the player lands detonates them all for extra damage; 3+ stagger her.
//  * Three stretches of the health bar, each adding moves (Eigong's three phases):
//      100-66 %  high stance (delayed long cuts), low stance (quick cuts), the sliding iai with the
//                late red cuts, the red talisman dive (P1: always followed by the iai), the red orb.
//      66-33 %   + the four waves (red, white, white, red / variant red, white, white + iai) and the
//                talisman with rising cuts and a column of red fire.
//      33-0 %    + she vanishes and cuts the whole screen (white, white, red), then dives; after
//                that combo she always stops to breathe (the heal window).
// Its own class (boss-uniqueness rule). Effects procedural (neon rule).
public partial class LiderSamurai : Enemy
{
	[ExportGroup("Escena")]
	[Export] public float SpriteScale = 1.2f;
	[Export] public AudioStream BossMusic;
	// Phase 2's own track (Suno, pending): when empty, the phase-1 theme comes back after the laugh.
	[Export] public AudioStream BossMusicFase2;
	// Testing aid (debug builds): a Mov name ("Rafaga", "Iai"...) makes him use only that move.
	[Export] public string MovimientoForzado = "";
	[Export] public float MusicVolumeDb = -6f;
	// "Rite of the Black Altar" (Suno, by the author): organ-and-choir intro, the full theme comes in
	// around 0:38.6, so a loop goes back there instead of replaying the intro.
	[Export] public float MusicLoopOffset = 38.6f;
	// Entrance (lines approved by the author, 2026-12-15; Cinematicas.md EntradaLiderSamurai): he
	// executes a captive miner in front of you, then turns. Seen once; after that, two lines and fight.
	[Export] public string EntranceCinematicId = "cine_lider_samurai_entrada";
	[Export] public string SpeakerKey = "NPC_LIDER_SAMURAI_NAME";
	[Export] public string MineroSpeakerKey = "NPC_MINERO_CAUTIVO_NAME";
	// The miner comes in two pieces (head cut out of the PixelLab sprite) so the head can fly.
	[Export] public Texture2D MineroCuerpo = GD.Load<Texture2D>("res://assets/external/Chars/PixelLab/JefesMina/MineroCautivo/minero_cuerpo.png");
	[Export] public Texture2D MineroCabeza = GD.Load<Texture2D>("res://assets/external/Chars/PixelLab/JefesMina/MineroCautivo/minero_cabeza.png");
	// His arena (author, 2026-12-15): corpse piles and heads on pikes around him, and the room
	// bleeds red when the fight starts. Spawned around him so any room he stands in gets it.
	[Export] public bool DecorarArena = true;
	[Export] public Texture2D[] PilasCadaveres =
	{
		GD.Load<Texture2D>("res://assets/external/Chars/PixelLab/JefesMina/ArenaSamurai/pila_cadaveres_1.png"),
		GD.Load<Texture2D>("res://assets/external/Chars/PixelLab/JefesMina/ArenaSamurai/pila_cadaveres_2.png"),
	};
	[Export] public Texture2D PicaCabeza = GD.Load<Texture2D>("res://assets/external/Chars/PixelLab/JefesMina/ArenaSamurai/pica_cabeza.png");
	[Export] public Color TinteRojo = new(1f, 0.7f, 0.68f, 1f);
	[Export] public Color LuzArenaColor = new(1f, 0.55f, 0.42f, 1f);
	[Export] public float LuzArenaEnergia = 0.7f;
	[Export] public float LuzArenaEscala = 4f;
	// What he drops: the silver bracelet, the minor relic that wakes the player's shadow.
	[Export] public Item ReliquiaDrop = GD.Load<Item>("res://resources/items/pulsera_plata.tres");
	[Export] public PackedScene PickupScene = GD.Load<PackedScene>("res://scenes/world/ItemPickup.tscn");
	// Seconds between barks so he never talks over himself.
	[Export] public float BarkCooldown = 8f;
	[Export] public float StartRange = 520f;
	[Export] public float AwakeDetectionRange = 3000f;
	[Export] public float EngageDistance = 115f;
	// Prints every decision to the output.
	[Export] public bool DebugAI;

	[ExportGroup("Colores")]
	[Export] public Color Blanco = new(0.78f, 0.88f, 1f, 1f);
	[Export] public Color Rojo = new(1f, 0.12f, 0.2f, 1f);

	[ExportGroup("Ritmo")]
	[Export] public float CooldownBase = 0.55f;
	// Eigong's delays: the high-stance tell lasts a random time, and holds while your parry is open
	// (up to this much more), so a panic parry is punished by the 0.35 s lockout.
	[Export] public float RetrasoMin = 0.3f;
	[Export] public float RetrasoMax = 0.85f;
	[Export] public float SostenerContraParry = 0.45f;

	[ExportGroup("Daño (× AttackPower)")]
	[Export] public float TajoDanio = 1f;
	[Export] public float RafagaDanio = 0.7f;
	[Export] public float IaiDanio = 1.1f;
	[Export] public float CorteTardioDanio = 1f;
	[Export] public float CaidaDanio = 1.4f;
	[Export] public float OrbeDanio = 1.1f;
	[Export] public float OndaDanio = 0.9f;
	[Export] public float ColumnaDanio = 1.2f;
	[Export] public float PantallaDanio = 1f;

	[ExportGroup("Sellos")]
	[Export] public int SelloMax = 5;
	[Export] public int SelloDanio = 9;
	[Export] public int SellosParaTambalear = 3;
	[Export] public float TambaleoSegundos = 1.1f;

	[ExportGroup("Tramos de vida")]
	[Export(PropertyHint.Range, "0,1")] public float Tramo2 = 0.66f;
	[Export(PropertyHint.Range, "0,1")] public float Tramo3 = 0.33f;
	// Wave heights. Red ones sit on the floor and must stay under the ~89 px single jump.
	[Export] public float AltoOndaRoja = 62f;
	[Export] public float AltoOndaBlanca = 74f;
	[Export] public float PantallaCooldown = 14f;

	private enum Mov { TajoAlto, Rafaga, Iai, Talisman, Orbe, Ondas, Ascendente, Pantalla, Clones, PasoSombra, Apagon }

	private Hitbox _hoja;
	private RectangleShape2D _hojaForma;
	private MusicCrossfader _music;
	private readonly RandomNumberGenerator _rng = new();
	private bool _peleando;
	private bool _busy;
	private float _cooldown;
	private int _abortSerial;
	private int _tramo;
	private int _tramoAnunciado;
	private float _pantallaCd;
	private float _pisoY;
	private Mov? _ultimo;
	private Mov? _anteultimo;
	private int _sellos;
	private Node2D _sellosVisual;
	private bool _detonando;
	private int _vidaPrevia;
	private bool _airborne;
	// A lunge in progress (Embestida): applied by the busy physics branch, one move per frame.
	private float _empujeVel;
	private float _empujeT;
	private bool _entrando;
	private Node2D _minero;
	private Sprite2D _mineroCabeza;
	private CanvasModulate _tinte;
	private Color _tinteOriginal = Colors.White;
	private float _barkCd;
	private Stats _statsJugador;
	// His tally of the dead. The miner is 41; every time Delfrad dies here he counts one more. Lives
	// for the session (a death reloads the room, the class remembers).
	private static int _cuenta = 41;

	public override void _Ready()
	{
		base._Ready();
		if (IsQueuedForRemoval)
			return;
		_rng.Randomize();
		_hojaForma = new RectangleShape2D { Size = new Vector2(80f, 90f) };
		_hoja = new Hitbox { Name = "KatanaHitbox", CollisionLayer = 0, CollisionMask = 2 };
		_hoja.AddChild(new CollisionShape2D { Name = "CollisionShape2D", Shape = _hojaForma, Disabled = true });
		_hoja.KnockbackForce = 230f;
		AddChild(_hoja);
		// Bosses are never executed; parries feed the seals instead (RegisterParried).
		ParriesToStun = 0;
		_sellosVisual = new Node2D { Name = "Sellos", Position = new Vector2(0f, -100f), ZIndex = 4 };
		AddChild(_sellosVisual);
		_vidaPrevia = Stats.CurrentHealth;
		Stats.HitTaken += _ => AlRecibirGolpe();
		PrepararFase2();
		Stats.ExternalInvulnerable = true;
		Sprite?.Play("idle");
		Visual.AddChild(new Marker2D { Name = "FocoCara", Position = new Vector2(6f, -78f) });
		Visual.AddChild(new Marker2D { Name = "FocoCuerpo", Position = new Vector2(0f, -44f) });
		bool vista = !string.IsNullOrEmpty(EntranceCinematicId) && SaveManager.Instance.IsCutscenePlayed(EntranceCinematicId);
		if (!vista && MineroCuerpo is not null && MineroCabeza is not null)
		{
			// The captive kneels in front of him, facing him; he has his back to the way in.
			_minero = new Node2D { Name = "MineroCautivo", Position = new Vector2(56f, 0f), Scale = new Vector2(SpriteScale, SpriteScale) };
			_minero.AddChild(PiezaMinero(MineroCuerpo, "Cuerpo"));
			_mineroCabeza = PiezaMinero(MineroCabeza, "Cabeza");
			_minero.AddChild(_mineroCabeza);
			AddChild(_minero);
		}
		_pisoY = GlobalPosition.Y;
		if (DecorarArena)
			CallDeferred(MethodName.Decorar);
	}

	private static Sprite2D PiezaMinero(Texture2D textura, string nombre) => new()
	{
		Name = nombre,
		Texture = textura,
		Centered = false,
		Offset = new Vector2(-32f, -64f),
		TextureFilter = TextureFilterEnum.Nearest,
	};

	// Corpse piles and pikes with heads, behind everyone, feet on the floor, left and right of him.
	private void Decorar()
	{
		if (GetParent() is not Node sala)
			return;
		var deco = new Node2D { Name = "ArenaSamurai", ZIndex = -2 };
		sala.AddChild(deco);
		deco.GlobalPosition = GlobalPosition;
		void Poner(Texture2D tex, float x, bool espejo, float escala)
		{
			if (tex is null)
				return;
			deco.AddChild(new Sprite2D
			{
				Texture = tex,
				Centered = false,
				// Feet: the image's lowest opaque pixel (measured, the PNGs have empty rows below)
				// sits a pixel into the floor.
				Offset = new Vector2(-tex.GetWidth() / 2f, -FondoOpaco(tex) + 1f),
				Position = new Vector2(x, 0f),
				Scale = new Vector2(espejo ? -escala : escala, escala),
				TextureFilter = TextureFilterEnum.Nearest,
			});
		}
		Poner(PilasCadaveres.Length > 0 ? PilasCadaveres[0] : null, 250f, false, SpriteScale);
		Poner(PilasCadaveres.Length > 1 ? PilasCadaveres[1] : null, -330f, true, SpriteScale);
		Poner(PilasCadaveres.Length > 0 ? PilasCadaveres[0] : null, -560f, true, SpriteScale * 0.9f);
		Poner(PicaCabeza, 150f, false, SpriteScale);
		Poner(PicaCabeza, 400f, true, SpriteScale * 1.05f);
		Poner(PicaCabeza, -200f, true, SpriteScale);
		Poner(PicaCabeza, -460f, false, SpriteScale * 0.95f);

		// His own light: dark mine rooms (CanvasModulate near black) would hide him and his trophies.
		// A dim ember glow around him and a small one low on each pike. Toned down 2026-12-16 (author:
		// the arena looked far brighter than the other mine rooms): it only picks out him and the
		// pikes, the rest of the arena stays in the mine's half-dark.
		var textura = GD.Load<Texture2D>("res://resources/lighting/PointLightGradient.tres");
		deco.AddChild(new PointLight2D
		{
			Name = "LuzArena", Texture = textura, Color = LuzArenaColor, Energy = LuzArenaEnergia,
			TextureScale = LuzArenaEscala, Position = new Vector2(0f, -110f),
		});
		foreach (float x in new[] { 150f, 400f, -200f, -460f })
			deco.AddChild(new PointLight2D
			{
				Texture = textura, Color = LuzArenaColor, Energy = LuzArenaEnergia * 0.9f,
				TextureScale = 0.75f, Position = new Vector2(x, -95f),
			});
	}

	private static float FondoOpaco(Texture2D tex)
	{
		Image img = tex.GetImage();
		return img is null ? tex.GetHeight() : img.GetUsedRect().End.Y;
	}

	// The room goes red as the fight starts (the scene's CanvasModulate, or one of our own).
	private void TintarSala(bool rojo)
	{
		if (!IsInstanceValid(_tinte))
		{
			foreach (Node n in GetTree().CurrentScene?.FindChildren("*", "CanvasModulate", true, false) ?? new Godot.Collections.Array<Node>())
			{
				_tinte = (CanvasModulate)n;
				break;
			}
			if (!IsInstanceValid(_tinte))
			{
				_tinte = new CanvasModulate { Name = "TinteSamurai", Color = Colors.White };
				GetTree().CurrentScene?.AddChild(_tinte);
			}
			_tinteOriginal = _tinte.Color;
		}
		Color destino = rojo ? _tinteOriginal * TinteRojo : _tinteOriginal;
		_tinte.CreateTween().TweenProperty(_tinte, "color", destino, rojo ? 1.6f : 3f);
	}

	public override void _ExitTree()
	{
		if (IsInstanceValid(_statsJugador))
		{
			_statsJugador.HitTaken -= AlGolpearJugador;
			_statsJugador.Died -= AlMorirJugador;
		}
		base._ExitTree();
	}

	// ── Voice ───────
	// Phase 1 he is calm, cold, in control. Once his shadow takes him (phase 2) he loses it: the
	// F2 lines are screamed, raging (author, 2026-12-16: "voces agresivas y a los gritos en 2da").────────────────────────────────────────────────────────────────────────

	// Says a line over his head (and its voice, when the clip exists). "sombra" lines are the ones
	// where the bracelet's shadow stirs in him: violet text, and he flickers dark.
	private float Hablar(string key, bool sombra = false)
	{
		AudioStream voz = Sfx.LoadVoice(key);
		float largo = voz is not null ? (float)voz.GetLength() + 0.4f : Mathf.Max(1.8f, TranslationServer.Translate(key).ToString().Length / 15f + 0.6f);
		if (voz is not null)
			Sfx.PlayVoice(this, key, this);
		var label = FloatingSubtitle.Show(this, key, largo, 118f);
		if (sombra)
		{
			label?.AddThemeColorOverride("font_color", new Color(0.8f, 0.58f, 1f));
			if (Sprite is not null)
			{
				Tween t = Sprite.CreateTween();
				t.TweenProperty(Sprite, "self_modulate", new Color(0.35f, 0.2f, 0.5f), 0.12f);
				t.TweenProperty(Sprite, "self_modulate", Colors.White, 0.5f).SetDelay(largo * 0.6f);
			}
		}
		return largo;
	}

	private void Bark(string key, bool sombra = false)
	{
		if (_barkCd > 0f || !_peleando)
			return;
		_barkCd = BarkCooldown;
		Hablar(key, sombra);
	}

	private void AlGolpearJugador(bool _)
	{
		if (_rng.Randf() < 0.45f)
			Bark(_fase2
				? (_rng.Randf() < 0.5f ? "BARK_SAMURAI_F2_BURLA_1" : "BARK_SAMURAI_F2_BURLA_2")
				: (_rng.Randf() < 0.5f ? "BARK_SAMURAI_BURLA_1" : "BARK_SAMURAI_BURLA_2"), _fase2);
	}

	// Delfrad goes into the count.
	private void AlMorirJugador()
	{
		_cuenta++;
		_barkCd = 0f;
		Hablar(_cuenta <= 50 ? $"BARK_SAMURAI_CUENTA_{_cuenta}" : "BARK_SAMURAI_OTRO");
	}

	// ── Entrance ────────────────────────────────────────────────────────────────────────────

	private async Task Entrada(Metroidvania.Player.Player player)
	{
		_entrando = true;
		bool vista = !string.IsNullOrEmpty(EntranceCinematicId) && SaveManager.Instance.IsCutscenePlayed(EntranceCinematicId);
		float lado = Mathf.Sign(player.GlobalPosition.X - GlobalPosition.X);
		if (lado == 0f)
			lado = -1f;
		if (vista || !IsInstanceValid(_minero))
		{
			// Back after dying: he turns, one line, fight.
			FaceTowardsPlayer();
			IniciarMusica();
			Empezar(mostrarNombre: false);
			_barkCd = 0f;
			Bark("CIN_SAMURAI_3");
			return;
		}
		// Back to the player, the miner on the far side, facing him.
		FacingRight = lado < 0f;
		Visual.Scale = new Vector2(FacingRight ? 1 : -1, 1);
		_minero.Position = new Vector2(-lado * 56f, 0f);
		// The sprite faces left; mirrored when he kneels on the left.
		_minero.Scale = new Vector2(lado > 0f ? -SpriteScale : SpriteScale, SpriteScale);

		var escena = new Cinematic { Name = "EntradaLiderSamurai", PlayOnce = true, PersistenceId = EntranceCinematicId };
		AddChild(escena);
		NodePath cara = escena.GetPathTo(Visual.GetNode("FocoCara"));
		NodePath cuerpo = escena.GetPathTo(Visual.GetNode("FocoCuerpo"));
		NodePath minero = escena.GetPathTo(_minero);
		// Wide: the room, the kneeling man, the back of the one who owns him.
		escena.Steps.Add(new StepCamera { Target = cuerpo, Weight = 0.5f, Zoom = 0.9f, WaitSeconds = 1.2f });
		escena.Steps.Add(new StepMove { TargetX = GlobalPosition.X + lado * 230f, Speed = 80f });
		escena.Steps.Add(new StepCamera { Target = minero, Weight = 0.5f, Zoom = 1.25f, WaitSeconds = 0.5f });
		escena.Steps.Add(new StepSay { SpeakerKeys = new[] { MineroSpeakerKey }, LineKeys = new[] { "CIN_SAMURAI_MINERO" } });
		// He doesn't turn around.
		escena.Steps.Add(new StepSay { SpeakerKeys = new[] { SpeakerKey }, LineKeys = new[] { "CIN_SAMURAI_1" }, ExtraPauses = new[] { 0.4f } });
		escena.Steps.Add(new StepCode { Action = MatarMinero });
		escena.Steps.Add(new StepWait { Seconds = 1.5f });
		escena.Steps.Add(new StepSay { SpeakerKeys = new[] { SpeakerKey }, LineKeys = new[] { "CIN_SAMURAI_2" }, ExtraPauses = new[] { 0.8f } });
		// Now he turns. Close-up.
		escena.Steps.Add(new StepCode { Action = () => { FaceTowardsPlayer(); return Task.CompletedTask; } });
		escena.Steps.Add(new StepCamera { Target = cara, Weight = 1f, Zoom = 1.6f, WaitSeconds = 0.6f });
		escena.Steps.Add(new StepSay { SpeakerKeys = new[] { SpeakerKey }, LineKeys = new[] { "CIN_SAMURAI_3" }, ExtraPauses = new[] { 0.6f } });
		// The organ comes in before the draw.
		escena.Steps.Add(new StepCode { Action = () => { IniciarMusica(); return Task.CompletedTask; } });
		escena.Steps.Add(new StepCamera { Target = cara, Weight = 0.5f, Zoom = 1.15f, WaitSeconds = 0.4f });
		escena.Steps.Add(new StepCode { Action = () => { VozDoble(); return Task.CompletedTask; } });
		escena.Steps.Add(new StepSay { SpeakerKeys = new[] { SpeakerKey }, LineKeys = new[] { "CIN_SAMURAI_4" } });
		escena.Steps.Add(new StepCode { Action = () => { Empezar(mostrarNombre: true); return Task.CompletedTask; } });
		escena.Steps.Add(new StepCamera { WaitSeconds = 0.4f });
		await escena.Play();
		if (IsInstanceValid(escena))
			escena.QueueFree();
		// Skipped: the miner is still dead and the fight still starts.
		if (IsInstanceValid(_minero))
			_minero.QueueFree();
		IniciarMusica();
		Empezar(mostrarNombre: true);
	}

	// One cut he doesn't even look at: a white flash at the neck, the head flies off spinning and
	// rolls on the floor, blood spouts from the stump, and the body kneels a moment before it tips
	// over. Body and head stay in the room.
	private async Task MatarMinero()
	{
		if (!IsInstanceValid(_minero) || !IsInstanceValid(_mineroCabeza))
			return;
		float espejo = Mathf.Sign(_minero.Scale.X);
		// Neck in the sprite: (19, 31) on the 64 px canvas, feet at (32, 64).
		Vector2 cuello = _minero.GlobalPosition + new Vector2((19f - 32f) * espejo, 31f - 64f) * SpriteScale;
		// The head flies away from him.
		float lejos = Mathf.Sign(_minero.GlobalPosition.X - GlobalPosition.X);
		MostrarCuadro("tajo_alto", 10);
		var tajo = LineaNeon(new[] { cuello + new Vector2(-46f * lejos, -6f), cuello + new Vector2(46f * lejos, 4f) }, Blanco, 5f, 1f);
		Desvanecer(tajo, 0.25f);
		Sfx.PlayAt(this, "Combat/Sword", "Sword Attack", 2000f);
		Luz(cuello, Rojo, 2.2f, 0.4f);
		Particulas(cuello, new Color(0.75f, 0.04f, 0.07f), 34, 190f, 0.8f);

		Node sala = GetParent();
		Vector2 cabezaPos = _mineroCabeza.GlobalPosition;
		_mineroCabeza.Reparent(sala);
		_mineroCabeza.GlobalPosition = cabezaPos;
		_mineroCabeza.ZIndex = 3;
		var fuente = Chorro(cuello);
		_ = VolarCabeza(_mineroCabeza, new Vector2(lejos * 170f, -330f));

		await Esperar(0.55f);
		Sprite?.Play("idle");
		// The body holds, kneeling, then tips forward onto the floor.
		await Esperar(0.5f);
		if (IsInstanceValid(fuente))
			fuente.Emitting = false;
		if (!IsInstanceValid(_minero))
			return;
		Tween caer = _minero.CreateTween();
		caer.TweenProperty(_minero, "rotation", lejos * 1.45f, 0.5f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
		caer.TweenProperty(_minero, "modulate", new Color(0.62f, 0.55f, 0.55f), 0.6f);
		// Off him: the body stays in the room after he moves.
		_minero.Reparent(sala);
		_minero.ZIndex = -1;
	}

	// Blood spouting from the neck for a moment, falling with gravity.
	private CpuParticles2D Chorro(Vector2 en)
	{
		var chorro = new CpuParticles2D
		{
			Amount = 40,
			Lifetime = 0.7f,
			Direction = Vector2.Up,
			Spread = 22f,
			InitialVelocityMin = 120f,
			InitialVelocityMax = 230f,
			Gravity = new Vector2(0f, 700f),
			Texture = GD.Load<Texture2D>("res://resources/particles/SoftDotGradient.tres"),
			ScaleAmountMin = 0.05f,
			ScaleAmountMax = 0.11f,
			Color = new Color(0.6f, 0.02f, 0.05f),
			ZIndex = 4,
		};
		GetParent()?.AddChild(chorro);
		chorro.GlobalPosition = en;
		chorro.Emitting = true;
		GetTree().CreateTimer(3f, false).Timeout += () => { if (IsInstanceValid(chorro)) chorro.QueueFree(); };
		return chorro;
	}

	// The head arcs up, spinning, drips as it goes, lands, bounces once and rolls to a stop.
	private async Task VolarCabeza(Sprite2D cabeza, Vector2 velocidad)
	{
		var goteo = new CpuParticles2D
		{
			Amount = 16,
			Lifetime = 0.5f,
			LocalCoords = false,
			Gravity = new Vector2(0f, 600f),
			Texture = GD.Load<Texture2D>("res://resources/particles/SoftDotGradient.tres"),
			ScaleAmountMin = 0.04f,
			ScaleAmountMax = 0.07f,
			Color = new Color(0.6f, 0.02f, 0.05f),
			Position = new Vector2(19f, 31f) - new Vector2(32f, 64f),
		};
		cabeza.AddChild(goteo);
		goteo.Emitting = true;
		// The sprite's pivot is the miner's feet; turn it around the head itself.
		Vector2 centro = new Vector2(20f, 26f) - new Vector2(32f, 64f);
		cabeza.Offset -= centro;
		cabeza.Position += centro * cabeza.Scale;
		float giro = Mathf.Sign(velocidad.X) * 13f;
		int botes = 0;
		while (IsInstanceValid(cabeza))
		{
			await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
			if (!IsInstanceValid(cabeza))
				return;
			float dt = (float)GetPhysicsProcessDeltaTime();
			velocidad.Y += 900f * dt;
			cabeza.GlobalPosition += velocidad * dt;
			cabeza.Rotation += giro * dt;
			float suelo = _pisoY - 5f;
			if (cabeza.GlobalPosition.Y >= suelo && velocidad.Y > 0f)
			{
				cabeza.GlobalPosition = new Vector2(cabeza.GlobalPosition.X, suelo);
				Particulas(cabeza.GlobalPosition, new Color(0.55f, 0.03f, 0.05f), 10, 60f, 0.5f);
				if (botes++ >= 1)
					break;
				velocidad = new Vector2(velocidad.X * 0.45f, -velocidad.Y * 0.3f);
				giro *= 0.5f;
			}
		}
		goteo.Emitting = false;
		// A short roll to a stop.
		float v = velocidad.X * 0.4f;
		while (IsInstanceValid(cabeza) && Mathf.Abs(v) > 4f)
		{
			await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
			float dt = (float)GetPhysicsProcessDeltaTime();
			cabeza.GlobalPosition += new Vector2(v * dt, 0f);
			cabeza.Rotation += v * dt / 6f;
			v = Mathf.MoveToward(v, 0f, 260f * dt);
		}
	}

	// His shadow stirs as he names it: he darkens for a breath.
	private void VozDoble()
	{
		if (Sprite is null)
			return;
		Tween t = Sprite.CreateTween();
		t.TweenProperty(Sprite, "self_modulate", new Color(0.35f, 0.2f, 0.5f), 0.15f);
		t.TweenProperty(Sprite, "self_modulate", Colors.White, 0.8f).SetDelay(1.6f);
		Particulas(GlobalPosition + new Vector2(0f, -50f), new Color(0.6f, 0.35f, 1f), 18, 70f, 0.8f);
	}

	private void IniciarMusica()
	{
		if (BossMusic is null || _music is not null)
			return;
		if (BossMusic is AudioStreamMP3 mp3)
		{
			mp3.Loop = true;
			mp3.LoopOffset = MusicLoopOffset;
		}
		_music = new MusicCrossfader { Name = "MusicaJefe", VolumeDb = MusicVolumeDb };
		AddChild(_music);
		_music.Play(BossMusic, 0.6f);
	}

	protected override bool IsDefeated() => SaveManager.Instance.IsBossDefeated(PersistenceId);
	protected override bool ContactDamageEnabled => false;
	protected override bool CanTurnToFacePlayer => _peleando && !_busy;
	protected override bool CanChase => _peleando && !_busy;

	// ── Start ───────────────────────────────────────────────────────────────────────────────

	private void Empezar(bool mostrarNombre)
	{
		if (_peleando)
			return;
		_peleando = true;
		_pisoY = GlobalPosition.Y;
		AddToGroup("boss");
		DetectionRange = AwakeDetectionRange;
		Stats.ExternalInvulnerable = false;
		if (mostrarNombre && !string.IsNullOrEmpty(BossNameKey))
			Metroidvania.UI.ZoneTitle.Instance?.Show(TranslationServer.Translate(BossNameKey));
		IniciarMusica();
		TintarSala(true);
		if (PlayerReads.Find(this)?.GetNodeOrNull<Stats>("Stats") is { } stats)
		{
			_statsJugador = stats;
			stats.HitTaken += AlGolpearJugador;
			stats.Died += AlMorirJugador;
		}
		_pantallaCd = PantallaCooldown * 0.5f;
		_cooldown = 0.9f;
		_busy = false;
		// The opening flourish: the sword glints.
		Destello(PuntoHoja(new Vector2(20f, -50f)), Blanco, 0.5f, 1.2f);
		Sfx.PlayAt(this, "Combat/Sword", "Sword Unsheath", 2000f);
	}

	// ── AI ──────────────────────────────────────────────────────────────────────────────────

	public override void _PhysicsProcess(double delta)
	{
		if (IsQueuedForRemoval)
			return;
		float dt = (float)delta;
		_cooldown -= dt;
		_barkCd -= dt;
		_pantallaCd -= dt;
		ProcesarFase2(dt);
		if (_busy)
		{
			if (_airborne)
				return; // the move drives the body itself
			Vector2 v = Velocity;
			if (_empujeT > 0f && CanStepTo(Mathf.Sign(_empujeVel)))
			{
				_empujeT -= dt;
				v.X = _empujeVel;
			}
			else
			{
				_empujeT = 0f;
				v.X = Mathf.MoveToward(v.X, 0f, 2600f * dt);
			}
			v.Y = IsOnFloor() && v.Y >= 0f ? 0f : v.Y + Gravity * dt;
			Velocity = v;
			MoveAndSlide();
			return;
		}
		base._PhysicsProcess(delta);
		var player = PlayerReads.Find(this);
		if (player is null)
			return;
		if (!_peleando)
		{
			if (!_entrando && PlayerDetected && Mathf.Abs(player.GlobalPosition.X - GlobalPosition.X) <= StartRange && IsOnFloor())
				_ = Entrada(player);
			return;
		}
		if (!IsOnFloor() || _cooldown > 0f)
			return;
		ActualizarTramo();
		Mov elegido = Decidir(player);
		// Testing aid: one move on repeat, to look at it alone (debug builds only).
		if (!string.IsNullOrEmpty(MovimientoForzado) && OS.IsDebugBuild() && System.Enum.TryParse(MovimientoForzado, out Mov forzado))
			elegido = forzado;
		_ = Ejecutar(elegido, player);
	}

	private void ActualizarTramo()
	{
		if (_fase2)
		{
			_tramo = 2;
			return;
		}
		float f = Stats.CurrentHealth / (float)Mathf.Max(1, Stats.MaxHealth);
		_tramo = f > Tramo2 ? 0 : f > Tramo3 ? 1 : 2;
	}

	// Score-based pick: distance, player in the air, healing, last moves. The first move of a new
	// stretch is fixed (Eigong opens phase 2 with the waves and phase 3 with the screen cuts).
	private Mov Decidir(Metroidvania.Player.Player player)
	{
		if (_tramo > _tramoAnunciado)
		{
			_tramoAnunciado = _tramo;
			_barkCd = 0f;
			if (_tramo == 1)
			{
				Bark("BARK_SAMURAI_TRAMO2");
				GetTree().CreateTimer(2.2f, false).Timeout += () =>
				{
					if (IsInstanceValid(this) && _peleando)
						Hablar("BARK_SAMURAI_TRAMO2_B");
				};
			}
			else
				Bark("BARK_SAMURAI_TRAMO3");
			return _tramo == 1 ? Mov.Ondas : Mov.Pantalla;
		}
		float dist = Mathf.Abs(player.GlobalPosition.X - GlobalPosition.X);
		bool aire = !player.IsOnFloor();
		var puntos = new Dictionary<Mov, float>
		{
			[Mov.TajoAlto] = dist < 150f ? 2.2f : 0.2f,
			[Mov.Rafaga] = dist < 130f ? 2.0f : 0f,
			[Mov.Iai] = dist is > 120f and < 520f ? 1.8f : 0.6f,
			[Mov.Talisman] = dist > 160f ? 1.7f : 0.9f,
			[Mov.Orbe] = dist > 100f ? 1.6f : 0.9f,
		};
		if (_tramo >= 1)
		{
			puntos[Mov.Ondas] = dist > 200f ? 2.0f : 0.8f;
			puntos[Mov.Ascendente] = aire ? 2.6f : 1.6f;
		}
		if (_tramo >= 2 && _pantallaCd <= 0f)
			puntos[Mov.Pantalla] = 2.4f;
		SumarMovimientosSombra(puntos, dist);
		// Healing: the iai punishes it from anywhere.
		if (player.IsHealing)
			puntos[Mov.Iai] += 3f;
		// Too close and in the air: she answers up.
		if (aire && dist < 150f)
			puntos[Mov.TajoAlto] += 0.6f;
		Mov mejor = Mov.TajoAlto;
		float max = float.MinValue;
		foreach (var (m, p) in puntos)
		{
			float s = p + _rng.RandfRange(0f, 0.9f);
			if (m == _ultimo)
				s -= 1.4f;
			else if (m == _anteultimo)
				s -= 0.5f;
			if (s > max)
			{
				max = s;
				mejor = m;
			}
		}
		if (DebugAI)
			GD.Print($"[Samurai] tramo {_tramo} dist {dist:0} aire {aire} -> {mejor} (sellos {_sellos})");
		return mejor;
	}

	private async Task Ejecutar(Mov m, Metroidvania.Player.Player player)
	{
		_busy = true;
		_anteultimo = _ultimo;
		_ultimo = m;
		int serial = _abortSerial;
		float descanso = CooldownBase;
		switch (m)
		{
			case Mov.TajoAlto:
				await TajoAlto(true);
				break;
			case Mov.Rafaga:
				await RafagaBaja();
				break;
			case Mov.Iai:
				await Iai(player);
				break;
			case Mov.Talisman:
				if (await TalismanRojo(player, _tramo == 0 ? 1 : _rng.RandiRange(1, 2)) && _tramo == 0 && serial == _abortSerial)
					await Iai(player); // Eigong P1: the red dive always comes with the sliding cut
				break;
			case Mov.Orbe:
				await OrbeRojo(player);
				break;
			case Mov.Ondas:
				await CuatroOndas(player, _rng.Randf() < 0.4f);
				break;
			case Mov.Ascendente:
				await TalismanAscendente(player);
				break;
			case Mov.Pantalla:
				_pantallaCd = PantallaCooldown;
				await CortesDePantalla(player);
				descanso = 1.6f; // the guide: after this combo she always stops (heal window)
				break;
			case Mov.Clones:
			case Mov.PasoSombra:
			case Mov.Apagon:
				await EjecutarSombra(m, player);
				break;
		}
		if (serial != _abortSerial || !IsInstanceValid(this) || IsQueuedForRemoval)
			return;
		Volver(descanso);
	}

	private void Volver(float descanso)
	{
		_airborne = false;
		_hoja.Deactivate();
		Sprite?.Play("idle");
		if (Sprite is not null)
			Sprite.SelfModulate = Colors.White;
		_cooldown = descanso;
		_busy = false;
	}

	protected override float ComputeMoveX(Node2D player, float distanceX, float currentVelocityX, double delta)
	{
		if (_busy || !_peleando)
			return 0f;
		float toward = Mathf.Sign(distanceX);
		// She lets you come to her (the guide: "don't be aggressive, react"): walks in slowly.
		if (Mathf.Abs(distanceX) > EngageDistance && CanStepTo(toward))
			return toward * MoveSpeed;
		return Mathf.MoveToward(currentVelocityX, 0f, MoveSpeed);
	}

	protected override void UpdateAnimation(Vector2 velocity)
	{
		if (Sprite is null || _busy)
			return;
		string anim = Mathf.Abs(velocity.X) > 5f ? "walk" : "idle";
		if (Sprite.Animation != anim)
			Sprite.Play(anim);
	}

	// ── 1. High stance: long delayed cuts ───────────────────────────────────────────────────

	// Sword up (the read), a random wait that holds while your parry is open, then a lunge and one
	// long diagonal cut. Sometimes the lunge carries her right through you: the opening, she's left
	// facing away. Half the time a second, shorter stance follows.
	private async Task<bool> TajoAlto(bool puedeSeguir)
	{
		FaceTowardsPlayer();
		if (!await PlayFrames("tajo_alto", 0, 2, 12f))
			return false;
		Destello(PuntoHoja(new Vector2(4f, -100f)), Blanco, 0.35f, 0.9f);
		Brillo(Blanco, 0.5f);
		float espera = _rng.RandfRange(RetrasoMin, RetrasoMax);
		if (!await SostenerPostura("tajo_alto", 3, 8, espera))
			return false;
		var player = PlayerReads.Find(this);
		float dir = FacingRight ? 1f : -1f;
		bool atraviesa = player is not null && Mathf.Abs(player.GlobalPosition.X - GlobalPosition.X) < 110f && _rng.Randf() < 0.45f;
		Sfx.PlayAt(this, "Combat/Sword", "Sword Attack", 2000f);
		_ = Embestida(dir * (atraviesa ? 900f : 520f), atraviesa ? 0.2f : 0.12f);
		Estela(Blanco, new Vector2(10f, -60f), 74f, -110f, 40f, 0.12f);
		if (!await Golpe("tajo_alto", 9, 10, 12f, new Vector2(74f, 96f), new Vector2(40f, -48f), TajoDanio))
			return false;
		if (!await PlayFrames("tajo_alto", 11, 12, 10f))
			return false;
		if (atraviesa)
		{
			// Cut through and past you, facing away: the opening.
			if (!await Esperar(0.55f))
				return false;
			return true;
		}
		if (puedeSeguir && _rng.Randf() < 0.5f)
			return await TajoAlto(false);
		return await Esperar(0.25f);
	}

	// ── 2. Low stance: quick cuts ───────────────────────────────────────────────────────────

	// Blade to the floor, then three quick cuts ~0.3 s apart: all parry, no opening (seals, though).
	private async Task RafagaBaja()
	{
		// Three different cuts (frames redone with PixelLab 2026-12-16; the old ones and the same
		// thin arc for every hit didn't convince the author): a flat cut across the waist, a
		// whipping rising cut that ends with the katana over his head, and a heavy cut straight
		// down that leaves him crouched. Each one sweeps its own crescent (MedialunaSamurai).
		FaceTowardsPlayer();
		Destello(PuntoHoja(new Vector2(30f, -40f)), Blanco, 0.3f, 0.8f);
		Brillo(Blanco, 0.45f);
		if (!await PlayFrames("rafaga_baja", 0, 3, 13f))
			return;
		float dir = FacingRight ? 1f : -1f;

		// 1. Across the waist, back to front.
		Sfx.PlayAt(this, "Combat/Sword", "Sword Attack", 2000f);
		_ = Embestida(dir * 280f, 0.1f);
		Medialuna(new Vector2(-6f, -46f), 112f, 30f, 200f, 15f, 18f, 0.07f, 1f);
		if (!await Golpe("rafaga_baja", 4, 5, 16f, new Vector2(120f, 46f), new Vector2(46f, -44f), RafagaDanio))
			return;
		if (!await Esperar(0.12f))
			return;

		// 2. Whipped upward, from low in front to over his head.
		Sfx.PlayAt(this, "Combat/Sword", "Sword Attack", 2000f);
		_ = Embestida(dir * 220f, 0.09f);
		Medialuna(new Vector2(4f, -54f), 76f, 84f, 55f, -100f, 20f, 0.08f, 1f);
		if (!await Golpe("rafaga_baja", 7, 9, 18f, new Vector2(90f, 120f), new Vector2(34f, -70f), RafagaDanio))
			return;
		// Holds it up there a beat: the read for the last one.
		Destello(PuntoHoja(new Vector2(-10f, -138f)), Blanco, 0.2f, 0.6f);
		if (!await PlayFrames("rafaga_baja", 10, 12, 14f))
			return;

		// 3. Straight down, heavy, ends crouched.
		Sfx.PlayAt(this, "Combat/Sword", "Sword Attack", 2000f, 2f);
		_ = Embestida(dir * 200f, 0.08f);
		Medialuna(new Vector2(10f, -52f), 90f, 92f, -100f, 78f, 28f, 0.06f, 1.4f);
		if (!await Golpe("rafaga_baja", 13, 13, 14f, new Vector2(110f, 120f), new Vector2(54f, -56f), RafagaDanio * 1.2f))
			return;
		PlayerReads.Find(this)?.ShakeCamera(5f, 0.18f);
		Humo(GlobalPosition + new Vector2(dir * 70f, -6f));
		await PlayFrames("rafaga_baja", 14, 19, 11f);
	}

	// A crescent behind the blade, mirrored with his facing (MedialunaSamurai).
	private void Medialuna(Vector2 centroLocal, float radioX, float radioY, float desde, float hasta, float grosor, float barrido, float furia)
	{
		float dir = FacingRight ? 1f : -1f;
		var corte = new MedialunaSamurai
		{
			ColorCorte = Blanco,
			RadioX = radioX * SpriteScale / 1.2f,
			RadioY = radioY * SpriteScale / 1.2f,
			Desde = dir > 0f ? desde : 180f - desde,
			Hasta = dir > 0f ? hasta : 180f - hasta,
			Grosor = grosor,
			Barrido = barrido,
			Furia = furia,
		};
		GetParent()?.AddChild(corte);
		corte.GlobalPosition = GlobalPosition + new Vector2(centroLocal.X * dir, centroLocal.Y);
	}

	// ── 3. The sliding iai, with the late red cuts ──────────────────────────────────────────

	// Crouches with the hand on the hilt (white glint), then dashes THROUGH you with a quick draw
	// (white: parry it) and stops behind you, sheathing. A beat later three red cuts open up along
	// the path she ran (can't be parried: get out of the path). Then she's open.
	private async Task<bool> Iai(Metroidvania.Player.Player player)
	{
		FaceTowardsPlayer();
		Destello(PuntoHoja(new Vector2(6f, -40f)), Blanco, 0.45f, 1f);
		Brillo(Blanco, 0.5f);
		if (!await PlayFrames("iai", 0, 7, 13f))
			return false;
		float dir = FacingRight ? 1f : -1f;
		float desde = GlobalPosition.X;
		float objetivo = (player is not null ? player.GlobalPosition.X : desde + dir * 300f) + dir * 150f;
		objetivo = LimiteX(desde, objetivo);
		Sfx.PlayAt(this, "Combat/Sword", "Sword Unsheath", 2000f);
		Sfx.PlayAt(this, "Combat/Sword", "Sword Attack", 2000f);
		// The dash: the blade is out the whole way.
		_hojaForma.Size = new Vector2(70f, 70f);
		_hoja.Position = new Vector2(dir * 20f, -38f);
		_hoja.Activate(Stats, damageMultiplier: IaiDanio);
		Sprite.Play("iai");
		Sprite.Pause();
		Sprite.Frame = 8;
		float t = 0f, dur = Mathf.Max(0.12f, Mathf.Abs(objetivo - desde) / 1500f);
		var estela = Estela(Blanco, Vector2.Zero, 0f, 0f, 0f, 0f, mantener: true);
		Vector2 inicio = GlobalPosition;
		while (t < dur)
		{
			if (!await Frame())
			{
				estela?.QueueFree();
				return false;
			}
			t += (float)GetPhysicsProcessDeltaTime();
			float x = Mathf.Lerp(desde, objetivo, Mathf.Clamp(t / dur, 0f, 1f));
			GlobalPosition = new Vector2(x, GlobalPosition.Y);
			if (_rng.Randf() < 0.6f)
				Postimagen(Blanco);
		}
		_hoja.Deactivate();
		if (estela is not null)
		{
			estela.PlayThrust(inicio + new Vector2(0f, -36f), GlobalPosition + new Vector2(0f, -36f), 0.01f, 0.18f);
			GetTree().CreateTimer(0.9f).Timeout += () => { if (IsInstanceValid(estela)) estela.QueueFree(); };
		}
		if (!await PlayFrames("iai", 9, 12, 10f))
			return false;
		// The late cuts: three red slashes along the path, one after another.
		float a = Mathf.Min(desde, objetivo), b = Mathf.Max(desde, objetivo);
		for (int i = 0; i < 3; i++)
		{
			float x = Mathf.Lerp(a, b, (i + 0.5f) / 3f);
			_ = CorteTardio(new Vector2(x, _pisoY), 0.32f + i * 0.17f);
		}
		if (!await Esperar(1.0f))
			return false;
		// Sheathed, back turned: the opening.
		return await Esperar(0.55f);
	}

	private async Task CorteTardio(Vector2 en, float retraso)
	{
		// Same chaotic lightning as the tells (user, 2026-12-15): the warning is a thin slit that
		// crackles where the cut will open; the cut bursts into a thrashing X of lightning.
		Vector2 centro = en + new Vector2(0f, -56f);
		var diagonal = new Vector2(0.6f, 0.8f);
		var antidiagonal = new Vector2(-0.6f, 0.8f);
		var aviso = new RayoCruzSamurai
		{
			Name = "AvisoCorteTardio",
			ColorRayo = Rojo,
			Direcciones = new[] { diagonal, -diagonal },
			LargosBrazos = new[] { 50f, 50f },
			Duracion = retraso,
			Furia = 0.6f,
			Entrada = 0.12f,
			EmpiezaSalida = 0.92f,
		};
		GetParent()?.AddChild(aviso);
		aviso.GlobalPosition = centro;
		await ToSignal(GetTree().CreateTimer(retraso, false), SceneTreeTimer.SignalName.Timeout);
		if (IsInstanceValid(aviso))
			aviso.QueueFree();
		if (!IsInstanceValid(this) || IsQueuedForRemoval)
			return;
		var corte = new RayoCruzSamurai
		{
			Name = "CorteTardio",
			ColorRayo = Rojo,
			Direcciones = new[] { diagonal, -diagonal, antidiagonal, -antidiagonal },
			LargosBrazos = new[] { 68f, 68f, 56f, 56f },
			Duracion = 0.32f,
			Furia = 1.6f,
			Entrada = 0.03f,
			EmpiezaSalida = 0.45f,
		};
		GetParent()?.AddChild(corte);
		corte.GlobalPosition = centro;
		Luz(centro, Rojo, 1.4f, 0.25f);
		Sfx.PlayAt(this, "Combat/Sword", "Sword Attack", 2000f, -4f);
		if (PlayerReads.Find(this) is { } p)
			GolpeArea(p, new Rect2(en.X - 42f, en.Y - 112f, 84f, 112f), true, CorteTardioDanio, en);
	}

	// ── 4. Red talisman: the dive ───────────────────────────────────────────────────────────

	// Raises a red paper talisman (red cross: can't parry), leaps at you and comes straight down on
	// where you are. Dodge it sideways. Repeats up to `veces` times. True if it got to the end.
	private async Task<bool> TalismanRojo(Metroidvania.Player.Player player, int veces, bool columna = false)
	{
		for (int i = 0; i < veces; i++)
		{
			FaceTowardsPlayer();
			Destello(PuntoHoja(new Vector2(14f, -92f)), Rojo, 0.55f, 1.3f);
			Brillo(Rojo, 0.55f);
			Sfx.PlayIfExistsAt(this, "Combat/Sword", "Sword Unsheath", 2000f);
			if (!await PlayFrames("talisman", 0, 8, i == 0 ? 15f : 22f))
				return false;
			if (!await Picada(player, CaidaDanio, columna))
				return false;
		}
		return true;
	}

	// Jump high toward the player, hang for a moment above them (tracking, then locked), drop.
	private async Task<bool> Picada(Metroidvania.Player.Player player, float danio, bool columna)
	{
		if (!await PlayFrames("caida", 1, 2, 16f))
			return false;
		_airborne = true;
		Sfx.PlayAt(this, "Footsteps/Stone", "Stone Chain Jump", 2000f);
		float altura = 190f;
		Vector2 inicio = GlobalPosition;
		float objetivoX = player is not null ? player.GlobalPosition.X : inicio.X;
		float t = 0f;
		const float subida = 0.38f;
		while (t < subida)
		{
			if (!await Frame())
				return false;
			t += (float)GetPhysicsProcessDeltaTime();
			if (player is not null)
				objetivoX = LimiteX(inicio.X, player.GlobalPosition.X);
			float k = Mathf.Clamp(t / subida, 0f, 1f);
			float x = Mathf.Lerp(inicio.X, objetivoX, k);
			float y = _pisoY - altura * Mathf.Sin(k * Mathf.Pi * 0.5f);
			GlobalPosition = new Vector2(x, y);
			MostrarCuadro("caida", 3 + Mathf.Min(3, (int)(k * 4f)));
		}
		// Hangs above you: follows a little, then locks (the read).
		t = 0f;
		const float colgado = 0.32f;
		while (t < colgado)
		{
			if (!await Frame())
				return false;
			t += (float)GetPhysicsProcessDeltaTime();
			if (player is not null && t < colgado * 0.55f)
				objetivoX = Mathf.MoveToward(objetivoX, LimiteX(inicio.X, player.GlobalPosition.X), 260f * (float)GetPhysicsProcessDeltaTime());
			GlobalPosition = new Vector2(objetivoX, _pisoY - altura);
			MostrarCuadro("caida", t < colgado * 0.5f ? 7 : 9);
			FacingRight = player is null ? FacingRight : player.GlobalPosition.X >= GlobalPosition.X;
			Visual.Scale = new Vector2(FacingRight ? 1 : -1, 1);
		}
		LineaNeon(new[] { new Vector2(objetivoX, _pisoY - altura + 20f), new Vector2(objetivoX, _pisoY) }, Rojo, 2f, 0.5f, 0.12f);
		// Down.
		t = 0f;
		const float bajada = 0.11f;
		while (t < bajada)
		{
			if (!await Frame())
				return false;
			t += (float)GetPhysicsProcessDeltaTime();
			GlobalPosition = new Vector2(objetivoX, Mathf.Lerp(_pisoY - altura, _pisoY, Mathf.Clamp(t / bajada, 0f, 1f)));
			MostrarCuadro("caida", 9);
			Postimagen(Rojo);
		}
		GlobalPosition = new Vector2(objetivoX, _pisoY);
		Velocity = Vector2.Zero;
		_airborne = false;
		MostrarCuadro("caida", 10);
		Impacto(GlobalPosition, Rojo, 1f);
		if (PlayerReads.Find(this) is { } p)
			GolpeArea(p, new Rect2(GlobalPosition.X - 52f, _pisoY - 120f, 104f, 120f), true, danio, GlobalPosition);
		if (columna)
			_ = Columna(GlobalPosition.X);
		return await PlayFrames("caida", 11, 16, 13f);
	}

	// A column of red fire that rises where she landed (the talisman + rising-cut variant).
	private async Task Columna(float x)
	{
		var aviso = LineaNeon(new[] { new Vector2(x, _pisoY), new Vector2(x, _pisoY - 8f) }, Rojo, 50f, 0.35f);
		await ToSignal(GetTree().CreateTimer(0.4f, false), SceneTreeTimer.SignalName.Timeout);
		if (IsInstanceValid(aviso))
			aviso.QueueFree();
		if (!IsInstanceValid(this) || IsQueuedForRemoval)
			return;
		var col = LineaNeon(new[] { new Vector2(x, _pisoY), new Vector2(x, _pisoY - 360f) }, Rojo, 46f, 0.85f);
		var nucleo = LineaNeon(new[] { new Vector2(x, _pisoY), new Vector2(x, _pisoY - 360f) }, Colors.White.Lerp(Rojo, 0.4f), 12f, 1f);
		Luz(new Vector2(x, _pisoY - 120f), Rojo, 2f, 0.6f);
		PlayerReads.Find(this)?.ShakeCamera(6f, 0.3f);
		float t = 0f;
		bool pego = false;
		while (t < 0.5f && IsInstanceValid(col))
		{
			await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
			if (!IsInstanceValid(this))
				break;
			t += (float)GetPhysicsProcessDeltaTime();
			col.Width = 46f + (float)GD.RandRange(-8, 8);
			if (!pego && PlayerReads.Find(this) is { } p)
				pego = GolpeArea(p, new Rect2(x - 26f, _pisoY - 360f, 52f, 360f), true, ColumnaDanio, new Vector2(x, _pisoY));
		}
		Desvanecer(col, 0.2f);
		Desvanecer(nucleo, 0.2f);
	}

	// ── 5. Red orb: the landing shockwave, then the big opening ─────────────────────────────

	private async Task OrbeRojo(Metroidvania.Player.Player player)
	{
		FaceTowardsPlayer();
		// Same quick tell as the talisman, but an orb: the read is the shape.
		var orbe = Orbe();
		Brillo(Rojo, 0.55f);
		if (!await PlayFrames("talisman", 0, 8, 15f))
		{
			orbe.QueueFree();
			return;
		}
		orbe.QueueFree();
		if (!await PlayFrames("caida", 1, 2, 16f))
			return;
		_airborne = true;
		float t = 0f;
		Vector2 inicio = GlobalPosition;
		while (t < 0.5f)
		{
			if (!await Frame())
				return;
			t += (float)GetPhysicsProcessDeltaTime();
			float k = t / 0.5f;
			GlobalPosition = new Vector2(inicio.X, _pisoY - 150f * Mathf.Sin(k * Mathf.Pi));
			MostrarCuadro("caida", k < 0.5f ? 4 + (int)(k * 6f) : 9);
		}
		GlobalPosition = new Vector2(inicio.X, _pisoY);
		_airborne = false;
		MostrarCuadro("caida", 10);
		Impacto(GlobalPosition, Rojo, 1.2f);
		var estallido = new RayoCruzSamurai
		{
			Name = "EstallidoOrbe",
			ColorRayo = Rojo,
			Direcciones = new[] { Vector2.Right, Vector2.Left, new Vector2(0.5f, -0.87f), new Vector2(-0.5f, -0.87f), Vector2.Up },
			LargosBrazos = new[] { 70f, 70f, 46f, 46f, 60f },
			Duracion = 0.35f,
			Furia = 1.7f,
			Entrada = 0.03f,
			EmpiezaSalida = 0.4f,
		};
		GetParent()?.AddChild(estallido);
		estallido.GlobalPosition = GlobalPosition + new Vector2(0f, -6f);
		if (PlayerReads.Find(this) is { } p)
			GolpeArea(p, new Rect2(GlobalPosition.X - 60f, _pisoY - 70f, 120f, 70f), true, OrbeDanio, GlobalPosition);
		// Two low red waves along the floor, one each way: jump them.
		foreach (float d in new[] { -1f, 1f })
		{
			var onda = new OndaCorteSamurai
			{
				Roja = true,
				Velocidad = 470f,
				Distancia = 620f,
				Danio = Mathf.RoundToInt(Stats.AttackPower * OrbeDanio * 0.8f),
				ColorNeon = Rojo,
				Alto = AltoOndaRoja,
			};
			onda.Lanzar(new Vector2(d, 0f));
			GetParent().AddChild(onda);
			onda.GlobalPosition = new Vector2(GlobalPosition.X + d * 40f, _pisoY - AltoOndaRoja * 0.5f);
		}
		if (!await PlayFrames("caida", 11, 16, 12f))
			return;
		// Spent: the big opening (the guide: always a window after the orb).
		await Esperar(1.1f);
	}

	// ── 6. Four waves (66 %) ────────────────────────────────────────────────────────────────

	// Red, white, white, red: red runs low (jump it), white at chest height (parry it and it goes back
	// at her). Variant: red, white, white and then the iai.
	private async Task CuatroOndas(Metroidvania.Player.Player player, bool variante)
	{
		FaceTowardsPlayer();
		bool[] rojas = variante ? new[] { true, false, false } : new[] { true, false, false, true };
		for (int i = 0; i < rojas.Length; i++)
		{
			bool roja = rojas[i];
			Color c = roja ? Rojo : Blanco;
			FaceTowardsPlayer();
			Destello(PuntoHoja(new Vector2(4f, -100f)), c, 0.3f, roja ? 1.2f : 0.9f);
			Brillo(c, 0.3f);
			if (!await PlayFrames("tajo_alto", 6, 9, 16f))
				return;
			Sfx.PlayAt(this, "Combat/Sword", "Sword Attack", 2000f);
			Estela(c, new Vector2(10f, -60f), 74f, -110f, 40f, 0.1f);
			MostrarCuadro("tajo_alto", 10);
			float dir = FacingRight ? 1f : -1f;
			var onda = new OndaCorteSamurai
			{
				Roja = roja,
				Velocidad = 430f,
				Distancia = 1000f,
				Danio = Mathf.RoundToInt(Stats.AttackPower * OndaDanio),
				ColorNeon = c,
				Alto = roja ? AltoOndaRoja : AltoOndaBlanca,
			};
			onda.Lanzar(new Vector2(dir, 0f));
			GetParent().AddChild(onda);
			// Red low (floor), white at chest height of the player.
			onda.GlobalPosition = new Vector2(GlobalPosition.X + dir * 60f, _pisoY - (roja ? AltoOndaRoja * 0.5f : AltoOndaBlanca * 0.5f + 6f));
			if (!await PlayFrames("tajo_alto", 11, 12, 14f))
				return;
			if (!await Esperar(0.22f))
				return;
		}
		if (variante)
			await Iai(player);
		else
			await Esperar(0.5f);
	}

	// ── 7. Talisman with rising cuts (66 %) ─────────────────────────────────────────────────

	// Red dive, then a rising cut (white: parry it), then another red dive that raises a column of
	// fire, and it ends in the orb (Eigong's phase 2 talisman variants, merged).
	private async Task TalismanAscendente(Metroidvania.Player.Player player)
	{
		if (!await TalismanRojo(player, 1))
			return;
		FaceTowardsPlayer();
		Destello(PuntoHoja(new Vector2(20f, -20f)), Blanco, 0.3f, 0.9f);
		if (!await PlayFrames("tajo_ascendente", 0, 7, 16f))
			return;
		Sfx.PlayAt(this, "Combat/Sword", "Sword Attack", 2000f);
		Estela(Blanco, new Vector2(0f, -50f), 78f, 60f, -80f, 0.12f);
		if (!await Golpe("tajo_ascendente", 8, 9, 14f, new Vector2(78f, 150f), new Vector2(40f, -75f), TajoDanio))
			return;
		if (!await PlayFrames("tajo_ascendente", 10, 12, 12f))
			return;
		if (!await TalismanRojo(player, 1, columna: true))
			return;
		await OrbeRojo(player);
	}

	// ── 8. She vanishes and cuts the whole screen (33 %) ────────────────────────────────────

	// The only warning is that she disappears. Then three lines across the room, each shown first as
	// a thin slit: white at chest height (parry), white again, red at the feet (jump). She comes
	// back above you in a red dive.
	private async Task CortesDePantalla(Metroidvania.Player.Player player)
	{
		FaceTowardsPlayer();
		Humo(GlobalPosition + new Vector2(0f, -40f));
		Sfx.PlayAt(this, "Combat/Sword", "Sword Unsheath", 2000f);
		Stats.ExternalInvulnerable = true;
		Tween fuera = Visual.CreateTween();
		fuera.TweenProperty(Visual, "modulate:a", 0f, 0.18f);
		if (!await Esperar(0.45f))
			return;
		bool[] rojas = { false, false, true };
		foreach (bool roja in rojas)
		{
			Color c = roja ? Rojo : Blanco;
			float alto = roja ? 12f : 42f;
			float cx = player?.GlobalPosition.X ?? GlobalPosition.X;
			Vector2 a = new(cx - 1100f, _pisoY - alto), b = new(cx + 1100f, _pisoY - alto);
			// A slit that tears open and crackles, then the cut sweeps across and tears apart
			// (CortePantallaSamurai; the straight lines didn't convince the author, 2026-12-16).
			var corte = new CortePantallaSamurai
			{
				Name = "CortePantalla",
				ColorCorte = c,
				Largo = 1100f,
				Furia = roja ? 1.4f : 0.9f,
				DesdeIzquierda = _rng.Randf() < 0.5f,
			};
			GetParent()?.AddChild(corte);
			corte.GlobalPosition = new Vector2(cx, a.Y);
			corte.Avisar();
			if (!await Esperar(0.5f))
			{
				corte.QueueFree();
				return;
			}
			corte.Cortar();
			Sfx.PlayAt(this, "Combat/Sword", "Sword Attack", 4000f);
			if (PlayerReads.Find(this) is { } p)
			{
				p.ShakeCamera(4f, 0.15f);
				GolpeArea(p, new Rect2(a.X, a.Y - 11f, b.X - a.X, 22f), roja, PantallaDanio, new Vector2(cx - 400f, a.Y));
			}
			if (!await Esperar(0.32f))
				return;
		}
		// Back, above the player, coming down.
		if (player is not null)
			GlobalPosition = new Vector2(LimiteX(GlobalPosition.X, player.GlobalPosition.X), _pisoY);
		Stats.ExternalInvulnerable = false;
		Tween dentro = Visual.CreateTween();
		dentro.TweenProperty(Visual, "modulate:a", 1f, 0.12f);
		Humo(GlobalPosition + new Vector2(0f, -160f));
		Destello(GlobalPosition + new Vector2(0f, -200f), Rojo, 0.35f, 1.3f);
		_airborne = true;
		GlobalPosition = new Vector2(GlobalPosition.X, _pisoY - 190f);
		MostrarCuadro("caida", 7);
		if (!await Esperar(0.35f))
			return;
		float x = GlobalPosition.X;
		float t = 0f;
		while (t < 0.11f)
		{
			if (!await Frame())
				return;
			t += (float)GetPhysicsProcessDeltaTime();
			GlobalPosition = new Vector2(x, Mathf.Lerp(_pisoY - 190f, _pisoY, Mathf.Clamp(t / 0.11f, 0f, 1f)));
			MostrarCuadro("caida", 9);
		}
		GlobalPosition = new Vector2(x, _pisoY);
		_airborne = false;
		MostrarCuadro("caida", 10);
		Impacto(GlobalPosition, Rojo, 1f);
		if (PlayerReads.Find(this) is { } pp)
			GolpeArea(pp, new Rect2(x - 52f, _pisoY - 120f, 104f, 120f), true, CaidaDanio, GlobalPosition);
		await PlayFrames("caida", 11, 16, 12f);
	}

	// ── Seals (parry) ───────────────────────────────────────────────────────────────────────

	public override void RegisterParried(int weight = 1)
	{
		if (!_peleando || IsQueuedForRemoval)
			return;
		_sellos = Mathf.Min(SelloMax, _sellos + weight);
		DibujarSellos();
		Destello(GlobalPosition + new Vector2(0f, -100f), Blanco, 0.2f, 0.7f);
	}

	private void AlRecibirGolpe()
	{
		if (Especial)
		{
			_vidaPrevia = Stats.CurrentHealth;
			return;
		}
		if (Stats.CurrentHealth > 0 && _rng.Randf() < 0.25f)
			Bark(_fase2
				? (_rng.Randf() < 0.5f ? "BARK_SAMURAI_F2_HERIDO_1" : "BARK_SAMURAI_F2_HERIDO_2")
				: (_rng.Randf() < 0.5f ? "BARK_SAMURAI_HERIDO_1" : "BARK_SAMURAI_HERIDO_2"), _fase2);
		int vida = Stats.CurrentHealth;
		int danio = _vidaPrevia - vida;
		_vidaPrevia = vida;
		if (_detonando || danio <= 0 || _sellos <= 0 || vida <= 0)
			return;
		int sellos = _sellos;
		_sellos = 0;
		DibujarSellos();
		_detonando = true;
		Stats.TakeDamage(sellos * SelloDanio + Stats.Defense, ignoreInvulnerability: true, armInvulnerability: false);
		_detonando = false;
		_vidaPrevia = Stats.CurrentHealth;
		Impacto(GlobalPosition + new Vector2(0f, -50f), Blanco, 0.6f + sellos * 0.15f);
		PlayerReads.Find(this)?.ShakeCamera(3f + sellos, 0.25f);
		Sfx.PlayAt(this, "Combat/Sword", "Sword Parry", 2000f, 3f);
		if (sellos >= SellosParaTambalear && Stats.CurrentHealth > 0)
			_ = Tambalear();
	}

	private async Task Tambalear()
	{
		if (Especial)
			return;
		_abortSerial++;
		_airborne = false;
		_hoja.Deactivate();
		Stats.ExternalInvulnerable = false;
		Visual.Modulate = Colors.White;
		GlobalPosition = new Vector2(GlobalPosition.X, _pisoY);
		Velocity = Vector2.Zero;
		_empujeT = 0f;
		_busy = true;
		if (!await PlayFrames("herido", 3, 8, 12f * 6f / (TambaleoSegundos * 12f)))
			return;
		Volver(0.4f);
	}

	private void DibujarSellos()
	{
		foreach (Node n in _sellosVisual.GetChildren())
			n.QueueFree();
		var aditivo = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
		for (int i = 0; i < _sellos; i++)
		{
			float x = (i - (_sellos - 1) * 0.5f) * 11f;
			var rombo = new Polygon2D
			{
				Polygon = new[] { new Vector2(0f, -5f), new Vector2(3.5f, 0f), new Vector2(0f, 5f), new Vector2(-3.5f, 0f) },
				Color = Blanco.Lerp(Rojo, 0.35f),
				Position = new Vector2(x, 0f),
				Material = aditivo,
			};
			_sellosVisual.AddChild(rombo);
		}
	}

	// ── Death ───────────────────────────────────────────────────────────────────────────────

	protected override void OnDefeated()
	{
		SaveManager.Instance.MarkBossDefeated(PersistenceId);
		_abortSerial++;
		TerminarFase2();
		RemoveFromGroup("boss");
		_hoja.CallDeferred(Hitbox.MethodName.Deactivate);
		DisableForDeath();
		CallDeferred(MethodName.SpawnLoot);
		_music?.Stop(3f);
		_sellos = 0;
		DibujarSellos();
		Visual.Modulate = Colors.White;
		TintarSala(false);
		_ = Derrota();
	}

	// The second time his health runs out (after phase 2) he just goes down, without a word.
	// TODO (with the user): the bestial Kenshin phase 2 comes in after "Mentira. Sí quería.".
	private async Task Derrota()
	{
		if (Sprite is not null)
		{
			Sprite.Play("muerte");
			Sprite.Pause();
			Sprite.Frame = 6;
		}
		await ToSignal(GetTree().CreateTimer(0.8f, false), SceneTreeTimer.SignalName.Timeout);
		if (!IsInstanceValid(this))
			return;
		// He dies without a word (author, 2026-12-16: no excuses, no last line).
		Sprite?.Play("muerte");
		SoltarReliquia();
		Tween tween = Visual.CreateTween();
		tween.TweenInterval(2.2f);
		tween.TweenProperty(Visual, "modulate", new Color(0.35f, 0.33f, 0.33f, 1f), 1.2f);
		tween.TweenProperty(Visual, "modulate:a", 0f, 1.4f);
		tween.TweenCallback(Callable.From(QueueFree));
	}

	// The bracelet falls off his wrist and rolls toward the player.
	private void SoltarReliquia()
	{
		if (ReliquiaDrop is null || PickupScene is null || SaveManager.Instance.HasItem(ReliquiaDrop.Id))
			return;
		var pickup = PickupScene.Instantiate<ItemPickup>();
		pickup.Item = ReliquiaDrop;
		GetParent()?.AddChild(pickup);
		pickup.GlobalPosition = GlobalPosition + new Vector2(FacingRight ? 30f : -30f, -14f);
		// Touching it: the trance (two giant eyes in the dark, an old voice, violet smoke, back here).
		// (He has faded and freed himself by then: nothing here may touch him.)
		string id = ReliquiaDrop.Id;
		pickup.TreeExiting += () =>
		{
			if (!SaveManager.Instance.HasItem(id) || TranceReliquia.YaVisto("trance_pulsera_plata"))
				return;
			var trance = new TranceReliquia { Name = "TrancePulsera" };
			pickup.GetTree().CurrentScene?.CallDeferred(Node.MethodName.AddChild, trance);
			Callable.From(() => { _ = trance.Reproducir(); }).CallDeferred();
		};
		Particulas(pickup.GlobalPosition, new Color(0.6f, 0.35f, 1f), 20, 80f, 0.9f);
	}

	// ── Attack helpers ──────────────────────────────────────────────────────────────────────

	// Plays the frames with the katana hitbox (white = parryable) on from `desde` to `hasta`.
	private async Task<bool> Golpe(string anim, int desde, int hasta, float fps, Vector2 tamano, Vector2 centro, float danio)
	{
		float dir = FacingRight ? 1f : -1f;
		_hojaForma.Size = tamano * new Vector2(SpriteScale / 1.2f, 1f);
		_hoja.Position = new Vector2(dir * centro.X, centro.Y);
		_hoja.Activate(Stats, damageMultiplier: danio);
		bool ok = await PlayFrames(anim, desde, hasta, fps);
		_hoja.Deactivate();
		return ok;
	}

	// Area hit for the effects that aren't the katana. Red skips the parry (and arms no counter);
	// white goes through the player's normal TakeDamage, so their parry catches it as usual.
	private bool GolpeArea(Metroidvania.Player.Player player, Rect2 zona, bool rojo, float danio, Vector2 desde)
	{
		if (!zona.Intersects(CuerpoJugador(player)))
			return false;
		var stats = player.GetNodeOrNull<Stats>("Stats");
		if (stats is null || stats.IsInvulnerable)
			return false;
		int antes = stats.CurrentHealth;
		int cantidad = Mathf.RoundToInt(Stats.AttackPower * danio);
		if (rojo)
		{
			System.Func<bool> interceptor = stats.IncomingHitInterceptor;
			stats.IncomingHitInterceptor = null;
			stats.TakeDamage(cantidad);
			stats.IncomingHitInterceptor = interceptor;
		}
		else
		{
			bool parry = player.IsBlocking;
			stats.TakeDamage(cantidad);
			if (parry && stats.CurrentHealth >= antes)
				RegisterParried(1);
		}
		if (stats.CurrentHealth >= antes)
			return false;
		Vector2 lejos = (player.GlobalPosition - desde).Normalized();
		player.ApplyKnockbackThroughBlock(lejos == Vector2.Zero ? Vector2.Up : lejos, 240f);
		return true;
	}

	private static Rect2 CuerpoJugador(Metroidvania.Player.Player player)
	{
		var agachado = player.GetNodeOrNull<CollisionShape2D>("CrouchCollisionShape2D");
		var forma = agachado is { Disabled: false } ? agachado : player.GetNodeOrNull<CollisionShape2D>("CollisionShape2D");
		if (forma?.Shape is RectangleShape2D r)
			return new Rect2(forma.GlobalPosition - r.Size * 0.5f, r.Size);
		return new Rect2(player.GlobalPosition - new Vector2(16f, 32f), new Vector2(32f, 64f));
	}

	// Holds the stance frames for `segundos`, plus while the player's parry window is open (up to
	// SostenerContraParry more): Eigong's delays.
	private async Task<bool> SostenerPostura(string anim, int desde, int hasta, float segundos)
	{
		int serial = _abortSerial;
		float t = 0f, extra = 0f;
		int n = hasta - desde + 1;
		while (t < segundos)
		{
			if (!await Frame() || serial != _abortSerial)
				return false;
			float dt = (float)GetPhysicsProcessDeltaTime();
			var p = PlayerReads.Find(this);
			if (p is not null && p.IsBlocking && extra < SostenerContraParry)
				extra += dt; // waits it out
			else
				t += dt;
			MostrarCuadro(anim, desde + Mathf.Min(n - 1, (int)(t / Mathf.Max(0.01f, segundos) * n)));
		}
		return true;
	}

	private Task Embestida(float velocidad, float segundos)
	{
		_empujeVel = velocidad;
		_empujeT = segundos;
		return Task.CompletedTask;
	}

	// Clamps a target X to stay 40 px off any wall between here and there.
	private float LimiteX(float desde, float hacia)
	{
		var space = GetWorld2D().DirectSpaceState;
		float y = (_pisoY == 0f ? GlobalPosition.Y : _pisoY) - 30f;
		var q = PhysicsRayQueryParameters2D.Create(new Vector2(desde, y), new Vector2(hacia, y), 1u);
		q.Exclude = new Godot.Collections.Array<Rid> { GetRid() };
		var hit = space.IntersectRay(q);
		if (hit.Count == 0)
			return hacia;
		float pared = hit["position"].AsVector2().X;
		return pared - Mathf.Sign(hacia - desde) * 40f;
	}

	private async Task<bool> Esperar(float segundos)
	{
		int serial = _abortSerial;
		float t = 0f;
		while (t < segundos)
		{
			if (!await Frame() || serial != _abortSerial)
				return false;
			t += (float)GetPhysicsProcessDeltaTime();
		}
		return true;
	}

	private async Task<bool> Frame()
	{
		int serial = _abortSerial;
		if (!IsInstanceValid(this) || IsQueuedForRemoval || !IsInsideTree())
			return false;
		await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
		return IsInstanceValid(this) && !IsQueuedForRemoval && serial == _abortSerial;
	}

	private void MostrarCuadro(string anim, int frame)
	{
		if (Sprite is null)
			return;
		if (Sprite.Animation != anim)
			Sprite.Play(anim);
		Sprite.Pause();
		Sprite.Frame = frame;
	}

	private void FaceTowardsPlayer()
	{
		var player = PlayerReads.Find(this);
		if (player is null)
			return;
		FacingRight = player.GlobalPosition.X >= GlobalPosition.X;
		Visual.Scale = new Vector2(FacingRight ? 1 : -1, 1);
	}

	private async Task<bool> PlayFrames(string anim, int from, int to, float fps)
	{
		int serial = _abortSerial;
		for (int f = from; f <= to; f++)
		{
			if (!IsInstanceValid(this) || IsQueuedForRemoval || serial != _abortSerial || Sprite is null)
				return false;
			MostrarCuadro(anim, f);
			float elapsed = 0f;
			while (elapsed < 1f / fps)
			{
				await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
				if (!IsInstanceValid(this) || IsQueuedForRemoval || serial != _abortSerial)
					return false;
				elapsed += (float)GetPhysicsProcessDeltaTime();
			}
		}
		return true;
	}

	// A point in her local space (facing right) turned into world space.
	private Vector2 PuntoHoja(Vector2 local) => GlobalPosition + new Vector2(FacingRight ? local.X : -local.X, local.Y);

	// ── Effects (procedural) ────────────────────────────────────────────────────────────────

	// The tell: a cross of lightning that thrashes, forks and spits sparks (RayoCruzSamurai). The
	// static streak cross looked cheap (user, 2026-12-15). Red ones are angrier and last a bit longer.
	private void Destello(Vector2 en, Color c, float segundos, float tamano)
	{
		bool rojo = c == Rojo;
		var rayo = new RayoCruzSamurai
		{
			Name = "RayoCruz",
			ColorRayo = c,
			Tamano = tamano,
			Duracion = rojo ? Mathf.Max(segundos, 0.5f) : segundos,
			Furia = rojo ? 1.4f : 0.8f,
		};
		GetParent()?.AddChild(rayo);
		rayo.GlobalPosition = en;
	}

	// Body tint for the tell (SelfModulate, never Visual.Modulate).
	private void Brillo(Color c, float segundos)
	{
		if (Sprite is null)
			return;
		Sprite.SelfModulate = Colors.White.Lerp(c, 0.45f) * new Color(1.5f, 1.5f, 1.5f, 1f);
		Tween t = Sprite.CreateTween();
		t.TweenProperty(Sprite, "self_modulate", Colors.White, segundos);
	}

	private EnemySlashTrail Estela(Color c, Vector2 centroLocal, float radio, float desdeGrados, float hastaGrados, float duracion, bool mantener = false)
	{
		var estela = new EnemySlashTrail
		{
			GlowColor = c,
			CoreColor = Colors.White.Lerp(c, 0.3f),
			CoreWidth = 3f,
			GlowWidth = 11f,
			ZIndex = 5,
		};
		GetParent()?.AddChild(estela);
		estela.GlobalPosition = Vector2.Zero;
		if (mantener)
			return estela;
		float dir = FacingRight ? 1f : -1f;
		Vector2 centro = GlobalPosition + new Vector2(centroLocal.X * dir, centroLocal.Y);
		float a = dir > 0f ? desdeGrados : 180f - desdeGrados;
		float b = dir > 0f ? hastaGrados : 180f - hastaGrados;
		estela.Play(centro, radio * SpriteScale, a, b, duracion);
		GetTree().CreateTimer(duracion + 0.6f).Timeout += () => { if (IsInstanceValid(estela)) estela.QueueFree(); };
		return estela;
	}

	private void Postimagen(Color c)
	{
		if (Sprite?.SpriteFrames is null)
			return;
		var tex = Sprite.SpriteFrames.GetFrameTexture(Sprite.Animation, Sprite.Frame);
		var fantasma = new Sprite2D
		{
			Texture = tex,
			Material = NeonSilhouette.CreateMaterial(c, 1.4f),
			ZIndex = ZIndex - 1,
			Modulate = new Color(1f, 1f, 1f, 0.45f),
		};
		GetParent()?.AddChild(fantasma);
		fantasma.GlobalPosition = Sprite.GlobalPosition;
		fantasma.Scale = new Vector2(Sprite.Scale.X * Visual.Scale.X, Sprite.Scale.Y);
		Tween t = fantasma.CreateTween();
		t.TweenProperty(fantasma, "modulate:a", 0f, 0.28f);
		t.TweenCallback(Callable.From(fantasma.QueueFree));
	}

	private Line2D LineaNeon(Vector2[] puntos, Color c, float ancho, float alfa, float vida = 0f)
	{
		var linea = new Line2D
		{
			Points = puntos,
			Width = ancho,
			DefaultColor = new Color(c.R, c.G, c.B, alfa),
			Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
			ZIndex = 5,
			BeginCapMode = Line2D.LineCapMode.Round,
			EndCapMode = Line2D.LineCapMode.Round,
		};
		GetParent()?.AddChild(linea);
		linea.GlobalPosition = Vector2.Zero;
		if (vida > 0f)
			Desvanecer(linea, vida);
		return linea;
	}

	private static void Desvanecer(CanvasItem nodo, float segundos)
	{
		if (!IsInstanceValid(nodo))
			return;
		Tween t = nodo.CreateTween();
		t.TweenProperty(nodo, "modulate:a", 0f, segundos);
		t.TweenCallback(Callable.From(nodo.QueueFree));
	}

	private void Luz(Vector2 en, Color c, float energia, float segundos)
	{
		var luz = new PointLight2D { Texture = GD.Load<Texture2D>("res://resources/particles/SoftDotGradient.tres"), Color = c, Energy = energia, TextureScale = 3f };
		GetParent()?.AddChild(luz);
		luz.GlobalPosition = en;
		Tween t = luz.CreateTween();
		t.TweenProperty(luz, "energy", 0f, segundos);
		t.TweenCallback(Callable.From(luz.QueueFree));
	}

	// Landing: a flat ring along the floor, sparks, dust and a shake.
	private void Impacto(Vector2 en, Color c, float tamano)
	{
		var anillo = LineaNeon(new[] { en + new Vector2(-10f, 0f), en + new Vector2(10f, 0f) }, c, 6f, 1f);
		Tween t = anillo.CreateTween();
		t.TweenMethod(Callable.From<float>(r => anillo.Points = new[] { en + new Vector2(-r, -2f), en + new Vector2(r, -2f) }), 10f, 110f * tamano, 0.22f);
		t.Parallel().TweenProperty(anillo, "modulate:a", 0f, 0.3f);
		t.TweenCallback(Callable.From(anillo.QueueFree));
		Luz(en + new Vector2(0f, -30f), c, 1.8f * tamano, 0.35f);
		Particulas(en + new Vector2(0f, -6f), c, (int)(16 * tamano), 240f * tamano, 0.4f);
		Particulas(en, new Color(0.55f, 0.48f, 0.4f, 0.45f), (int)(14 * tamano), 120f, 0.8f);
		PlayerReads.Find(this)?.ShakeCamera(5f * tamano, 0.25f);
		Sfx.PlayAt(this, "Footsteps/Stone", "Stone Chain Land", 2000f);
	}

	private void Humo(Vector2 en)
	{
		Particulas(en, new Color(0.2f, 0.18f, 0.22f, 0.7f), 26, 90f, 0.7f);
		Particulas(en, Rojo * new Color(1f, 1f, 1f, 0.6f), 10, 140f, 0.4f);
	}

	private void Particulas(Vector2 en, Color c, int cantidad, float velocidad, float vida)
	{
		var parent = GetParent();
		if (parent is null)
			return;
		var p = new CpuParticles2D
		{
			Emitting = false,
			OneShot = true,
			Amount = Mathf.Max(1, cantidad),
			Lifetime = vida,
			Explosiveness = 0.95f,
			Direction = new Vector2(0f, -1f),
			Spread = 85f,
			InitialVelocityMin = velocidad * 0.3f,
			InitialVelocityMax = velocidad,
			Gravity = new Vector2(0f, 220f),
			Texture = GD.Load<Texture2D>("res://resources/particles/SoftDotGradient.tres"),
			ScaleAmountMin = 0.06f,
			ScaleAmountMax = 0.18f,
			Color = c,
			ZIndex = 5,
		};
		var rampa = new Gradient();
		rampa.SetColor(0, Colors.White);
		rampa.SetColor(1, new Color(1f, 1f, 1f, 0f));
		p.ColorRamp = rampa;
		parent.AddChild(p);
		p.GlobalPosition = en;
		p.Emitting = true;
		GetTree().CreateTimer(vida + 0.5f).Timeout += () => { if (IsInstanceValid(p)) p.QueueFree(); };
	}

	// The red orb she raises (instead of the talisman): a pulsing red ball over her hand.
	private Node2D Orbe()
	{
		var raiz = new Node2D { Name = "OrbeRojo", ZIndex = 6, Position = new Vector2(FacingRight ? 14f : -14f, -96f) };
		AddChild(raiz);
		var aditivo = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
		var puntos = new Vector2[14];
		for (int i = 0; i < puntos.Length; i++)
			puntos[i] = new Vector2(Mathf.Cos(i * Mathf.Tau / puntos.Length), Mathf.Sin(i * Mathf.Tau / puntos.Length)) * 9f;
		raiz.AddChild(new Polygon2D { Polygon = puntos, Color = Rojo, Material = aditivo });
		raiz.AddChild(new Polygon2D { Polygon = puntos, Color = Colors.White, Scale = new Vector2(0.4f, 0.4f), Material = aditivo });
		raiz.AddChild(new PointLight2D { Texture = GD.Load<Texture2D>("res://resources/particles/SoftDotGradient.tres"), Color = Rojo, Energy = 1.6f, TextureScale = 1.8f });
		raiz.Scale = Vector2.One * 0.2f;
		Tween t = raiz.CreateTween();
		t.TweenProperty(raiz, "scale", Vector2.One, 0.3f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
		t.TweenProperty(raiz, "scale", Vector2.One * 1.25f, 0.15f);
		t.TweenProperty(raiz, "scale", Vector2.One, 0.15f);
		return raiz;
	}
}
