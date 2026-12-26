using Godot;
using Metroidvania.Player;
using Metroidvania.Shared;

namespace Metroidvania.World;

// Wall of smoke and fire that covers the screen from top to bottom and rolls in from the right during
// the opening's escape run, so standing still is not an option. It paces itself to the player: far
// away it closes in faster than they run, on their heels it slows down a little, so a clean run
// stays ahead and any stop is felt. Inside it the player burns; running out of it is possible.
// BurningMap creates it, places it and says where it must stop.
public partial class MuroDeFuego : Node2D
{
	[ExportGroup("Persecución")]
	// Player's run speed is 200.
	[Export] public float VelocidadLejos = 270f;
	[Export] public float VelocidadCerca = 160f;
	[Export] public float DistanciaCerca = 150f;
	[Export] public float DistanciaLejos = 480f;
	// Seconds it burns in place once the player has control, before rolling in.
	[Export] public float Espera = 0.6f;

	[ExportGroup("Daño")]
	// How deep into the front (px) it starts to burn, and how much of the max health per tick.
	[Export] public float Profundidad = 25f;
	[Export] public float DanioPorTick = 0.2f;
	[Export] public float IntervaloTick = 0.3f;

	[ExportGroup("Sonido")]
	[Export] public float VolumenCercaDb = 2f;
	[Export] public float VolumenLejosDb = -16f;

	// World x it never goes past (the way out has to stay reachable).
	public float LimiteX = float.MinValue;

	private static readonly Vector2 Tamano = new(1700f, 1000f);
	private const float Adelanto = 330f;

	private ColorRect _capa;
	private ShaderMaterial _material;
	private AudioStreamPlayer _sonido;
	private Node2D _llamas;
	private Metroidvania.Player.Player _player;
	private float _espera;
	private float _tick;
	private float _temblor;
	private float _piso;
	private bool _pisoListo;

	public override void _Ready()
	{
		_capa = GetNode<ColorRect>("Capa");
		_material = (ShaderMaterial)_capa.Material;
		_llamas = GetNode<Node2D>("Llamas");
		_sonido = GetNode<AudioStreamPlayer>("Sonido");
		_sonido.VolumeDb = VolumenLejosDb;
		_sonido.Finished += () => _sonido.Play();
		_capa.Size = Tamano;
		_material.SetShaderParameter("tamano", Tamano);
		_espera = Espera;
		// Not all the campfires dancing in step.
		foreach (Node hijo in _llamas.GetChildren())
			if (hijo is AnimatedSprite2D llama)
				llama.SetFrameAndProgress(GD.RandRange(0, llama.SpriteFrames.GetFrameCount(llama.Animation) - 1), GD.Randf());
	}

	public override void _PhysicsProcess(double delta)
	{
		if (!IsInstanceValid(_player))
			_player = GetTree().GetFirstNodeInGroup("player") as Metroidvania.Player.Player;
		if (_player is null)
			return;
		float dt = (float)delta;
		SeguirPiso(dt);

		float distancia = GlobalPosition.X - _player.GlobalPosition.X;
		float cerca = 1f - Mathf.Clamp(distancia / DistanciaLejos, 0f, 1f);
		_sonido.VolumeDb = Mathf.Lerp(VolumenLejosDb, VolumenCercaDb, cerca);

		if (Cinematic.Playing || SceneFader.IsChangingScene)
			return;
		_espera -= dt;
		if (_espera > 0f)
			return;

		float ritmo = Mathf.Clamp((distancia - DistanciaCerca) / (DistanciaLejos - DistanciaCerca), 0f, 1f);
		float x = GlobalPosition.X - Mathf.Lerp(VelocidadCerca, VelocidadLejos, ritmo) * dt;
		GlobalPosition = new Vector2(Mathf.Max(x, Mathf.Min(LimiteX, GlobalPosition.X)), GlobalPosition.Y);

		_temblor -= dt;
		if (_temblor <= 0f && cerca > 0.35f)
		{
			_temblor = 0.5f;
			_player.ShakeCamera(cerca * 2.2f, 0.5f);
		}
		Quemar(dt);
	}

	private void Quemar(float dt)
	{
		_tick -= dt;
		if (_tick > 0f || _player.GlobalPosition.X < GlobalPosition.X + Profundidad)
			return;
		_tick = IntervaloTick;
		var stats = _player.GetNode<Stats>("Stats");
		stats.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(stats.MaxHealth * DanioPorTick)), element: DamageElement.Fire,
			ignoreInvulnerability: true, armInvulnerability: false);
	}

	// The flames stand on the ground under the front. The search starts from the wall's own last floor,
	// never from the player's height: jumping (or a roof overhead) must not lift the fire. Pits deeper
	// than ProfundidadPiso are crossed at the same height.
	private const float EscalonPiso = 70f;
	private const float ProfundidadPiso = 170f;

	private void SeguirPiso(float dt)
	{
		if (!_pisoListo)
		{
			// First time: straight down from where the player came in.
			if (BurningMap.GroundBelow(this, _player.GlobalPosition, 700f) is not { } suelo)
				return;
			_piso = suelo.Y;
			_pisoListo = true;
		}
		float objetivo = BurningMap.GroundBelow(this, new Vector2(GlobalPosition.X + 40f, _piso - EscalonPiso), EscalonPiso + ProfundidadPiso)?.Y ?? _piso;
		_piso = Mathf.Lerp(_piso, objetivo, 1f - Mathf.Exp(-5f * dt));
		_llamas.GlobalPosition = new Vector2(GlobalPosition.X, _piso);
	}

	// Drawn after the camera moved, so the curtain always spans the whole height of the view.
	public override void _Process(double delta)
	{
		float centroY = GetViewport().GetCamera2D()?.GetScreenCenterPosition().Y ?? GlobalPosition.Y;
		var esquina = new Vector2(GlobalPosition.X - Adelanto, centroY - Tamano.Y * 0.5f);
		_capa.GlobalPosition = esquina;
		_material.SetShaderParameter("origen", esquina);
		_material.SetShaderParameter("frente", GlobalPosition.X);
		_material.SetShaderParameter("piso", _piso);
	}
}
