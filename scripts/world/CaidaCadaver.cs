using Godot;

namespace Metroidvania.World;

// Brings a dead enemy's body down to the floor. The AI of every enemy stops the moment it dies
// (each _PhysicsProcess returns on IsQueuedForRemoval), so one killed mid-jump or mid-knockback
// stayed hanging in the air. Enemy adds this as a child of the body when it dies; it stays on after
// landing so the corpse also follows a moving platform or drops when a crumbling floor goes.
public partial class CaidaCadaver : Node
{
	// Player, Enemies and Companions: a corpse must not land on somebody's head.
	private const uint CapasDePersonajes = 0b1110;
	private const float VelocidadMaxima = 900f;
	private const float Frenado = 260f;
	// Falling this long without a floor: it went down a pit.
	private const float CaidaMaxima = 6f;

	public float Gravedad = 900f;

	private CharacterBody2D _cuerpo;
	private float _tiempoCayendo;

	public override void _Ready()
	{
		_cuerpo = GetParentOrNull<CharacterBody2D>();
		if (_cuerpo is null)
		{
			SetPhysicsProcess(false);
			return;
		}
		// World always on: a flyer may live without it.
		_cuerpo.CollisionMask = (_cuerpo.CollisionMask & ~CapasDePersonajes) | 1u;
	}

	public override void _PhysicsProcess(double delta)
	{
		float dt = (float)delta;
		Vector2 velocidad = _cuerpo.Velocity;
		bool enPiso = _cuerpo.IsOnFloor();
		velocidad.X = enPiso ? 0f : Mathf.MoveToward(velocidad.X, 0f, Frenado * dt);
		velocidad.Y = enPiso && velocidad.Y >= 0f ? 0f : Mathf.Min(velocidad.Y + Gravedad * dt, VelocidadMaxima);
		_cuerpo.Velocity = velocidad;
		_cuerpo.MoveAndSlide();

		_tiempoCayendo = _cuerpo.IsOnFloor() ? 0f : _tiempoCayendo + dt;
		if (_tiempoCayendo > CaidaMaxima)
			_cuerpo.QueueFree();
	}
}
