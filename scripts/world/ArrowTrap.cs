using Godot;
using Metroidvania.Shared;

namespace Metroidvania.World;

// Wall-mounted arrow trap: fires an ArrowProjectile out of Muzzle every FireInterval seconds,
// forever, starting FireInterval - StartOffset seconds after _Ready. StartOffset is what
// ArrowTrapAccordion staggers per instance — 0 on every trap fires them all in sync ("todas
// juntas"), a growing offset per trap fires them as a wave ("accordion") — same knob SpikeTrap
// exposes for the same reason. The "Boca" sprite is the stone launcher the arrows come out of
// (so they don't appear out of thin air); _Ready turns it to face Direction. The art faces right
// with its hole BocaHole px from the sprite's centre, so the hole lands on the Muzzle.
public partial class ArrowTrap : Node2D
{
	[Export] public PackedScene ProjectileScene;
	[Export] public Vector2 Direction = Vector2.Right;
	[Export] public float FireInterval = 1.8f;
	[Export] public float StartOffset;
	// Silent until Activate() (a pressure plate, a lever...), which looses a volley of VolleyCount
	// arrows VolleySpacing apart. Off = the usual endless FireInterval rhythm.
	[Export] public bool OnlyWhenActivated;
	[Export] public int VolleyCount = 3;
	[Export] public float VolleySpacing = 0.15f;
	[Export] public float ProjectileSpeed = 380f;
	// How far the arrow flies (px) before it disappears. 0 = leave ArrowProjectile's own Lifetime
	// alone (Speed * Lifetime, i.e. 950px at the defaults). Converted to a lifetime from
	// ProjectileSpeed, so changing the speed keeps the distance the same.
	[Export] public float MaxDistance;
	[Export] public int Damage = 15;
	[Export] public float KnockbackForce = 260f;

	private float _timer;

	private const float BocaHole = 17f;

	public override void _Ready()
	{
		_timer = FireInterval - StartOffset;
		OrientBoca();
	}

	// Horizontal shots mirror the art (moss stays on top); vertical ones rotate it a quarter turn.
	private void OrientBoca()
	{
		Sprite2D boca = GetNodeOrNull<Sprite2D>("Boca");
		if (boca is null || Direction == Vector2.Zero)
			return;
		Vector2 dir = Direction.Normalized();
		Vector2 muzzle = GetNode<Marker2D>("Muzzle").Position;
		boca.Position = muzzle - dir * BocaHole;
		if (Mathf.Abs(dir.X) >= Mathf.Abs(dir.Y))
		{
			boca.FlipH = dir.X < 0f;
			boca.Rotation = 0f;
		}
		else
		{
			boca.FlipH = false;
			boca.Rotation = dir.Angle();
		}
	}

	public override void _Process(double delta)
	{
		if (OnlyWhenActivated)
			return;
		_timer += (float)delta;
		if (_timer < FireInterval)
			return;

		_timer -= FireInterval;
		Fire();
	}

	public async void Activate()
	{
		for (int i = 0; i < Mathf.Max(1, VolleyCount); i++)
		{
			if (i > 0)
				await ToSignal(GetTree().CreateTimer(VolleySpacing), SceneTreeTimer.SignalName.Timeout);
			if (!IsInstanceValid(this))
				return;
			Fire();
		}
	}

	private void Fire()
	{
		if (ProjectileScene is null)
			return;

		ArrowProjectile projectile = ProjectileScene.Instantiate<ArrowProjectile>();
		// Has to be set before AddChild: ArrowProjectile starts its Lifetime timer in _Ready.
		if (MaxDistance > 0f && ProjectileSpeed > 0f)
			projectile.Lifetime = MaxDistance / ProjectileSpeed;
		GetTree().CurrentScene.AddChild(projectile);
		projectile.GlobalPosition = GetNode<Marker2D>("Muzzle").GlobalPosition;
		projectile.Speed = ProjectileSpeed;
		projectile.Damage = Damage;
		projectile.KnockbackForce = KnockbackForce;
		projectile.Launch(Direction);
		Sfx.PlayAt(this, "Combat/Bow", "Bow Attack");
	}
}
