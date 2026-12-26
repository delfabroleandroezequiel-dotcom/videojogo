using System;
using Godot;
using Metroidvania.Shared;

namespace Metroidvania.World;

// Escupitajo de la serpiente en el escalón 3 de la carrera (2026-12-24). Se esquiva saltando o se
// devuelve con parry, y devuelto la empuja lejos. Vuela en el marco de la vagoneta (que va a 560 px/s):
// lo que importa es cuánto le falta para llegar al jugador, siempre el mismo tiempo de vuelo.
public partial class EscupitajoSerpiente : Node2D
{
	public MineCart Vagoneta;
	public Node2D Serpiente;
	public Action AlVolver;
	public float Vuelo = 0.8f;
	public int Danio = 15;

	private const float Radio = 26f;
	private static readonly Color Veneno = new(0.5f, 1f, 0.25f);
	private Vector2 _rel;      // posición respecto de la vagoneta (sobre la vía, sin su salto)
	private Vector2 _vel;
	private bool _devuelto;
	private float _edad;
	private CpuParticles2D _estela;

	private Vector2 Base => Vagoneta.PosicionEnVia;

	public override void _Ready()
	{
		ZIndex = 5;
		Texture2D punto = ErupcionSerpiente.Punto;
		CanvasItemMaterial aditivo = ErupcionSerpiente.Aditivo;
		AddChild(new Sprite2D { Texture = punto, Material = aditivo, Modulate = Veneno, Scale = new Vector2(1.05f, 0.8f) });
		AddChild(new Sprite2D { Texture = punto, Material = aditivo, Modulate = new Color(0.95f, 1f, 0.75f), Scale = new Vector2(0.45f, 0.36f) });
		AddChild(new PointLight2D { Texture = punto, Color = Veneno, Energy = 1.1f, TextureScale = 4f });
		var rampa = new Gradient();
		rampa.SetColor(0, Veneno with { A = 0.8f });
		rampa.SetColor(1, Veneno with { A = 0f });
		// En coordenadas locales: en el mundo, a 560 px/s, la estela saldría siempre para atrás.
		_estela = new CpuParticles2D
		{
			Texture = punto, Material = aditivo, Amount = 26, Lifetime = 0.35f, LocalCoords = true, Direction = Vector2.Left, Spread = 14f,
			EmissionShape = CpuParticles2D.EmissionShapeEnum.Sphere, EmissionSphereRadius = 9f, Gravity = new Vector2(0f, 160f),
			InitialVelocityMin = 120f, InitialVelocityMax = 280f, ScaleAmountMin = 0.12f, ScaleAmountMax = 0.42f, ColorRamp = rampa,
		};
		AddChild(_estela);
	}

	public void Lanzar(Vector2 boca, Vector2 objetivo)
	{
		_rel = boca - Base;
		_vel = (objetivo - boca) / Vuelo;
		GlobalPosition = boca;
	}

	public override void _PhysicsProcess(double delta)
	{
		float dt = (float)delta;
		_edad += dt;
		if (_edad > 2.5f || !IsInstanceValid(Vagoneta) || !Vagoneta.IsRolling)
		{
			QueueFree();
			return;
		}
		if (_devuelto)
		{
			if (!IsInstanceValid(Serpiente) || !Serpiente.Visible)
			{
				QueueFree();
				return;
			}
			// Vuelve derecho a la cabeza, más rápido de lo que vino.
			_rel = _rel.MoveToward(Serpiente.GlobalPosition - Base, 900f * dt);
			GlobalPosition = Base + _rel;
			if (GlobalPosition.DistanceTo(Serpiente.GlobalPosition) < 40f)
			{
				AlVolver?.Invoke();
				Reventar();
			}
			return;
		}
		_rel += _vel * dt;
		GlobalPosition = Base + _rel;
		if (PlayerReads.Find(this) is not { } jugador)
			return;
		// El cuerpo es alto: cuenta la distancia al segmento cabeza-pies, no solo al centro.
		Vector2 d = GlobalPosition - jugador.GlobalPosition;
		if (new Vector2(d.X, Mathf.Max(0f, Mathf.Abs(d.Y) - 14f)).Length() > Radio)
			return;
		if (ProjectileReflect.TryParry(jugador))
		{
			_devuelto = true;
			_edad = 0f;
			_estela.Direction = Vector2.Right;
			Modulate = ProjectileReflect.ReflectedModulate;
			return;
		}
		if (jugador.GetNodeOrNull<Stats>("Stats") is { IsInvulnerable: false } stats)
		{
			stats.TakeDamage(Danio, isProjectile: true, element: DamageElement.Poison);
			Reventar();
		}
	}

	private void Reventar()
	{
		Sfx.PlayAt(this, "Magic", "Waterspray", 1200f, -4f);
		ErupcionSerpiente.Salpicar(GetParent(), GlobalPosition, Vagoneta.RailVelocity.X);
		QueueFree();
	}
}
