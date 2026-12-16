using Godot;
using Metroidvania.Shared;

namespace Metroidvania.World;

// Ambiente de la Mina: un murcielago chico colgado del techo, durmiendo, que se mece apenas.
// Cuando el jugador se acerca sale volando lejos del jugador (aleteo, subida con vaiven) y se
// libera. Solo decoracion: no tiene colision ni hace dano. El nodo es el punto de agarre al techo.
public partial class MurcielagoDormido : AnimatedSprite2D
{
	[Export] public float FleeRadius = 150f;
	[Export] public float FlySpeed = 170f;
	[Export] public float FlyTime = 3.5f;
	[Export] public float SwayDegrees = 4f;

	private Node2D _player;
	private RandomNumberGenerator _rng = new();
	private bool _fleeing;
	private float _t;
	private float _phase;
	private Vector2 _dir;

	public override void _Ready()
	{
		_rng.Randomize();
		_phase = _rng.RandfRange(0f, Mathf.Tau);
		_player = GetTree().GetFirstNodeInGroup("player") as Node2D;
		Centered = true;
		Play("colgado");
		Offset = new Vector2(0f, SpriteFrames.GetFrameTexture("colgado", 0).GetHeight() / 2f);
	}

	public override void _Process(double delta)
	{
		float dt = (float)delta;
		_t += dt;
		if (!_fleeing)
		{
			Rotation = Mathf.DegToRad(SwayDegrees) * Mathf.Sin(_t * 1.3f + _phase);
			if (_player != null && GlobalPosition.DistanceTo(_player.GlobalPosition) < FleeRadius)
				Flee();
			return;
		}

		Position += _dir * FlySpeed * dt + new Vector2(0f, Mathf.Sin(_t * 14f) * 40f * dt);
		if (_t > FlyTime - 0.6f)
			Modulate = new Color(Modulate, Mathf.Max(0f, (FlyTime - _t) / 0.6f));
		if (_t >= FlyTime)
			QueueFree();
	}

	private void Flee()
	{
		_fleeing = true;
		_t = 0f;
		Rotation = 0f;
		float side = _player.GlobalPosition.X > GlobalPosition.X ? -1f : 1f;
		_dir = new Vector2(side, _rng.RandfRange(-0.7f, -0.2f)).Normalized();
		FlipH = side < 0f; // el sprite de vuelo mira a la derecha
		Offset = Vector2.Zero;
		// Volando cruza por delante de la roca (Roca z -2) pero detras del jugador (z 0): detras de
		// la roca casi no se veian.
		ZAsRelative = false;
		ZIndex = -1;
		Play("vuela");
		// Not every bat of a cluster screeches, or a colony taking off is a wall of noise.
		if (_rng.Randf() < 0.4f)
			Sfx.PlayAt(this, "Voice/Murcielago", "Ataque", volumeDb: -10f);
		SpeedScale = _rng.RandfRange(0.9f, 1.15f);
	}
}
