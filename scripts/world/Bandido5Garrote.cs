using System.Threading.Tasks;
using Godot;
using Metroidvania.Shared;

namespace Metroidvania.World;

// PixelLab variant of the Wild Bandit (Bandido5) with a huge spiked club. A crouched brute that
// lumbers in and brings the club down into the floor: slow, can't be flinched out of the swing
// (HyperArmorWhileAttacking in the scene). Twice the size of the other bandits. One slam per
// attack: the club bursts the floor and a rock eruption shoots up on BOTH sides of it.
public partial class Bandido5Garrote : MeleeEnemy
{
	[Export] public float WindupDuration = 0.6f;
	// attack plays at 14fps (Bandido5GarroteSpriteFrames.tres): club raised on TelegraphFrame 3,
	// buried in the floor on frame 5.
	[Export] public float HitFrameDelay = 2f / 14f;

	[ExportGroup("Pasos")]
	[Export] public int[] PasoFrames = { 3, 7 };
	[Export] public float PasoTemblor = 1.6f;
	[Export] public float PasoDistancia = 600f;
	[Export] public float PasoVolumenDb = 2f;

	[ExportGroup("Erupción de piedras")]
	// Distance from the body to each eruption (one in front, one behind), along the floor.
	[Export] public float EruptionOffset = 95f;
	[Export] public Vector2 EruptionSize = new(70f, 56f);
	[Export] public int EruptionDamage = 16;
	[Export] public float EruptionHold = 0.3f;
	[Export] public float EruptionShake = 4f;

	// Angles: 0° = front, -90° = up, +90° = down. Ends low, at the hitbox's far edge.
	[ExportGroup("Trail")]
	[Export] public Vector2 TrailCenter = new(4f, -2f);
	[Export] public float TrailRadius = 52f;
	[Export] public float TrailRadiusY = 46f;
	[Export] public float TrailStartAngle = -120f;
	[Export] public float TrailEndAngle = 80f;
	[Export] public float TrailDuration = 0.15f;
	[Export] public Color TrailGlowColor = new(1f, 0.3f, 0.05f, 1f);
	[Export] public Color TrailCoreColor = new(1f, 0.85f, 0.6f, 1f);

	private static readonly GroundSlamFx.Palette Palette = new()
	{
		Hot = new Color(1f, 0.6f, 0.2f, 1f),
		Core = new Color(1f, 0.95f, 0.8f, 1f),
		Rock = new Color(0.4f, 0.37f, 0.34f, 1f),
		Dust = new Color(0.58f, 0.53f, 0.48f, 0.6f),
		Light = new Color(1f, 0.7f, 0.4f, 1f),
	};

	private EnemySlashTrail _trail;

	public override void _Ready()
	{
		base._Ready();
		if (IsQueuedForRemoval)
			return;
		_trail = new EnemySlashTrail { CoreWidth = 4f, GlowWidth = 13f, GlowColor = TrailGlowColor, CoreColor = TrailCoreColor, SparkAmount = 30, SparkLifetime = 0.5 };
		Visual.AddChild(_trail);
		if (Sprite is not null)
			Sprite.FrameChanged += OnFrameChanged;
	}

	// Heavy footfalls: the walk strip plants a foot on these frames (measured from the lowest
	// pixel of each foot); each one shakes the camera a little and thuds.
	private void OnFrameChanged()
	{
		if (IsQueuedForRemoval || Sprite.Animation != "walk" || !IsOnFloor() || System.Array.IndexOf(PasoFrames, Sprite.Frame) < 0)
			return;
		Sfx.PlayAt(this, "Footsteps/Stone", "Stone Land", PasoDistancia, PasoVolumenDb);
		if (PlayerRef is not null && PlayerRef.GlobalPosition.DistanceTo(GlobalPosition) < PasoDistancia)
			PlayerRef.ShakeCamera(PasoTemblor, 0.12f);
	}

	protected override void UpdateAnimation(Vector2 velocity)
	{
		if (Sprite is null)
			return;
		string anim = Attacking ? "attack" : Mathf.Abs(velocity.X) > 5f ? "walk" : "idle";
		if (Sprite.Animation != anim)
			Sprite.Play(anim);
	}

	protected override async Task Attack()
	{
		Attacking = true;
		CanAttack = false;
		HoldTelegraphFrame("attack");
		Sfx.PlayIfExistsAt(this, VoiceCategory, "Ataque", 1200f);
		float windup = WindupDuration * WindupScale;
		WindupScale = 1f;
		await ToSignal(GetTree().CreateTimer(windup), SceneTreeTimer.SignalName.Timeout);
		if (!IsInstanceValid(this) || IsQueuedForRemoval)
			return;

		Sprite.Play("attack");
		_trail.Play(TrailCenter, TrailRadius, TrailStartAngle, TrailEndAngle, TrailDuration, TrailRadiusY);
		await ToSignal(GetTree().CreateTimer(HitFrameDelay), SceneTreeTimer.SignalName.Timeout);
		if (!IsInstanceValid(this) || IsQueuedForRemoval)
			return;
		EruptBothSides();
		await base.Attack();
	}

	// The club bursts the floor: impact where it lands, plus one rock eruption on each side.
	private void EruptBothSides()
	{
		Node scene = GetTree().CurrentScene;
		if (scene is null)
			return;
		float feet = GlobalPosition.Y + GetNode<CollisionShape2D>("CollisionShape2D").Shape.GetRect().End.Y;
		float forward = FacingRight ? 1f : -1f;
		GroundSlamFx.Impact(scene, new Vector2(GlobalPosition.X + forward * AttackHitboxReach, feet), 0.9f, Palette);
		foreach (float side in new[] { -1f, 1f })
			_ = Erupt(scene, new Vector2(GlobalPosition.X + side * EruptionOffset, feet));
		if (PlayerRef is not null && PlayerRef.GlobalPosition.DistanceTo(GlobalPosition) < 700f)
			PlayerRef.ShakeCamera(EruptionShake, 0.2f);
	}

	private async Task Erupt(Node scene, Vector2 ground)
	{
		GroundSlamFx.EarthSpikes(scene, ground, EruptionSize, EruptionHold, Palette);
		Hazard eruption = Hazard.CreateArea(scene, instantKill: false, damage: EruptionDamage, knockbackForce: 280f);
		eruption.AddChild(new CollisionShape2D { Shape = new RectangleShape2D { Size = EruptionSize } });
		eruption.GlobalPosition = ground - new Vector2(0f, EruptionSize.Y * 0.5f);
		SceneTree tree = GetTree();
		await eruption.ToSignal(tree.CreateTimer(0.25f), SceneTreeTimer.SignalName.Timeout);
		if (IsInstanceValid(eruption))
			eruption.QueueFree();
	}
}
