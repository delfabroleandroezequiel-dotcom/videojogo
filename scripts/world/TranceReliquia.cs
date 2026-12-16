using System.Threading.Tasks;
using Godot;
using Metroidvania.Save;
using Metroidvania.Shared;
using Metroidvania.UI;

namespace Metroidvania.World;

// Touching a relic (first: the silver bracelet of the bandit leader, MinaN13). Like the Matheo
// flash, but nobody leaves the room: a white jolt, the screen goes black, two giant eyes open in the
// dark (a god — Jeky, never named), an old voice says one line, violet smoke swallows everything as
// if falling into a trance and — bang — back in the arena, the shadow essence bar lit and a few
// signs on how the shadow works. Owned by whoever spawns it (not an autoload); frees itself.
public partial class TranceReliquia : CanvasLayer
{
	[Export] public string PersistenceId = "trance_pulsera_plata";
	[Export] public Texture2D Ojo = GD.Load<Texture2D>("res://assets/external/Chars/PixelLab/JefesMina/TrancePulsera/ojo_dios.png");
	[Export] public string VozKey = "CIN_PULSERA_VOZ";
	[Export] public Color Violeta = new(0.55f, 0.25f, 0.95f, 1f);
	// Signs shown one after the other once back in the room: (text key, actions whose keys fill {0}, {1}...).
	[Export] public string[] Carteles = { "TUTO_SOMBRA_1", "TUTO_SOMBRA_2", "TUTO_SOMBRA_3" };
	[Export] public float SegundosPorCartel = 5.5f;

	private static readonly string[][] AccionesCarteles = { new[] { "spell" }, System.Array.Empty<string>(), new[] { "spell2" } };

	private ColorRect _negro;
	private ColorRect _blanco;
	private ColorRect _humoTinte;
	private Node2D _ojos;
	private Label _texto;

	public static bool YaVisto(string id) => SaveManager.Instance.IsCutscenePlayed(id);

	public override void _Ready()
	{
		Layer = 110;
		ProcessMode = ProcessModeEnum.Always;
		_negro = Pantalla(new Color(0f, 0f, 0f, 0f));
		_ojos = new Node2D { Name = "Ojos", Modulate = new Color(1f, 1f, 1f, 0f) };
		AddChild(_ojos);
		_humoTinte = Pantalla(new Color(Violeta.R * 0.5f, Violeta.G * 0.4f, Violeta.B * 0.6f, 0f));
		_texto = new Label
		{
			HorizontalAlignment = HorizontalAlignment.Center,
			Modulate = new Color(1f, 1f, 1f, 0f),
		};
		_texto.AddThemeColorOverride("font_color", new Color(0.82f, 0.7f, 1f));
		_texto.AddThemeFontSizeOverride("font_size", 26);
		AddChild(_texto);
		_blanco = Pantalla(new Color(1f, 1f, 1f, 0f));
	}

	private ColorRect Pantalla(Color c)
	{
		var r = new ColorRect { Color = c, MouseFilter = Control.MouseFilterEnum.Ignore };
		r.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		AddChild(r);
		return r;
	}

	public async Task Reproducir()
	{
		var player = GetTree().GetFirstNodeInGroup("player") as Metroidvania.Player.Player;
		SaveManager.Instance.MarkCutscenePlayed(PersistenceId);
		player?.HoldForCutscene(true);
		Vector2 vista = GetViewport().GetVisibleRect().Size;

		// The jolt: two white bursts and the room is gone.
		await Destello(0.05f, 0.8f, 0.15f);
		await Esperar(0.12f);
		await Destello(0.04f, 1f, 0f);
		_negro.Color = Colors.Black;
		await Fundir(_blanco, 0f, 0.5f);
		await Esperar(0.9f);

		// Two giant eyes open in the dark: the lids part from a slit, slowly.
		ArmarOjos(vista);
		Tween abrir = CreateTween().SetParallel();
		abrir.TweenProperty(_ojos, "modulate:a", 1f, 0.6f);
		foreach (Node n in _ojos.GetChildren())
			if (n is Sprite2D ojo)
				abrir.TweenProperty(ojo, "scale:y", ojo.Scale.X, 1.6f).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
		Sfx.Play(this, "World/Trance", "Ojos Dios");
		await ToSignal(abrir, Tween.SignalName.Finished);
		Respirar();
		await Esperar(0.7f);

		// The old voice. No name: whoever it is, it sounds like Delfrad grown old.
		AudioStream voz = Sfx.LoadVoice(VozKey);
		if (voz is not null)
			Sfx.PlayVoice(this, VozKey);
		_texto.Text = TranslationServer.Translate(VozKey);
		_texto.Size = new Vector2(vista.X, 40f);
		_texto.Position = new Vector2(0f, vista.Y * 0.8f);
		await Fundir(_texto, 1f, 0.5f, "modulate:a");
		await Esperar((voz is not null ? (float)voz.GetLength() : 2f) + 1.2f);

		// The trance: violet smoke rises and swallows the eyes.
		Humo(vista);
		Tween trance = CreateTween().SetParallel();
		trance.TweenProperty(_humoTinte, "color:a", 0.85f, 2.2f).SetTrans(Tween.TransitionType.Sine);
		trance.TweenProperty(_texto, "modulate:a", 0f, 1f);
		trance.TweenProperty(_ojos, "modulate", new Color(1.6f, 1.2f, 2f, 0f), 2.4f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.In);
		trance.TweenProperty(_ojos, "scale", _ojos.Scale * 1.25f, 2.4f);
		await ToSignal(trance, Tween.SignalName.Finished);

		// Bang: back in the room.
		_blanco.Color = Colors.White;
		_negro.Visible = false;
		_humoTinte.Visible = false;
		_ojos.Visible = false;
		foreach (Node n in GetChildren())
			if (n is CpuParticles2D p)
				p.QueueFree();
		Sfx.Play(this, "World/Trance", "Vuelta Trance");
		player?.ShakeCamera(10f, 0.45f);
		player?.RevealShadowEssenceBar();
		await Fundir(_blanco, 0f, 0.7f);
		player?.HoldForCutscene(false);

		await MostrarCarteles();
		QueueFree();
	}

	private void ArmarOjos(Vector2 vista)
	{
		if (Ojo is null)
			return;
		// Each eye a bit under half the screen wide; a slit to start (scale.y tiny).
		float escala = vista.X * 0.42f / Ojo.GetWidth();
		_ojos.Position = new Vector2(vista.X / 2f, vista.Y * 0.42f);
		for (int i = 0; i < 2; i++)
		{
			_ojos.AddChild(new Sprite2D
			{
				Texture = Ojo,
				TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
				FlipH = i == 1,
				Position = new Vector2((i == 0 ? -1f : 1f) * vista.X * 0.24f, 0f),
				Scale = new Vector2(escala, escala * 0.03f),
			});
		}
	}

	// The eyes breathe and drift a little while they look at you.
	private void Respirar()
	{
		Tween t = _ojos.CreateTween().SetLoops();
		t.TweenProperty(_ojos, "scale", new Vector2(1.03f, 1.03f), 1.4f).SetTrans(Tween.TransitionType.Sine);
		t.TweenProperty(_ojos, "scale", Vector2.One, 1.4f).SetTrans(Tween.TransitionType.Sine);
	}

	private void Humo(Vector2 vista)
	{
		var humo = new CpuParticles2D
		{
			Amount = 90,
			Lifetime = 2.6f,
			Position = new Vector2(vista.X / 2f, vista.Y + 40f),
			EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
			EmissionRectExtents = new Vector2(vista.X / 2f, 20f),
			Direction = Vector2.Up,
			Spread = 25f,
			Gravity = Vector2.Zero,
			InitialVelocityMin = 160f,
			InitialVelocityMax = 340f,
			ScaleAmountMin = 3f,
			ScaleAmountMax = 7f,
			Texture = GD.Load<Texture2D>("res://resources/particles/SoftDotGradient.tres"),
			Color = new Color(Violeta.R, Violeta.G, Violeta.B, 0.45f),
			Emitting = true,
		};
		AddChild(humo);
		MoveChild(humo, _humoTinte.GetIndex());
	}

	private async Task MostrarCarteles()
	{
		var escena = GD.Load<PackedScene>("res://scenes/ui/TutorialHint.tscn");
		if (escena is null || Carteles.Length == 0)
			return;
		var cartel = escena.Instantiate<TutorialHint>();
		GetParent()?.AddChild(cartel);
		for (int i = 0; i < Carteles.Length; i++)
		{
			cartel.ShowHint(Carteles[i], i < AccionesCarteles.Length ? AccionesCarteles[i] : null);
			await Esperar(SegundosPorCartel);
		}
		cartel.QueueFree();
	}

	private async Task Destello(float subida, float pico, float bajada)
	{
		Tween t = CreateTween();
		t.TweenProperty(_blanco, "color:a", pico, subida);
		if (bajada > 0f)
			t.TweenProperty(_blanco, "color:a", 0f, bajada);
		await ToSignal(t, Tween.SignalName.Finished);
	}

	private async Task Fundir(CanvasItem nodo, float alfa, float segundos, string propiedad = "color:a")
	{
		Tween t = CreateTween();
		t.TweenProperty(nodo, propiedad, alfa, segundos);
		await ToSignal(t, Tween.SignalName.Finished);
	}

	private async Task Esperar(float s) => await ToSignal(GetTree().CreateTimer(s, true), SceneTreeTimer.SignalName.Timeout);
}
