using Godot;

namespace Metroidvania.World;

// Low mist that hugs the floor (slopes included) and opens where the player runs through it.
// Place the node at the TOP-LEFT of the stretch; it looks for ground within Ancho x Alto below it.
// The floor is measured in game, so the editor shows nothing but the node itself.
[GlobalClass]
public partial class NieblaBaja : Node2D
{
	private const int MaxHuecos = 12;
	private const float PasoAltura = 4f;
	// A height jump above this between two columns is a ledge, not a slope.
	private const float SaltoCornisa = 10f;
	private const float DesvanecerCornisa = 44f;
	private const uint CapaMundo = 1;

	[Export] public float Ancho = 600f;
	[Export] public float Alto = 160f;
	[Export] public float Espesor = 46f;
	[Export(PropertyHint.Range, "0,1,0.01")] public float Densidad = 0.35f;
	[Export] public Color Tinte = new(0.42f, 0.55f, 0.48f);
	[Export] public float RadioHueco = 46f;
	// Seconds the mist takes to close again behind the player.
	[Export] public float Cierre = 2.6f;

	private readonly Vector4[] _huecos = new Vector4[MaxHuecos];
	private ShaderMaterial _material;
	private Node2D _jugador;
	private Vector2 _ultimo = new(-9999f, -9999f);
	private int _siguiente;
	private bool _medida;

	public override void _Ready()
	{
		var capa = GetNode<ColorRect>("Capa");
		capa.Size = new Vector2(Ancho, Alto);
		capa.Visible = false;
		_material = (ShaderMaterial)capa.Material;
		_material.SetShaderParameter("tamano", capa.Size);
		_material.SetShaderParameter("espesor", Espesor);
		_material.SetShaderParameter("densidad", Densidad);
		_material.SetShaderParameter("tinte", Tinte);
	}

	public override void _PhysicsProcess(double delta)
	{
		// Collision shapes only answer rays once physics has stepped, hence not in _Ready.
		if (!_medida)
		{
			MedirPiso();
			return;
		}
		if (!IsInstanceValid(_jugador))
			_jugador = GetTree().GetFirstNodeInGroup("player") as Node2D;

		for (int i = 0; i < MaxHuecos; i++)
			_huecos[i].W = Mathf.MoveToward(_huecos[i].W, 0f, (float)delta / Cierre);

		if (_jugador is not null)
		{
			Vector2 p = ToLocal(_jugador.GlobalPosition) + new Vector2(0f, 14f);
			bool dentro = p.X > -RadioHueco && p.X < Ancho + RadioHueco && p.Y > 0f && p.Y < Alto;
			if (dentro && p.DistanceTo(_ultimo) > RadioHueco * 0.45f)
			{
				_huecos[_siguiente] = new Vector4(p.X, p.Y, RadioHueco, 1f);
				_siguiente = (_siguiente + 1) % MaxHuecos;
				_ultimo = p;
			}
		}
		_material.SetShaderParameter("huecos", _huecos);
	}

	private void MedirPiso()
	{
		_medida = true;
		int columnas = Mathf.Max(2, Mathf.CeilToInt(Ancho / PasoAltura));
		var imagen = Image.CreateEmpty(columnas, 1, false, Image.Format.Rgf);
		var pisos = new float[columnas];
		var espacio = GetWorld2D().DirectSpaceState;
		for (int i = 0; i < columnas; i++)
		{
			Vector2 desde = ToGlobal(new Vector2((i + 0.5f) * Ancho / columnas, 0f));
			var golpe = espacio.IntersectRay(PhysicsRayQueryParameters2D.Create(desde, desde + new Vector2(0f, Alto), CapaMundo));
			// No ground in reach: a height past the rect tells the shader to draw nothing there.
			pisos[i] = golpe.Count > 0 ? ToLocal(golpe["position"].AsVector2()).Y : Alto * 2f;
		}
		// R = floor height, G = how much mist: it thins out toward a drop instead of being cut off there.
		int alcance = Mathf.CeilToInt(DesvanecerCornisa * columnas / Ancho);
		for (int i = 0; i < columnas; i++)
		{
			float cantidad = 1f;
			for (int lado = -1; lado <= 1; lado += 2)
			{
				for (int k = 1; k <= alcance; k++)
				{
					int j = i + lado * k;
					if (j < 0 || j >= columnas)
						break;
					float salto = pisos[j] - pisos[j - lado];
					if (salto > SaltoCornisa)
						cantidad = Mathf.Min(cantidad, (k - 1f) / alcance);
					if (Mathf.Abs(salto) > SaltoCornisa)
					{
						if (k == 1)
							cantidad = 0f;
						break;
					}
				}
			}
			imagen.SetPixel(i, 0, new Color(pisos[i], cantidad, 0f));
		}
		_material.SetShaderParameter("alturas", ImageTexture.CreateFromImage(imagen));
		GetNode<ColorRect>("Capa").Visible = true;
	}
}
