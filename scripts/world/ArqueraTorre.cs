using Godot;
using Metroidvania.Shared;

namespace Metroidvania.World;

// Arquera en la torre: an ally that stands on a high spot (Alathea on BosqueLobos1's watchtower
// during "El carro de Morlok") and shoots the nearest enemy in range with her bow. Without Puestos she never moves;
// her barks are a VozAmbiente child. With QuestId set she only exists while that quest is active
// (started and not completed), so she's there for the fight and gone afterwards.
//
// The shot follows the art: SpriteFrames' "attack1" is a full draw-and-release; the arrow leaves on
// ReleaseFrame. The arrow is procedural (a golden streak) and only hits bodies on the enemy layer.
public partial class ArqueraTorre : Node2D
{
	[Export] public SpriteFrames Frames;
	[Export] public Vector2 SpriteScale = new(1.158f, 1.158f);
	[Export] public string IdleAnimation = "idle";
	[Export] public string ShootAnimation = "attack1";
	[Export] public int ReleaseFrame = 7;
	// Bow height and reach in front of her, in node space while facing right.
	[Export] public Vector2 ArrowOrigin = new(26f, -6f);
	[Export] public float Range = 720f;
	[Export] public float Cooldown = 1.6f;
	[Export] public int Damage = 34;
	[Export] public float ArrowSpeed = 620f;
	[Export] public Color ArrowColor = new(1f, 0.85f, 0.45f, 1f);
	[Export] public string QuestId = "";
	// Only exists while this boss is alive, and slips away when it dies (Alathea on a ledge over
	// the spider). Empty = no boss gate.
	[Export] public string BossAliveId = "";
	// After this many arrows she leaves (fades out); 0 = no limit. The hunting-horn call uses it so
	// she eases a fight instead of winning it.
	[Export] public int MaxShots;
	// Line she says when the BossAliveId boss dies, before fading out (Alathea over the dead spider).
	// Empty = she just fades, as before.
	[Export] public string DespedidaKey = "";
	[Export] public float DespedidaSubtitleHeight = 50f;
	// Line she says when the player arrives and the boss is still asleep, once per save. While it
	// sleeps her fight barks (VozAmbiente children) are silent, with or without this line.
	[Export] public string LlegadaKey = "";
	[Export] public float LlegadaDistancia = 460f;
	[Export] public float LlegadaDemora = 1.5f;

	// Waiting seated while the boss sleeps: SentadaAnimation loops, and every PausaGestos seconds one
	// of GestosSentada plays, in order. She gets up (LevantarseAnimation) when the boss stirs.
	// The seated art is drawn larger than the standing one: EscalaSentada evens them out.
	[ExportGroup("Espera sentada")]
	[Export] public string SentadaAnimation = "sentada";
	[Export] public string LevantarseAnimation = "levantarse";
	[Export] public string[] GestosSentada = { "sentada_cuerda", "sentada_arco", "sentada_mirar", "sentada_flecha", "sentada_bostezo" };
	[Export] public float PausaGestos = 1.8f;
	[Export] public float EscalaSentada = 0.76f;

	// Dinámica (Alathea en la guarida de la araña, 2026-12-16): con 2+ puestos (posiciones globales
	// del nodo, con el mismo alto sobre el piso que la de inicio) no se queda quieta. Cada
	// TirosPorPuesto flechas se cambia de puesto (corre si está a la misma altura, salta si no), y
	// si un enemigo se le acerca a menos de DistEsquiva en x esquiva con una voltereta al puesto más
	// lejano. Sin puestos, se queda fija como siempre.
	[ExportGroup("Dinamica")]
	[Export] public Vector2[] Puestos = System.Array.Empty<Vector2>();
	[Export] public int TirosPorPuesto = 2;
	[Export] public float DistEsquiva = 230f;
	[Export] public float VelocidadCorrer = 240f;
	[Export] public string RunAnimation = "run";
	[Export] public string DodgeAnimation = "flip";

	private AnimatedSprite2D _sprite;
	private int _shotsFired;
	private bool _leaving;
	private float _cooldown = 0.8f;
	private bool _shooting;
	private Node2D _target;
	private bool _moving;
	private int _puesto = -1;
	private int _tirosAqui;
	private readonly RandomNumberGenerator _rng = new();
	private bool _callada;
	private bool _sentada;
	private bool _levantandose;
	private int _gesto;
	private float _pausaGesto;
	private float _demoraLlegada;
	private AudioStreamPlayer2D _vozLlegada;
	private Label _subtituloLlegada;

	public override void _Ready()
	{
		if (!string.IsNullOrEmpty(QuestId) && Metroidvania.Quests.QuestManager.Instance is { } quests
			&& (!quests.IsActive(QuestId) || quests.IsCompleted(QuestId)))
		{
			QueueFree();
			return;
		}
		if (!string.IsNullOrEmpty(BossAliveId) && Metroidvania.Save.SaveManager.Instance.IsBossDefeated(BossAliveId))
		{
			QueueFree();
			return;
		}
		_sprite = new AnimatedSprite2D { SpriteFrames = Frames, Scale = SpriteScale, TextureFilter = TextureFilterEnum.Nearest };
		AddChild(_sprite);
		MoveChild(_sprite, 0);
		_sprite.Play(IdleAnimation);
		_sprite.FrameChanged += OnFrameChanged;
		_rng.Randomize();
		_puesto = PuestoMasCercano(GlobalPosition);
		_sprite.AnimationFinished += () =>
		{
			if (_sprite.Animation == ShootAnimation)
			{
				_shooting = false;
				_sprite.Play(IdleAnimation);
			}
			else if (_levantandose)
			{
				_levantandose = false;
				_sprite.Play(IdleAnimation);
			}
			else if (_sentada)
			{
				_pausaGesto = PausaGestos;
				_sprite.Play(SentadaAnimation);
			}
		};
	}

	public override void _PhysicsProcess(double delta)
	{
		AntesDeLaPelea((float)delta);
		if (_sprite == null || _shooting || _leaving || _sentada || _levantandose)
			return;
		if ((MaxShots > 0 && _shotsFired >= MaxShots)
			|| (!string.IsNullOrEmpty(BossAliveId) && Metroidvania.Save.SaveManager.Instance.IsBossDefeated(BossAliveId)))
		{
			Leave();
			return;
		}
		if (_moving || Cinematic.Playing)
			return;
		if (Puestos.Length > 1 && Amenaza() is { } amenaza)
		{
			Mover(PuestoLejosDe(amenaza.GlobalPosition.X), esquiva: true);
			return;
		}
		_cooldown -= (float)delta;
		if (_cooldown > 0f)
			return;
		if (Puestos.Length > 1 && _tirosAqui >= TirosPorPuesto)
		{
			Mover(OtroPuesto(), esquiva: false);
			return;
		}
		_target = NearestEnemy();
		if (_target == null)
			return;
		_cooldown = Cooldown;
		_shooting = true;
		_sprite.FlipH = _target.GlobalPosition.X < GlobalPosition.X;
		_sprite.Play(ShootAnimation);
	}

	// The boss is asleep: no fight barks yet, only the arrival line. The entrance cinematic cuts it short.
	private void AntesDeLaPelea(float delta)
	{
		bool dormida = false, quieta = false;
		foreach (Node n in GetTree().GetNodesInGroup("enemy"))
		{
			if (n is not SpiderBossArena { Dormant: true } jefa)
				continue;
			dormida = true;
			quieta |= !jefa.Waking;
		}
		Esperar(quieta && !Cinematic.Playing, delta);
		bool callar = dormida || (_callada && Cinematic.Playing);
		if (callar != _callada)
		{
			_callada = callar;
			foreach (Node child in GetChildren())
				if (child is VozAmbiente voz)
					voz.SetProcess(!callar);
		}
		if (Cinematic.Playing)
		{
			if (IsInstanceValid(_vozLlegada))
				_vozLlegada.QueueFree();
			if (IsInstanceValid(_subtituloLlegada))
				_subtituloLlegada.QueueFree();
			return;
		}
		_demoraLlegada += delta;
		if (_demoraLlegada < LlegadaDemora || !dormida || string.IsNullOrEmpty(LlegadaKey) || Sfx.IsVoicePlaying
			|| Metroidvania.Save.SaveManager.Instance.IsCutscenePlayed(LlegadaKey)
			|| GetTree().GetFirstNodeInGroup("player") is not Node2D jugador
			|| jugador.GlobalPosition.DistanceTo(GlobalPosition) > LlegadaDistancia)
			return;
		Metroidvania.Save.SaveManager.Instance.MarkCutscenePlayed(LlegadaKey);
		if (_sprite != null)
			_sprite.FlipH = jugador.GlobalPosition.X < GlobalPosition.X;
		Decir(LlegadaKey, out _vozLlegada, out _subtituloLlegada);
	}

	private void Esperar(bool sentarse, float delta)
	{
		if (_sprite == null || !Frames.HasAnimation(SentadaAnimation))
			return;
		if (sentarse != _sentada)
		{
			// Up for good once she has stood up: she only sits when the room starts.
			if (sentarse && (_levantandose || _shotsFired > 0 || _moving || _shooting))
				return;
			_sentada = sentarse;
			if (sentarse)
			{
				_pausaGesto = PausaGestos;
				_sprite.Play(SentadaAnimation);
				PonerEscala(EscalaSentada);
			}
			else
			{
				_levantandose = true;
				_sprite.Play(LevantarseAnimation);
				float dura = Frames.GetFrameCount(LevantarseAnimation) / (float)Frames.GetAnimationSpeed(LevantarseAnimation);
				CreateTween().TweenMethod(Callable.From<float>(PonerEscala), EscalaSentada, 1f, dura);
			}
			return;
		}
		if (!_sentada || _sprite.Animation != SentadaAnimation || GestosSentada.Length == 0)
			return;
		_pausaGesto -= delta;
		if (_pausaGesto > 0f)
			return;
		// Done talking to the player: back to watching the boss.
		if (!IsInstanceValid(_vozLlegada) && NodoJefa() is { } jefa)
			_sprite.FlipH = jefa.GlobalPosition.X < GlobalPosition.X;
		_sprite.Play(GestosSentada[_gesto]);
		_gesto = (_gesto + 1) % GestosSentada.Length;
	}

	private SpiderBossArena NodoJefa()
	{
		foreach (Node n in GetTree().GetNodesInGroup("enemy"))
			if (n is SpiderBossArena jefa)
				return jefa;
		return null;
	}

	// Scales the art without lifting it off the floor.
	private void PonerEscala(float escala)
	{
		_sprite.Scale = SpriteScale * escala;
		float alto = Frames.GetFrameTexture(IdleAnimation, 0).GetHeight() * SpriteScale.Y;
		_sprite.Position = new Vector2(0f, alto * 0.5f * (1f - escala));
	}

	// Says a line from where she stands (voice + subtitle); returns how long it lasts.
	private float Decir(string clave, out AudioStreamPlayer2D voz, out Label subtitulo)
	{
		voz = null;
		AudioStream stream = Sfx.LoadVoice(clave);
		float length = stream is null ? 2.5f : (float)stream.GetLength();
		if (stream is not null)
		{
			voz = new AudioStreamPlayer2D { Stream = stream, MaxDistance = 1400f, Attenuation = 1.2f, PanningStrength = 0.5f, VolumeDb = -4f };
			AddChild(voz);
			voz.Position = new Vector2(0f, -40f);
			voz.Finished += voz.QueueFree;
			voz.Play();
		}
		subtitulo = FloatingSubtitle.Show(this, clave, length, DespedidaSubtitleHeight);
		return length;
	}

	private Node2D NearestEnemy()
	{
		Node2D best = null;
		float bestDist = Range;
		foreach (Node n in GetTree().GetNodesInGroup("enemy"))
		{
			if (n is not Node2D e || !IsInstanceValid(e) || e.GetNodeOrNull<Stats>("Stats") is not { } st || st.CurrentHealth <= 0)
				continue;
			// la araña dormida bajo el derrumbe todavía no es pelea
			if (e is SpiderBossArena { Dormant: true })
				continue;
			float d = e.GlobalPosition.DistanceTo(GlobalPosition);
			if (d < bestDist)
			{
				bestDist = d;
				best = e;
			}
		}
		return best;
	}

	private void OnFrameChanged()
	{
		if (_sprite.Animation != ShootAnimation || _sprite.Frame != ReleaseFrame)
			return;
		Vector2 origin = GlobalPosition + new Vector2(_sprite.FlipH ? -ArrowOrigin.X : ArrowOrigin.X, ArrowOrigin.Y);
		Vector2 aim = IsInstanceValid(_target) ? _target.GlobalPosition + new Vector2(0f, -8f) : origin + new Vector2(_sprite.FlipH ? -1f : 1f, 0f);
		var arrow = new FlechaAliada { Direction = (aim - origin).Normalized(), Speed = ArrowSpeed, Damage = Damage, Tint = ArrowColor };
		GetTree().CurrentScene.AddChild(arrow);
		arrow.GlobalPosition = origin;
		Sfx.PlayAt(this, "Combat/Bow", "Bow Attack");
		_shotsFired++;
		_tirosAqui++;
	}

	// ── Dinámica ──
	private Node2D Amenaza()
	{
		foreach (Node n in GetTree().GetNodesInGroup("enemy"))
		{
			if (n is not Node2D e || !IsInstanceValid(e) || e is SpiderBossArena { Dormant: true })
				continue;
			if (e.GetNodeOrNull<Stats>("Stats") is { } st && st.CurrentHealth <= 0)
				continue;
			Vector2 d = e.GlobalPosition - GlobalPosition;
			if (Mathf.Abs(d.X) < DistEsquiva && Mathf.Abs(d.Y) < 160f)
				return e;
		}
		return null;
	}

	private int PuestoMasCercano(Vector2 p)
	{
		int best = -1;
		float bd = float.MaxValue;
		for (int i = 0; i < Puestos.Length; i++)
			if (Puestos[i].DistanceTo(p) < bd) { bd = Puestos[i].DistanceTo(p); best = i; }
		return best;
	}

	private int PuestoLejosDe(float x)
	{
		int best = -1;
		float bd = -1f;
		for (int i = 0; i < Puestos.Length; i++)
		{
			if (i == _puesto) continue;
			float d = Mathf.Abs(Puestos[i].X - x);
			if (d > bd) { bd = d; best = i; }
		}
		return best;
	}

	// Otro puesto al azar, salteando los que tienen un enemigo encima.
	private int OtroPuesto()
	{
		var ok = new System.Collections.Generic.List<int>();
		for (int i = 0; i < Puestos.Length; i++)
		{
			if (i == _puesto) continue;
			bool seguro = true;
			foreach (Node n in GetTree().GetNodesInGroup("enemy"))
				if (n is Node2D e && IsInstanceValid(e) && Mathf.Abs(e.GlobalPosition.X - Puestos[i].X) < DistEsquiva * 1.2f)
					seguro = false;
			if (seguro) ok.Add(i);
		}
		if (ok.Count == 0)
		{
			_tirosAqui = 0;
			return -1;
		}
		return ok[_rng.RandiRange(0, ok.Count - 1)];
	}

	private void Mover(int i, bool esquiva)
	{
		if (i < 0 || i >= Puestos.Length)
			return;
		_moving = true;
		_tirosAqui = 0;
		_puesto = i;
		Vector2 desde = GlobalPosition, hasta = Puestos[i];
		_sprite.FlipH = hasta.X < desde.X;
		Tween tw = CreateTween();
		bool corre = !esquiva && Mathf.Abs(hasta.Y - desde.Y) < 8f;
		if (corre)
		{
			_sprite.Play(RunAnimation);
			tw.TweenProperty(this, "global_position", hasta, Mathf.Max(0.2f, desde.DistanceTo(hasta) / VelocidadCorrer));
		}
		else
		{
			// salto en arco: más alto si sube; la voltereta es rápida
			_sprite.Play(esquiva ? DodgeAnimation : RunAnimation);
			float dur = esquiva ? 0.55f : Mathf.Clamp(Mathf.Abs(hasta.X - desde.X) / 420f, 0.45f, 0.9f);
			float alto = 50f + Mathf.Max(0f, desde.Y - hasta.Y);
			tw.TweenMethod(Callable.From<float>(k =>
			{
				Vector2 p = desde.Lerp(hasta, k);
				p.Y -= alto * 4f * k * (1f - k);
				GlobalPosition = p;
			}), 0f, 1f, dur);
		}
		tw.TweenCallback(Callable.From(() =>
		{
			_moving = false;
			_cooldown = Mathf.Min(_cooldown, 0.35f);
			if (!_shooting) _sprite.Play(IdleAnimation);
		}));
	}

	// Fades out and frees: out of arrows, or the boss she came for is dead.
	private void Leave()
	{
		_leaving = true;
		float wait = 0.6f;
		bool bossDead = !string.IsNullOrEmpty(BossAliveId) && Metroidvania.Save.SaveManager.Instance.IsBossDefeated(BossAliveId);
		if (bossDead && !string.IsNullOrEmpty(DespedidaKey))
		{
			// No more fight barks over the farewell.
			foreach (Node child in GetChildren())
				if (child is VozAmbiente voz)
					voz.LineKeys = System.Array.Empty<string>();
			wait = Decir(DespedidaKey, out _, out _) + 0.3f;
		}
		Tween tween = CreateTween();
		tween.TweenInterval(wait);
		tween.TweenProperty(this, "modulate:a", 0f, 0.8f);
		tween.TweenCallback(Callable.From(QueueFree));
	}

	// Fades her in where she's called (the hunting horn), instead of popping into place.
	public void FadeIn()
	{
		Modulate = new Color(1f, 1f, 1f, 0f);
		CreateTween().TweenProperty(this, "modulate:a", 1f, 0.5f);
	}
}

// A straight golden arrow that only hits enemies (layer 4), once, then vanishes.
public partial class FlechaAliada : Area2D
{
	public Vector2 Direction = Vector2.Right;
	public float Speed = 620f;
	public int Damage = 34;
	public Color Tint = Colors.White;
	private float _life = 1.6f;
	private bool _done;

	public override void _Ready()
	{
		CollisionLayer = 0;
		CollisionMask = 4;
		Rotation = Direction.Angle();
		AddChild(new CollisionShape2D { Shape = new RectangleShape2D { Size = new Vector2(18f, 4f) } });
		AddChild(new Line2D
		{
			Points = new[] { new Vector2(-16f, 0f), new Vector2(8f, 0f) },
			Width = 2f,
			DefaultColor = Tint,
			Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
		});
		BodyEntered += OnBody;
	}

	public override void _PhysicsProcess(double delta)
	{
		Position += Direction * Speed * (float)delta;
		_life -= (float)delta;
		if (_life <= 0f)
			QueueFree();
	}

	private void OnBody(Node2D body)
	{
		if (_done)
			return;
		if (ProjectileReflect.TryHitEnemy(body, Damage, Direction, 120f))
		{
			_done = true;
			QueueFree();
		}
	}
}
