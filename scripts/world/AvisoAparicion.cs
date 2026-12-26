using Godot;
using Metroidvania.Shared;

namespace Metroidvania.World;

// Tells the player where an enemy is about to appear, before it can hurt him. Near the floor: dirt
// boiling up from the ground. Up high: grit trickling from the ceiling plus a dust patch where it
// will land. Both end in a bigger puff as the enemy comes in, then the node frees itself.
// Unshaded, so it still reads in the near-black caves.
public partial class AvisoAparicion : Node2D
{
	private static readonly Color Polvo = new(0.62f, 0.66f, 0.55f, 0.6f);
	private static readonly Color Piedra = new(0.3f, 0.32f, 0.25f, 1f);
	private const float AlturaDePiso = 70f;
	private const float AlcanceRayo = 600f;
	private const uint CapaMundo = 1;

	private float _duracion;

	public static void Crear(Node padre, Vector2 donde, float duracion)
	{
		var aviso = new AvisoAparicion { _duracion = duracion, ZIndex = 4 };
		padre.AddChild(aviso);
		aviso.GlobalPosition = donde;
		aviso.Empezar();
	}

	private void Empezar()
	{
		Vector2 piso = Tocar(Vector2.Down) ?? GlobalPosition;
		bool desdeElPiso = piso.Y - GlobalPosition.Y < AlturaDePiso;
		Vector2 origen = desdeElPiso ? piso : Tocar(Vector2.Up) ?? GlobalPosition;

		CpuParticles2D nube = Nube(piso, desdeElPiso ? 26 : 14, desdeElPiso ? 1f : 0.7f);
		CpuParticles2D tierra = desdeElPiso ? Terrones(origen, Vector2.Up, 130f) : Terrones(origen, Vector2.Down, 40f);
		Sfx.PlayAt(this, "Footsteps/Dirt", "Dirt Land", 900f, -4f);

		Tween t = CreateTween();
		t.TweenInterval(_duracion);
		t.TweenCallback(Callable.From(() =>
		{
			nube.Emitting = false;
			tierra.Emitting = false;
			CpuParticles2D salida = Nube(origen, 18, 1.5f);
			salida.OneShot = true;
			salida.Explosiveness = 0.9f;
		}));
		t.TweenInterval(1.5f);
		t.TweenCallback(Callable.From(QueueFree));
	}

	private Vector2? Tocar(Vector2 direccion)
	{
		var rayo = PhysicsRayQueryParameters2D.Create(GlobalPosition, GlobalPosition + direccion * AlcanceRayo, CapaMundo);
		var toque = GetWorld2D().DirectSpaceState.IntersectRay(rayo);
		return toque.Count > 0 ? (Vector2)toque["position"] : null;
	}

	private static CanvasItemMaterial SinLuz() => new() { LightMode = CanvasItemMaterial.LightModeEnum.Unshaded };

	private CpuParticles2D Nube(Vector2 donde, int cantidad, float escala)
	{
		var fundido = new Gradient();
		fundido.SetColor(0, Polvo);
		fundido.SetColor(1, Polvo with { A = 0f });
		var nube = new CpuParticles2D
		{
			Texture = TrapKit.Dot(),
			Material = SinLuz(),
			Amount = cantidad,
			Lifetime = 0.7f,
			EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
			EmissionRectExtents = new Vector2(20f, 3f),
			Direction = Vector2.Up,
			Spread = 65f,
			InitialVelocityMin = 14f * escala,
			InitialVelocityMax = 48f * escala,
			Gravity = new Vector2(0f, -12f),
			ScaleAmountMin = 0.22f * escala,
			ScaleAmountMax = 0.5f * escala,
			ColorRamp = fundido,
		};
		AddChild(nube);
		nube.GlobalPosition = donde;
		return nube;
	}

	// Square crumbs, no texture: they match the pixel art.
	private CpuParticles2D Terrones(Vector2 donde, Vector2 hacia, float fuerza)
	{
		var terrones = new CpuParticles2D
		{
			Material = SinLuz(),
			Color = Piedra,
			Amount = 14,
			// Going up from the floor they must fade before falling back through it.
			Lifetime = hacia.Y < 0f ? 0.4f : 0.6f,
			EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
			EmissionRectExtents = new Vector2(16f, 2f),
			Direction = hacia,
			Spread = 28f,
			InitialVelocityMin = fuerza * 0.5f,
			InitialVelocityMax = fuerza,
			Gravity = new Vector2(0f, 520f),
			ScaleAmountMin = 2f,
			ScaleAmountMax = 4f,
		};
		AddChild(terrones);
		terrones.GlobalPosition = donde;
		return terrones;
	}
}
