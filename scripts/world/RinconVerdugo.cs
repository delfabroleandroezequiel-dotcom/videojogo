using Godot;
using Metroidvania.Save;
using Metroidvania.Shared;

namespace Metroidvania.World;

// The executioner and the torcher by the corpse pile (InteriorCueva7Esmeralda). Quieto/Soltar are the
// main cues CinematicaVerdugo calls (StepCall): the pair stands still, face to face, while they talk,
// and goes back to its patrol afterwards. Outside the cinematic: the first time either of them spots
// the player the executioner says his line, and Delfrad has one sad thought when he walks past the
// bodies with nobody fighting him (once per save).
[GlobalClass]
public partial class RinconVerdugo : Node2D
{
	[Export] public NodePath Verdugo;
	[Export] public NodePath Antorcha;
	// The cinematic's zone: once the pair has noticed the player (he came in through another door)
	// or one of them is dead, the scene no longer makes sense and is turned off for this visit.
	[Export] public NodePath Zona;
	[Export] public string FraseVisto = "BARK_VERDUGO_VISTO";
	[Export] public float AlturaSubtitulo = 95f;

	[Export] public string FrasePila = "PENSAR_CADAVERES";
	// The strip of floor in front of the pile (global): the ledge above it doesn't count.
	[Export] public Rect2 ZonaPila = new(1085f, 450f, 310f, 180f);
	[Export] public float EsperaPila = 0.3f;

	private Enemy _verdugo;
	private Enemy _antorcha;
	private Area2D _zona;
	private bool _visto;
	private float _frentePila;

	public override void _Ready()
	{
		_verdugo = GetNodeOrNull<Enemy>(Verdugo);
		_antorcha = GetNodeOrNull<Enemy>(Antorcha);
		_zona = GetNodeOrNull<Area2D>(Zona);
	}

	public override void _PhysicsProcess(double delta)
	{
		if (Cinematic.Playing)
			return;
		if (!_visto && (!Vivo(_verdugo) || !Vivo(_antorcha) || EnPelea()))
		{
			_visto = true;
			_zona?.SetDeferred(Area2D.PropertyName.Monitoring, false);
			if (Vivo(_verdugo))
				Decir(_verdugo, FraseVisto);
		}
		MirarPila((float)delta);
	}

	private bool EnPelea() =>
		(Vivo(_verdugo) && _verdugo.PlayerDetected) || (Vivo(_antorcha) && _antorcha.PlayerDetected);

	private void MirarPila(float dt)
	{
		if (SaveManager.Instance.IsCutscenePlayed(FrasePila))
			return;
		var jugador = GetTree().GetFirstNodeInGroup("player") as Metroidvania.Player.Player;
		bool frente = jugador is not null && ZonaPila.HasPoint(jugador.GlobalPosition) && !EnPelea();
		_frentePila = frente ? _frentePila + dt : 0f;
		if (_frentePila < EsperaPila || Sfx.IsVoicePlaying)
			return;
		SaveManager.Instance.MarkCutscenePlayed(FrasePila);
		jugador.SayThought(new[] { FrasePila }, ignoreCooldown: true);
	}

	public void Quieto()
	{
		Plantar(_verdugo, _antorcha);
		Plantar(_antorcha, _verdugo);
	}

	public void Soltar()
	{
		if (Vivo(_verdugo))
			_verdugo.SetPhysicsProcess(true);
		if (Vivo(_antorcha))
			_antorcha.SetPhysicsProcess(true);
	}

	// Something big shifts under the gate, right after "what's down there": heard, never seen.
	public void AlgoAbajo() => Sfx.Play(this, "Bosses/AranaGigante", "Patas", -8f);

	private static void Plantar(Enemy quien, Enemy mirando)
	{
		if (!Vivo(quien) || !Vivo(mirando))
			return;
		quien.Velocity = Vector2.Zero;
		quien.SetPhysicsProcess(false);
		Cinematic.SpriteOf(quien)?.Play("idle");
		Cinematic.FaceActor(quien, mirando.GlobalPosition.X - quien.GlobalPosition.X);
	}

	private void Decir(Enemy quien, string clave)
	{
		AudioStream voz = Sfx.LoadVoice(clave);
		if (voz is not null)
		{
			var sonido = new AudioStreamPlayer2D { Stream = voz, MaxDistance = 900f, Attenuation = 1.6f, PanningStrength = 0.5f };
			quien.AddChild(sonido);
			sonido.Finished += sonido.QueueFree;
			sonido.Play();
		}
		FloatingSubtitle.Show(quien, clave, voz is null ? 2.2f : (float)voz.GetLength(), AlturaSubtitulo);
	}

	private static bool Vivo(Enemy e) =>
		IsInstanceValid(e) && e.IsInsideTree() && e.GetNodeOrNull<Stats>("Stats") is not { CurrentHealth: <= 0 };
}
