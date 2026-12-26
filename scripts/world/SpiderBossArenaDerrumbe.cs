using Godot;
using Metroidvania.Shared;

namespace Metroidvania.World;

// Phase 2 from a distance (user, 2026-12-21: "demasiado pasiva"). Still pinned under the rockslide,
// it can't reach a player who stays away, so it slams the floor and the ceiling comes down: one rock
// where the player stands, one where they're running to and one beside them, a beat apart. Each spot
// is told by grit and dust pouring onto it first, the same language as the phase 3 dive.
public partial class SpiderBossArena
{
	[ExportSubgroup("Fase 2: a distancia")]
	// The spit's reach in phase 2 (WebSpitRange in the others).
	[Export] public float Phase2SpitRange = 900f;
	[Export] public float CeilingCooldown = 3.8f;
	[Export] public int CeilingRocks = 3;
	[Export] public float CeilingRockTelegraph = 0.75f;
	[Export] public float CeilingRockGap = 0.28f;
	[Export] public int CeilingRockDamage = 25;
	[Export] public float CeilingRockRadius = 17f;
	[Export] public float CeilingRecover = 0.35f;

	private float _baseSpitRange;
	private float _ceilingCooldownTimer = 1.5f;

	private bool ShouldShakeCeiling() =>
		!_free && _currentPhase == 2 && _ceilingCooldownTimer <= 0f && !_isWebSpittingNow
		&& EnemyTargeting.Current(GetTree()) is not null && !PlayerInStompRange();

	private async void ShakeCeiling()
	{
		int id = ++_actionId;
		_actionBusy = true;
		_animLock = true;
		Velocity = Vector2.Zero;
		_ceilingCooldownTimer = CeilingCooldown;

		OnAttackTelegraph(StompHitDelay);
		PlaySound("Carga", 0.5f);
		PlayAnim("attack");
		if (!await Wait(StompHitDelay, id))
			return;

		GroundSlamFx.Impact(this, new Vector2(GlobalPosition.X + Facing * (StompReach - 40f), GroundY), 0.9f);
		TrapKit.Shake(this, 8f, 0.5f);
		PlaySound("Patas");
		Sfx.PlayIfExistsAt(this, "Magic", "Rock Wall", 1400f);
		DropCeilingRocks(id);

		if (!await Wait(CeilingRecover, id))
			return;
		EndAction();
	}

	// Runs past the action itself; a stun in between keeps the rocks not yet marked from falling.
	private async void DropCeilingRocks(int id)
	{
		float side = _rng.Randf() < 0.5f ? -1f : 1f;
		for (int i = 0; i < CeilingRocks; i++)
		{
			if (Stunned || _breakingFree || EnemyTargeting.Current(GetTree()) is not Node2D player)
				return;
			float x = player.GlobalPosition.X;
			if (i == 1)
				x += Mathf.Clamp(player is CharacterBody2D body ? body.Velocity.X * CeilingRockTelegraph * 0.7f : 0f, -150f, 150f);
			else if (i >= 2)
				x += side * _rng.RandfRange(65f, 115f);
			CeilingRock(Mathf.Clamp(x, ArenaMinX - 60f, GlobalPosition.X - 60f));
			await ToSignal(GetTree().CreateTimer(CeilingRockGap, false), SceneTreeTimer.SignalName.Timeout);
			if (!IsInstanceValid(this) || IsQueuedForRemoval)
				return;
		}
	}

	private async void CeilingRock(float x)
	{
		float floor = GroundY;
		// Tell: grit and dust pour onto the spot, thicker as it's about to give.
		float left = CeilingRockTelegraph;
		while (left > 0f)
		{
			DropGrit(new Vector2(x + _rng.RandfRange(-12f, 12f), ViewTopY() + 6f), floor, _rng.RandfRange(1.6f, 3f));
			DustPuff(new Vector2(x + _rng.RandfRange(-16f, 16f), floor), _rng.RandfRange(24f, 38f));
			float step = Mathf.Lerp(0.05f, 0.12f, left / CeilingRockTelegraph);
			left -= step;
			await ToSignal(GetTree().CreateTimer(step, false), SceneTreeTimer.SignalName.Timeout);
			if (!IsInstanceValid(this) || IsQueuedForRemoval)
				return;
		}

		var rock = new Node2D { ZIndex = 4 };
		Texture2D texture = GD.Load<Texture2D>(_rng.Randf() < 0.5f ? "res://assets/sprites/deco/roca1.png" : "res://assets/sprites/deco/roca2.png");
		// The boulder fills about three quarters of its sheet. Unshaded: the arena is nearly black.
		rock.AddChild(new Sprite2D
		{
			Texture = texture,
			Material = Unshaded(),
			Modulate = new Color(0.8f, 0.76f, 0.72f),
			Scale = Vector2.One * (CeilingRockRadius * 2.3f / (texture.GetWidth() * 0.75f)),
			Rotation = _rng.RandfRange(0f, Mathf.Tau),
		});
		GetTree().CurrentScene.AddChild(rock);
		rock.GlobalPosition = new Vector2(x, ViewTopY() - CeilingRockRadius);
		Hazard hazard = Hazard.CreateArea(rock, instantKill: false, damage: CeilingRockDamage, knockbackForce: 260f);
		hazard.AddChild(new CollisionShape2D { Shape = new CircleShape2D { Radius = CeilingRockRadius } });

		float landY = floor - CeilingRockRadius * 0.6f;
		float time = Mathf.Sqrt(2f * Mathf.Max(20f, landY - rock.GlobalPosition.Y) / 2600f);
		Tween fall = rock.CreateTween();
		fall.TweenProperty(rock, "global_position:y", landY, time).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad);
		fall.Parallel().TweenProperty(rock, "rotation", _rng.RandfRange(-3f, 3f), time);
		fall.TweenCallback(Callable.From(() =>
		{
			hazard.QueueFree();
			if (!IsInstanceValid(this))
				return;
			GroundSlamFx.Chip(this, new Vector2(x, floor), 1f, WavePalette);
			DustPuff(new Vector2(x - 14f, floor), 40f);
			DustPuff(new Vector2(x + 14f, floor), 40f);
			TrapKit.Shake(this, 4f, 0.18f);
			PlaySoundAt(new Vector2(x, floor), "Caida");
		}));
		fall.TweenProperty(rock, "modulate:a", 0f, 0.4f).SetDelay(0.7f);
		fall.TweenCallback(Callable.From(rock.QueueFree));
	}
}
