using System.Collections.Generic;
using Godot;
using Metroidvania.Shared;

namespace Metroidvania.World;

// One node per room: finds every glowing mushroom of the room's art and makes it answer the player.
// Close by, it lights up; it dims again behind. Running past or swinging next to it shakes spores loose.
[GlobalClass]
public partial class HongosVivos : Node2D
{
	[Export] public NodePath RutaDeco = "../Arte/DecoCueva";
	[Export] public string Prefijo = "HongosLuz";
	[Export] public float RadioLuz = 130f;
	[Export] public float RadioEsporas = 42f;
	// Multipliers over the light and sprite colour each mushroom was given in the scene. The colour
	// leans green on purpose: raising all three channels burns the caps to flat white.
	[Export] public float LuzCerca = 1.5f;
	[Export] public Color BrilloCerca = new(0.95f, 1.22f, 0.72f);
	[Export] public float VelocidadMinima = 90f;
	[Export] public float Descanso = 1.4f;
	// Resting glow, 1 = as authored. A dark room (OscuridadDeSala) lowers it: they only light up near the player.
	public float Dormidos { get; set; } = 1f;
	[Export] public Color ColorEspora = new(0.78f, 0.95f, 0.66f);

	private sealed class Hongo
	{
		public Sprite2D Sprite;
		public PointLight2D Luz;
		public CpuParticles2D Estallido;
		public Color Brillo;
		public float Energia;
		public float Encendido;
		public float Espera;
	}

	private readonly List<Hongo> _hongos = new();
	private Player.Player _jugador;

	public override void _Ready()
	{
		if (GetNodeOrNull(RutaDeco) is not { } deco)
		{
			GD.PushWarning($"HongosVivos: no existe {RutaDeco} en {Owner?.Name}");
			return;
		}
		foreach (Node hijo in deco.GetChildren())
		{
			if (hijo is not Sprite2D sprite || !sprite.Name.ToString().StartsWith(Prefijo))
				continue;
			var luz = sprite.GetNodeOrNull<PointLight2D>("Luz");
			var hongo = new Hongo { Sprite = sprite, Luz = luz, Brillo = sprite.SelfModulate, Energia = luz?.Energy ?? 0f };
			Vector2 lugar = ToLocal(sprite.GlobalPosition);
			AddChild(Flotantes(lugar));
			hongo.Estallido = CrearEstallido(lugar);
			AddChild(hongo.Estallido);
			_hongos.Add(hongo);
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		if (!IsInstanceValid(_jugador))
			_jugador = GetTree().GetFirstNodeInGroup("player") as Player.Player;
		if (_jugador is null)
			return;

		float dt = (float)delta;
		foreach (Hongo h in _hongos)
		{
			Vector2 hacia = h.Sprite.GlobalPosition - _jugador.GlobalPosition;
			float distancia = hacia.Length();
			float meta = 1f - Mathf.SmoothStep(RadioLuz * 0.35f, RadioLuz, distancia);
			// Wakes quickly, falls asleep slowly: the trail behind the player stays lit for a moment.
			h.Encendido = Mathf.MoveToward(h.Encendido, meta, dt * (meta > h.Encendido ? 3.2f : 0.7f));
			h.Sprite.SelfModulate = h.Brillo * new Color(Dormidos, Dormidos, Dormidos).Lerp(BrilloCerca, h.Encendido);
			if (h.Luz is not null)
				h.Luz.Energy = h.Energia * Mathf.Lerp(Dormidos, LuzCerca, h.Encendido);

			h.Espera -= dt;
			bool roce = distancia < RadioEsporas && _jugador.Velocity.Length() > VelocidadMinima;
			bool golpe = _jugador.IsAttacking && distancia < RadioEsporas * 1.8f
				&& (Mathf.Abs(hacia.X) < 20f || hacia.X > 0f == _jugador.IsFacingRight);
			if (h.Espera > 0f || !(roce || golpe))
				continue;
			h.Espera = Descanso;
			float lado = roce ? Mathf.Sign(_jugador.Velocity.X) : (_jugador.IsFacingRight ? 1f : -1f);
			h.Estallido.Direction = new Vector2(lado * 0.8f, -1f);
			h.Estallido.Restart();
			Sfx.PlayIfExistsAt(h.Sprite, "World/Hongos", "Esporas", 400f);
			h.Encendido = 1f;
		}
	}

	private CpuParticles2D Flotantes(Vector2 lugar)
	{
		CpuParticles2D p = Base(lugar, 5, 5f, 0.15f);
		p.Preprocess = 5f;
		p.EmissionRectExtents = new Vector2(24f, 12f);
		p.Direction = Vector2.Up;
		p.Spread = 50f;
		p.InitialVelocityMin = 2f;
		p.InitialVelocityMax = 7f;
		return p;
	}

	private CpuParticles2D CrearEstallido(Vector2 lugar)
	{
		CpuParticles2D p = Base(lugar, 26, 2.6f, 0.01f);
		p.Emitting = false;
		p.OneShot = true;
		p.Explosiveness = 0.92f;
		p.EmissionRectExtents = new Vector2(14f, 6f);
		p.Spread = 48f;
		p.InitialVelocityMin = 40f;
		p.InitialVelocityMax = 125f;
		p.ScaleAmountMin = 1.5f;
		p.ScaleAmountMax = 3f;
		p.DampingMin = 40f;
		p.DampingMax = 70f;
		return p;
	}

	private CpuParticles2D Base(Vector2 lugar, int cantidad, float vida, float aparicion)
	{
		var rampa = new Gradient { Offsets = new[] { 0f, aparicion, 0.6f, 1f } };
		rampa.Colors = new[] { ColorEspora with { A = 0f }, ColorEspora, ColorEspora with { A = 0.7f }, ColorEspora with { A = 0f } };
		return new CpuParticles2D
		{
			Position = lugar + new Vector2(0f, -10f),
			Amount = cantidad,
			Lifetime = vida,
			EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
			Gravity = new Vector2(0f, -3f),
			ScaleAmountMin = 1f,
			ScaleAmountMax = 2f,
			ColorRamp = rampa,
			ZIndex = 2,
			Material = new CanvasItemMaterial
			{
				BlendMode = CanvasItemMaterial.BlendModeEnum.Add,
				LightMode = CanvasItemMaterial.LightModeEnum.Unshaded,
			},
		};
	}
}
