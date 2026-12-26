using Godot;

namespace Metroidvania.World;

// Cascada lejana, solo decorativa: va entre el fondo pintado (z -20) y las siluetas (z -9).
// El nodo es el nacimiento del agua (arriba, al centro) y el chorro cae Alto px desde ahi.
// Trae su propio parallax: se ve donde la pusiste cuando la camara esta frente al pie, y se
// despega de la sala a medida que te alejas. En el editor queda quieta.
// Para agua de primer plano (nadar, dano) usar ProceduralWater, no esta.
[Tool]
public partial class CascadaFondo : Node2D
{
	private const string ShaderPath = "res://resources/shaders/CascadaFondo.gdshader";

	private float _ancho = 90f;
	private float _alto = 600f;
	private float _altoBruma = 110f;
	private float _bruma = 0.5f;
	private float _velocidad = 90f;
	private float _opacidad = 0.6f;
	private float _semilla;
	private Color _colorAgua = new(0.30f, 0.46f, 0.40f);
	private Color _colorBrillo = new(0.62f, 0.80f, 0.70f);

	[Export(PropertyHint.Range, "6,600,1")]
	public float Ancho { get => _ancho; set { _ancho = Mathf.Max(6f, value); Armar(); } }

	[Export(PropertyHint.Range, "40,3000,1")]
	public float Alto { get => _alto; set { _alto = Mathf.Max(40f, value); Armar(); } }

	[Export(PropertyHint.Range, "10,500,1")]
	public float AltoBruma { get => _altoBruma; set { _altoBruma = Mathf.Max(10f, value); Armar(); } }

	[Export(PropertyHint.Range, "0,1,0.01")]
	public float Bruma { get => _bruma; set { _bruma = value; Armar(); } }

	// Pixeles por segundo. Lento = lejos y grande.
	[Export(PropertyHint.Range, "10,400,1")]
	public float Velocidad { get => _velocidad; set { _velocidad = value; Armar(); } }

	[Export(PropertyHint.Range, "0,1,0.01")]
	public float Opacidad { get => _opacidad; set { _opacidad = value; Armar(); } }

	// Cambia el dibujo, para que dos cascadas juntas no salgan iguales.
	[Export] public float Semilla { get => _semilla; set { _semilla = value; Armar(); } }

	[Export] public Color ColorAgua { get => _colorAgua; set { _colorAgua = value; Armar(); } }
	[Export] public Color ColorBrillo { get => _colorBrillo; set { _colorBrillo = value; Armar(); } }

	// 0 = pegada a la sala, 1 = pegada a la pantalla (lejisimos).
	[Export] public Vector2 Profundidad = new(0.6f, 0.25f);

	private ColorRect _agua;
	private Vector2 _origen;

	public override void _Ready()
	{
		_origen = GlobalPosition;
		// Despues de la camara, igual que ParallaxFollow: si no, la capa va un cuadro atrasada.
		ProcessPriority = 1000;
		SetProcess(!Engine.IsEditorHint());
		Armar();
	}

	public override void _Process(double delta)
	{
		Camera2D camara = GetViewport().GetCamera2D();
		if (camara is null)
			return;
		Vector2 pie = _origen + new Vector2(0f, _alto);
		GlobalPosition = _origen + (camara.GetScreenCenterPosition() - pie) * Profundidad;
	}

	private void Armar()
	{
		if (!IsInsideTree())
			return;
		if (_agua is null)
		{
			_agua = new ColorRect
			{
				MouseFilter = Control.MouseFilterEnum.Ignore,
				Material = new ShaderMaterial { Shader = GD.Load<Shader>(ShaderPath) },
			};
			AddChild(_agua, false, InternalMode.Front);
		}

		// La bruma se abre bastante mas que el chorro.
		var tamano = new Vector2(_ancho * 1.4f + _altoBruma * 1.6f, _alto);
		_agua.Size = tamano;
		_agua.Position = new Vector2(-tamano.X * 0.5f, 0f);

		var material = (ShaderMaterial)_agua.Material;
		material.SetShaderParameter("tamano", tamano);
		material.SetShaderParameter("ancho_agua", _ancho);
		material.SetShaderParameter("alto_bruma", _altoBruma);
		material.SetShaderParameter("bruma", _bruma);
		material.SetShaderParameter("velocidad", _velocidad);
		material.SetShaderParameter("opacidad", _opacidad);
		material.SetShaderParameter("semilla", _semilla);
		material.SetShaderParameter("color_agua", _colorAgua);
		material.SetShaderParameter("color_brillo", _colorBrillo);
	}
}
