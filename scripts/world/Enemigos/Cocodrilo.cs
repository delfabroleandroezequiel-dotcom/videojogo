using Godot;
using Metroidvania.Player;
using Metroidvania.Shared;

namespace Metroidvania.World;

// Lurker crocodile for shallow water (first one: the hole under the pendulum in
// InteriorCueva2Esmeralda, 2026-12-20). It never leaves its spot. Hidden, only its eyes and back
// ridge show above the waterline: "Visual" is a Polygon2D with clip_children that cuts the sprite
// at WaterlineY (its polygon is built in _Ready), so whatever sinks below it disappears. When the player comes near (TriggerRangeX
// horizontally, TriggerRangeUp above it) it surfaces a little as a tell, then lunges up with the
// "bite" clip, the jaws hurting on BiteHitFrames, and sinks again. It can only be hit while it is
// up (the body is on the enemy layer only then); a hit cuts the attack short and it dives.
// Health, hits, loot and death come from Enemy; this class owns no walking at all.
public partial class Cocodrilo : Enemy
{
	private enum Estado { Oculto, Asoma, Muerde, Hundiendose }

	// Local y of the water surface (the node's origin is the bottom of the water).
	[Export] public float WaterlineY = -32f;
	// Sprite centre while hidden (eyes just above the waterline) and at the top of the lunge.
	[Export] public float HiddenY = -27f;
	[Export] public float SurfaceY = -30f;
	[Export] public float LungeY = -58f;
	[Export] public float TriggerRangeX = 150f;
	[Export] public float TriggerRangeUp = 170f;
	[Export] public float TellDuration = 0.35f;
	[Export] public float SinkDuration = 0.3f;
	[Export] public float Cooldown = 1.4f;
	[Export] public float BiteFps = 14f;
	// Frames of "bite" (0 = first) during which the jaws hurt.
	[Export] public int BiteHitFrameStart = 3;
	[Export] public int BiteHitFrameEnd = 5;
	// Hitbox centre, relative to the sprite centre, with the croc facing right.
	[Export] public Vector2 BiteOffset = new(46f, -10f);

	private Estado _estado = Estado.Oculto;
	private float _timer;
	private float _cooldownTimer;
	private bool _mirandoDerecha = true;
	private uint _capaCuerpo;
	private Hitbox _mordida;

	public override void _Ready()
	{
		base._Ready();
		if (IsQueuedForRemoval)
			return;

		_mordida = GetNode<Hitbox>("AttackHitbox");
		_capaCuerpo = CollisionLayer;
		// Clip mask: everything above the water surface shows, everything below it is cut.
		if (Visual is Polygon2D recorte)
		{
			recorte.ClipChildren = ClipChildrenMode.Only;
			recorte.Polygon = new[] { new Vector2(-200f, -400f), new Vector2(200f, -400f), new Vector2(200f, WaterlineY), new Vector2(-200f, WaterlineY) };
		}
		Sprite.FrameChanged += OnFrameChanged;
		Stats.HitTaken += _ => { if (_estado is Estado.Asoma or Estado.Muerde) Hundirse(); };
		Esconder();
	}

	protected override bool ContactDamageEnabled => false;

	public override void _PhysicsProcess(double delta)
	{
		if (IsQueuedForRemoval)
			return;

		float d = (float)delta;
		if (_cooldownTimer > 0f)
			_cooldownTimer -= d;

		switch (_estado)
		{
			case Estado.Oculto:
				if (_cooldownTimer <= 0f && JugadorCerca(out bool derecha))
				{
					_mirandoDerecha = derecha;
					Sprite.FlipH = !derecha;
					_estado = Estado.Asoma;
					_timer = TellDuration;
					CollisionLayer = _capaCuerpo;
					MoverSprite(SurfaceY, TellDuration);
					Sfx.PlayAt(this, "Footsteps/Water", "Water Jump", 700f);
					Sfx.PlayIfExistsAt(this, VoiceCategory, "Asoma");
				}
				break;

			case Estado.Asoma:
				_timer -= d;
				if (_timer <= 0f)
				{
					_estado = Estado.Muerde;
					Sprite.SpeedScale = 1f;
					Sprite.Play("bite");
					float duracion = Sprite.SpriteFrames.GetFrameCount("bite") / BiteFps;
					// Up fast, then back down to the surface over the rest of the clip.
					Tween t = CreateTween();
					t.TweenProperty(Sprite, "position:y", LungeY, duracion * 0.35f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
					t.TweenProperty(Sprite, "position:y", SurfaceY, duracion * 0.65f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
					Sfx.PlayIfExistsAt(this, VoiceCategory, "Muerde");
				}
				break;

			case Estado.Hundiendose:
				_timer -= d;
				if (_timer <= 0f)
					Esconder();
				break;
		}
	}

	private bool JugadorCerca(out bool derecha)
	{
		derecha = true;
		Node2D jugador = CurrentTarget();
		if (jugador is null)
			return false;
		Vector2 delta = jugador.GlobalPosition - GlobalPosition;
		derecha = delta.X >= 0f;
		return Mathf.Abs(delta.X) <= TriggerRangeX && delta.Y <= 40f && delta.Y >= -TriggerRangeUp;
	}

	private void OnFrameChanged()
	{
		if (_estado != Estado.Muerde || Sprite.Animation != "bite")
			return;

		int f = Sprite.Frame;
		if (f == BiteHitFrameStart)
		{
			_mordida.Position = new Vector2(_mirandoDerecha ? BiteOffset.X : -BiteOffset.X, Sprite.Position.Y + BiteOffset.Y);
			_mordida.Activate(Stats);
			Sfx.PlayAt(this, "Combat/Mordida", "Mordida", 800f);
		}
		else if (f == BiteHitFrameEnd + 1)
		{
			_mordida.Deactivate();
		}

		if (f == Sprite.SpriteFrames.GetFrameCount("bite") - 1)
			Hundirse();
	}

	private void Hundirse()
	{
		_mordida.Deactivate();
		_estado = Estado.Hundiendose;
		_timer = SinkDuration;
		Sfx.PlayAt(this, "Footsteps/Water", "Water Land", 700f);
		Sprite.Play("idle");
		MoverSprite(HiddenY, SinkDuration);
	}

	private void Esconder()
	{
		_estado = Estado.Oculto;
		_cooldownTimer = Cooldown;
		CollisionLayer = 0;
		Sprite.Play("idle");
		Sprite.Position = new Vector2(0f, HiddenY);
		_mordida.Deactivate();
	}

	private Tween _tweenSprite;

	private void MoverSprite(float y, float duracion)
	{
		_tweenSprite?.Kill();
		_tweenSprite = CreateTween();
		_tweenSprite.TweenProperty(Sprite, "position:y", y, duracion).SetTrans(Tween.TransitionType.Sine);
	}
}
