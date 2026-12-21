using System.Threading.Tasks;
using Godot;
using Metroidvania.Player;
using Metroidvania.Shared;

namespace Metroidvania.World;

// Heavy blows for the Capataz's fists and his shadow (user, 2026-12-15: "que se sientan más pesados
// sus golpes"; a punch that catches you in the air sends you flying into the wall). Hooks a Hitbox:
//  * Every punch that lands shoves the player hard and shakes the camera.
//  * Landed while the player is airborne: he's launched flat out, away from the attacker, until a
//    wall stops him (thud, dust, a harder shake and a small bounce off it): he flies until he meets
//    one (capped at vueloMax seconds), landing and sliding along the floor if it is far.
// Only a hit that really lands counts: a parry raises no HitTaken, so it launches nothing.
public static class GolpePesado
{
	public static void Conectar(Hitbox hitbox, System.Func<bool> activo, float empuje = 520f,
		float vuelo = 1050f, float vueloMax = 2f, float temblor = 6f)
	{
		hitbox.KnockbackForce = empuje;
		ulong frameGolpe = ulong.MaxValue;
		Stats escuchado = null;

		void Escuchar()
		{
			if (!GodotObject.IsInstanceValid(hitbox) || PlayerReads.Find(hitbox) is not Metroidvania.Player.Player p)
				return;
			var stats = p.GetNodeOrNull<Stats>("Stats");
			if (stats is null || stats == escuchado)
				return;
			escuchado = stats;
			stats.HitTaken += _ => frameGolpe = Engine.GetPhysicsFrames();
		}
		Callable.From(Escuchar).CallDeferred();

		hitbox.HitTarget += body =>
		{
			if (body is not Metroidvania.Player.Player p)
				return;
			Escuchar();
			if (frameGolpe != Engine.GetPhysicsFrames() || escuchado is null || escuchado.CurrentHealth <= 0)
				return;
			// Every punch that lands, in any phase: freeze, zoom punch, louder impact.
			p.GolpeFuerte();
			// The shove and the launch into the wall stay behind `activo` (phase 2 on the Capataz).
			if (!(activo?.Invoke() ?? true))
				return;
			float dir = p.GlobalPosition.X >= hitbox.GlobalPosition.X ? 1f : -1f;
			if (p.IsOnFloor())
			{
				p.ShakeCamera(temblor, 0.25f);
				return;
			}
			p.ShakeCamera(temblor + 2f, 0.3f);
			p.Shove(dir * vuelo, vueloMax);
			_ = Volar(p, dir, vueloMax);
		};
	}

	// Watches the flight until he meets a wall.
	private static async Task Volar(Metroidvania.Player.Player p, float dir, float max)
	{
		float t = 0f;
		while (t < max)
		{
			await p.ToSignal(p.GetTree(), SceneTree.SignalName.PhysicsFrame);
			if (!GodotObject.IsInstanceValid(p) || p.IsQueuedForDeletion())
				return;
			t += (float)p.GetPhysicsProcessDeltaTime();
			if (t > 0.03f && p.IsOnWall() && Mathf.Sign(p.GetWallNormal().X) == -dir)
			{
				Estrellar(p, dir);
				return;
			}
		}
	}

	private static void Estrellar(Metroidvania.Player.Player p, float dir)
	{
		p.Shove(-dir * 140f, 0.16f);
		p.ShakeCamera(10f, 0.4f);
		Sfx.PlayAt(p, "Footsteps/Stone", "Stone Chain Land", 2400f);
		Sfx.PlayIfExistsAt(p, "Combat/Hit", "Wall Impact", 2400f);
		if (p.GetParent() is not Node padre)
			return;
		var polvo = new CpuParticles2D
		{
			Emitting = false,
			OneShot = true,
			Amount = 22,
			Lifetime = 0.6f,
			Explosiveness = 0.9f,
			Spread = 70f,
			Direction = new Vector2(-dir, -0.3f),
			InitialVelocityMin = 60f,
			InitialVelocityMax = 190f,
			Gravity = new Vector2(0f, 260f),
			DampingMin = 80f,
			DampingMax = 160f,
			Texture = GD.Load<Texture2D>("res://resources/particles/SoftDotGradient.tres"),
			ScaleAmountMin = 0.1f,
			ScaleAmountMax = 0.24f,
			Color = new Color(0.55f, 0.47f, 0.4f, 0.8f),
			ColorRamp = new Gradient { Colors = new[] { new Color(1f, 1f, 1f, 1f), new Color(1f, 1f, 1f, 0f) }, Offsets = new[] { 0f, 1f } },
			EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
			EmissionRectExtents = new Vector2(4f, 30f),
			ZIndex = 5,
		};
		padre.AddChild(polvo);
		polvo.GlobalPosition = p.GlobalPosition + new Vector2(dir * 14f, -30f);
		polvo.Emitting = true;
		p.GetTree().CreateTimer(1f).Timeout += () => { if (GodotObject.IsInstanceValid(polvo)) polvo.QueueFree(); };
	}
}
