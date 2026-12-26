using System;
using Godot;
using Metroidvania.UI;

namespace Metroidvania.World;

public enum TipoSigno { Ninguno, Charla, Mision }

// Question mark floating over someone worth talking to: gold and lively when they have something for
// a quest (offer it, move it along or hand it in), pale and quiet when they only have a comment the
// player hasn't heard. The owner says which through Consulta; this only shows it. It hides in
// dialogue and in cinematics; while it is up, the owner leaves its key prompt out.
public partial class SignoNpc : Node2D
{
	private const string Escena = "res://scenes/world/Rehusables/SignoNpc.tscn";
	private const float IntervaloConsulta = 0.25f;

	[Export] public Texture2D TexturaMision;
	[Export] public Texture2D TexturaCharla;
	[Export] public Color BrilloMision = new(1f, 0.66f, 0.2f, 0.16f);
	[Export] public Color BrilloCharla = new(0.55f, 0.75f, 0.9f, 0.07f);
	[Export] public float AlfaCharla = 0.8f;
	[Export] public float EscalaMision = 1.3f;
	// Gap between the top of the head and the bottom of the sign.
	[Export] public float Separacion = 16f;
	[Export] public float Vaiven = 2.5f;
	// Seconds between the little hops of the quest sign.
	[Export] public float IntervaloSalto = 2.6f;

	private Func<TipoSigno> _consulta;
	private Func<bool> _apartarse;
	private AnimatedSprite2D _cuerpo;
	private Node2D _pivote;
	private Sprite2D _signo;
	private Sprite2D _brillo;
	private CpuParticles2D _chispas;
	private TipoSigno _tipo;
	private float _reloj;
	private float _fase;
	private float _salto;
	private bool _colocado;

	public TipoSigno Tipo => _tipo;

	// cuerpo: the character's sprite, to find the top of their head.
	public static SignoNpc Poner(Node2D duenio, AnimatedSprite2D cuerpo, Func<TipoSigno> consulta, Func<bool> apartarse)
	{
		var signo = GD.Load<PackedScene>(Escena).Instantiate<SignoNpc>();
		signo._consulta = consulta;
		signo._apartarse = apartarse;
		signo._cuerpo = cuerpo;
		duenio.AddChild(signo);
		return signo;
	}

	// The sign over this character, if any: its own child, or its CharlaAldeano's.
	public static SignoNpc De(Node2D personaje)
	{
		foreach (Node hijo in personaje.GetChildren())
		{
			if (hijo is SignoNpc signo)
				return signo;
			if (hijo is CharlaAldeano charla)
				return De(charla);
		}
		return null;
	}

	// World y of the top of the sign, with room for its bobbing and hops.
	public float BordeSuperiorY => GlobalPosition.Y - _signo.Texture.GetHeight() * _pivote.Scale.Y - Vaiven - 7f;

	public override void _Ready()
	{
		_pivote = GetNode<Node2D>("Pivote");
		_signo = GetNode<Sprite2D>("Pivote/Signo");
		_brillo = GetNode<Sprite2D>("Pivote/Brillo");
		_chispas = GetNode<CpuParticles2D>("Pivote/Chispas");
		Modulate = new Color(1f, 1f, 1f, 0f);
		_fase = GD.Randf() * Mathf.Tau;
		_salto = (float)GD.RandRange(0.5, IntervaloSalto);
	}

	public override void _Process(double delta)
	{
		if (_consulta is null)
			return;
		float dt = (float)delta;
		if (!_colocado)
		{
			_colocado = true;
			Position = new Vector2(0f, AlturaCabeza() - Separacion);
		}

		_reloj -= dt;
		if (_reloj <= 0f)
		{
			_reloj = IntervaloConsulta;
			Cambiar(_consulta());
		}

		bool visible = _tipo != TipoSigno.Ninguno && !_apartarse()
			&& DialogueBox.Instance?.IsOpen != true && !Cinematic.Playing;
		float alfa = !visible ? 0f : _tipo == TipoSigno.Mision ? 1f : AlfaCharla;
		Modulate = new Color(1f, 1f, 1f, Mathf.MoveToward(Modulate.A, alfa, dt * 4f));

		_fase += dt * 2.4f;
		_pivote.Position = new Vector2(0f, Mathf.Sin(_fase) * Vaiven);
		if (_tipo != TipoSigno.Mision)
			return;
		_brillo.Scale = Vector2.One * (0.6f + 0.1f * Mathf.Sin(_fase * 1.3f));
		_salto -= dt;
		if (_salto <= 0f)
		{
			_salto = IntervaloSalto;
			Saltar();
		}
	}

	private void Cambiar(TipoSigno tipo)
	{
		if (tipo == _tipo)
			return;
		_tipo = tipo;
		if (tipo == TipoSigno.Ninguno)
		{
			_chispas.Emitting = false;
			return;
		}
		bool mision = tipo == TipoSigno.Mision;
		_signo.Texture = mision ? TexturaMision : TexturaCharla;
		_signo.Offset = new Vector2(0f, -_signo.Texture.GetHeight() * 0.5f);
		_brillo.Modulate = mision ? BrilloMision : BrilloCharla;
		_chispas.Emitting = mision;
		_brillo.Scale = Vector2.One * 0.6f;
		_pivote.Scale = Vector2.One * (mision ? EscalaMision : 1f);
		_signo.Scale = Vector2.One;
		_signo.Modulate = Colors.White;
	}

	// A squash, a hop and a flash: "over here!".
	private void Saltar()
	{
		Tween t = _signo.CreateTween();
		t.TweenProperty(_signo, "scale", new Vector2(1.25f, 0.75f), 0.09f);
		t.TweenProperty(_signo, "scale", new Vector2(0.85f, 1.25f), 0.09f);
		t.Parallel().TweenProperty(_signo, "position:y", -7f, 0.14f).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
		t.Parallel().TweenProperty(_signo, "modulate", new Color(1.7f, 1.6f, 1.4f), 0.1f);
		t.TweenProperty(_signo, "position:y", 0f, 0.14f).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad);
		t.Parallel().TweenProperty(_signo, "scale", Vector2.One, 0.14f);
		t.Parallel().TweenProperty(_signo, "modulate", Colors.White, 0.3f);
	}

	// Top of the drawn body in the owner's space: the packs leave very different empty margins.
	private float AlturaCabeza()
	{
		const float porDefecto = -40f;
		SpriteFrames cuadros = _cuerpo?.SpriteFrames;
		if (cuadros is null || cuadros.GetFrameCount(_cuerpo.Animation) == 0)
			return porDefecto;
		Texture2D textura = cuadros.GetFrameTexture(_cuerpo.Animation, 0);
		Image imagen = textura?.GetImage();
		if (imagen is null)
			return porDefecto;
		if (imagen.IsCompressed())
			imagen.Decompress();
		float arriba = imagen.GetUsedRect().Position.Y + _cuerpo.Offset.Y;
		if (_cuerpo.Centered)
			arriba -= imagen.GetHeight() * 0.5f;
		return GetParent<Node2D>().ToLocal(_cuerpo.ToGlobal(new Vector2(0f, arriba))).Y;
	}
}
