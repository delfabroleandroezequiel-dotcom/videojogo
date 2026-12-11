using System.Threading.Tasks;
using Godot;
using Metroidvania.Shared;

namespace Metroidvania.World;

// Punk bandit that throws rocks by hand. Alternates two throws so the player has to read which one
// is coming: a single heavy rock aimed at where the player is heading (short wind-up, fast), and a
// handful of rocks flung in a fan (longer wind-up, slower and lighter, covers jump arcs). The volley
// tell holds the wind-up frame longer, which is the cue. Borrows MeleeEnemy only for the slot/cooldown
// plumbing (its AttackHitbox has collision_mask 0).
public partial class BandidoPunk : MeleeEnemy
{
	[Export] public PackedScene StoneScene;
	[Export] public Vector2 StoneOrigin = new(14f, -24f);
	[Export] public Vector2 PlayerAimOffset = new(0f, -12f);
	[Export] public float MaxAimAngleDegrees = 30f;
	[Export] public float TooCloseDistance = 130f;
	[Export] public float ReleaseDelay = 1f / 14f;

	[ExportGroup("Piedra sola")]
	[Export] public float SingleWindup = 0.4f;
	[Export] public float SingleSpeed = 380f;
	[Export] public float SingleDamageMultiplier = 0.9f;
	[Export] public float SingleLeadSeconds = 0.3f;

	[ExportGroup("Rafaga")]
	[Export] public float VolleyWindup = 0.75f;
	[Export] public int VolleyCount = 4;
	[Export] public float VolleySpreadDegrees = 34f;
	[Export] public float VolleySpeed = 290f;
	[Export] public float VolleyDamageMultiplier = 0.5f;
	[Export] public float VolleyStoneScale = 0.7f;

	private bool _nextIsVolley;

	protected override float ComputeMoveX(Node2D player, float distanceX, float currentVelocityX, double delta) =>
		SpacingMoveX(distanceX, currentVelocityX, StopDistance, TooCloseDistance);

	protected override void UpdateAnimation(Vector2 velocity)
	{
		if (Sprite is null)
			return;
		bool backingOff = Mathf.Abs(velocity.X) > 5f && Mathf.Sign(velocity.X) != (FacingRight ? 1f : -1f);
		string anim = Attacking ? "attack" : Mathf.Abs(velocity.X) <= 5f ? "idle" : backingOff ? "walk" : "run";
		if (Sprite.Animation != anim)
			Sprite.Play(anim);
	}

	protected override async Task Attack()
	{
		bool volley = _nextIsVolley;
		_nextIsVolley = !_nextIsVolley;

		Attacking = true;
		CanAttack = false;
		HoldTelegraphFrame("attack");
		float windup = (volley ? VolleyWindup : SingleWindup) * WindupScale;
		WindupScale = 1f;
		await ToSignal(GetTree().CreateTimer(windup), SceneTreeTimer.SignalName.Timeout);
		if (!IsInstanceValid(this) || IsQueuedForRemoval)
			return;

		Sprite.Play("attack");
		await ToSignal(GetTree().CreateTimer(ReleaseDelay), SceneTreeTimer.SignalName.Timeout);
		if (!IsInstanceValid(this) || IsQueuedForRemoval || AttackWasInterrupted)
			return;

		if (volley)
			ThrowVolley();
		else
			ThrowStone(AimAngle(SingleLeadSeconds), SingleSpeed, SingleDamageMultiplier, 1f);
		Sfx.PlayAt(this, "Combat/Bow", "Bow Attack");
		await base.Attack();
	}

	private void ThrowVolley()
	{
		float center = AimAngle(0f);
		int count = Mathf.Max(1, VolleyCount);
		float spread = Mathf.DegToRad(VolleySpreadDegrees);
		for (int i = 0; i < count; i++)
		{
			float t = count == 1 ? 0.5f : (float)i / (count - 1);
			float jitter = (float)GD.RandRange(-0.04, 0.04);
			float speed = VolleySpeed * (float)GD.RandRange(0.9, 1.1);
			ThrowStone(center - spread * 0.5f + spread * t + jitter, speed, VolleyDamageMultiplier, VolleyStoneScale);
		}
	}

	// Angle relative to forward (positive = downward), clamped so he never throws straight up/down.
	private float AimAngle(float lead)
	{
		if (PlayerRef is null)
			return 0f;
		float forward = FacingRight ? 1f : -1f;
		Vector2 origin = GlobalPosition + new Vector2(StoneOrigin.X * forward, StoneOrigin.Y);
		Vector2 target = PlayerRef.GlobalPosition + PlayerAimOffset + PlayerRef.Velocity * lead;
		Vector2 toTarget = (target - origin).Normalized();
		return Mathf.Clamp(Mathf.Atan2(toTarget.Y, toTarget.X * forward),
			-Mathf.DegToRad(MaxAimAngleDegrees), Mathf.DegToRad(MaxAimAngleDegrees));
	}

	private void ThrowStone(float angle, float speed, float damageMultiplier, float scale)
	{
		if (StoneScene is null)
			return;
		float forward = FacingRight ? 1f : -1f;
		Vector2 origin = GlobalPosition + new Vector2(StoneOrigin.X * forward, StoneOrigin.Y);
		Vector2 direction = new(Mathf.Cos(angle) * forward, Mathf.Sin(angle));

		var stone = StoneScene.Instantiate<ElfArrow>();
		stone.Speed = speed;
		stone.DamageMultiplier = damageMultiplier;
		GetTree().CurrentScene.AddChild(stone);
		stone.GlobalPosition = origin;
		if (!Mathf.IsEqualApprox(scale, 1f))
			stone.Scale = new Vector2(scale, scale);
		stone.Launch(direction, Stats);
	}
}
