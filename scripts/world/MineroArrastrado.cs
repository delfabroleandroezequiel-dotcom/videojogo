using Godot;
using Metroidvania.Shared;

namespace Metroidvania.World;

// El minero sin piernas de la entrada de la carrera (2026-12-23): se arrastra alejándose de la vía, de
// a tirones, mientras avisa que no te subas (sus frases van en un VozAmbiente hijo). Al llegar a
// Recorrido se queda tirado respirando. Si igual te subís a la vagoneta, grita FraseAlSubir una vez.
// El dibujo mira hacia la izquierda, que es para donde se arrastra. Origen = el piso.
public partial class MineroArrastrado : Node2D
{
	[Export] public NodePath Vagoneta;
	[Export] public string FraseAlSubir = "";
	// Hasta dónde se arrastra (px hacia la izquierda) y cuánto avanza por segundo mientras tira.
	[Export] public float Recorrido = 90f;
	[Export] public float Velocidad = 16f;
	// Empieza a moverse cuando el jugador está así de cerca.
	[Export] public float Cerca = 420f;
	[Export] public float Descanso = 1.1f; // pausa agotada entre tirón y tirón

	private AnimatedSprite2D _sprite;
	private MineCart _vagoneta;
	private Node2D _jugador;
	private float _avanzado;
	private float _pausa;
	private float _reloj;
	private bool _grito;

	public override void _Ready()
	{
		_sprite = GetNode<AnimatedSprite2D>("Sprite");
		_vagoneta = Vagoneta is null || Vagoneta.IsEmpty ? null : GetNodeOrNull<MineCart>(Vagoneta);
		_sprite.AnimationFinished += () => _pausa = Descanso;
	}

	public override void _Process(double delta)
	{
		float dt = (float)delta;
		_jugador ??= GetTree().GetFirstNodeInGroup("player") as Node2D;
		if (_jugador is null)
			return;

		if (!_grito && FraseAlSubir != "" && _vagoneta is { JineteParado: true }
			&& _jugador.GlobalPosition.DistanceTo(GlobalPosition) < 900f) // no si arrancás en un punto de control
		{
			_grito = true;
			GetNodeOrNull("Voz")?.QueueFree(); // que no se pise con lo que venía murmurando
			AudioStream voz = Sfx.LoadVoice(FraseAlSubir);
			float largo = voz is null ? 2.2f : (float)voz.GetLength();
			if (voz is not null)
			{
				var p = new AudioStreamPlayer2D { Stream = voz, MaxDistance = 1400f, Attenuation = 1.2f };
				AddChild(p);
				p.Finished += p.QueueFree;
				p.Play();
			}
			FloatingSubtitle.Show(this, FraseAlSubir, largo, 48f);
		}

		if (_sprite.IsPlaying())
		{
			_avanzado += Velocidad * dt;
			Position += Vector2.Left * Velocidad * dt;
			return;
		}
		// Quieto entre tirones: respira.
		_reloj += dt;
		_sprite.Scale = new Vector2(1f, 1f + 0.025f * Mathf.Sin(_reloj * 5f));
		_pausa -= dt;
		if (_pausa <= 0f && _avanzado < Recorrido && _jugador.GlobalPosition.DistanceTo(GlobalPosition) < Cerca)
		{
			_sprite.Scale = Vector2.One;
			_sprite.Play("arrastra");
		}
	}
}
