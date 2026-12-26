using System.Collections.Generic;
using Godot;

namespace Metroidvania.World;

// One node per room: finds every crystal of the room's art and makes it catch the light. A glint
// sweeps the faces now and then (and when the player walks up to it), and small stars pop on the
// brightest edges. Nothing to place by hand.
[GlobalClass]
public partial class CristalesVivos : Node2D
{
	[Export] public NodePath RutaDeco = "../Arte/DecoCueva";
	[Export] public string Prefijo = "Cristales";
	[Export] public Shader Brillo;
	[Export] public float EsperaMinima = 3.5f;
	[Export] public float EsperaMaxima = 8f;
	[Export] public float DuracionBarrido = 0.75f;
	[Export] public float RadioJugador = 110f;
	[Export] public float DestellosPorSegundo = 0.55f; // per crystal
	// Their light, 1 = as authored. A dark room (OscuridadDeSala) lowers it; the glints stay.
	public float Dormidos { get; set; } = 1f;
	[Export] public Color ColorDestello = new(0.78f, 1f, 0.86f);

	private const float DuracionDestello = 0.55f;
	private const float DistanciaMaxima = 900f;
	private const int MaxPuntas = 14;

	private sealed class Cristal
	{
		public Sprite2D Sprite;
		public ShaderMaterial Material;
		public PointLight2D Luz;
		public float Energia;
		public float Fase;
		public float Espera;
		public float Barrido = -1f; // < 0 = resting
		public bool Cerca;
		public List<Vector2> Puntas;
	}

	private struct Destello
	{
		public Vector2 Lugar;
		public float Edad;
		public int Tamano;
	}

	private static readonly Dictionary<Texture2D, List<Vector2>> PuntasPorTextura = new();

	private readonly List<Cristal> _cristales = new();
	private readonly List<Destello> _destellos = new();
	private readonly RandomNumberGenerator _rng = new();
	private Node2D _jugador;
	private float _tiempo;

	public override void _Ready()
	{
		ZIndex = 2;
		Material = new CanvasItemMaterial
		{
			BlendMode = CanvasItemMaterial.BlendModeEnum.Add,
			LightMode = CanvasItemMaterial.LightModeEnum.Unshaded,
		};
		if (GetNodeOrNull(RutaDeco) is not { } deco)
		{
			GD.PushWarning($"CristalesVivos: no existe {RutaDeco} en {Owner?.Name}");
			return;
		}
		foreach (Node hijo in deco.GetChildren())
		{
			if (hijo is not Sprite2D { Texture: not null } sprite || !sprite.Name.ToString().StartsWith(Prefijo))
				continue;
			List<Vector2> puntas = BuscarPuntas(sprite.Texture);
			if (puntas.Count == 0)
				continue;
			var material = new ShaderMaterial { Shader = Brillo };
			sprite.Material = material;
			var luz = sprite.GetNodeOrNull<PointLight2D>("Luz");
			_cristales.Add(new Cristal
			{
				Sprite = sprite,
				Material = material,
				Luz = luz,
				Energia = luz?.Energy ?? 0f,
				Fase = _rng.RandfRange(0f, Mathf.Tau),
				Espera = _rng.RandfRange(0.3f, EsperaMaxima),
				Puntas = puntas,
			});
		}
	}

	public override void _Process(double delta)
	{
		if (!IsInstanceValid(_jugador))
			_jugador = GetTree().GetFirstNodeInGroup("player") as Node2D;
		if (_jugador is null)
			return;

		float dt = (float)delta;
		_tiempo += dt;
		foreach (Cristal c in _cristales)
		{
			float distancia = c.Sprite.GlobalPosition.DistanceTo(_jugador.GlobalPosition);
			if (distancia > DistanciaMaxima)
				continue;

			bool cerca = distancia < RadioJugador;
			if (cerca && !c.Cerca && c.Barrido < 0f)
				c.Espera = 0f;
			c.Cerca = cerca;

			c.Espera -= dt;
			if (c.Barrido < 0f && c.Espera <= 0f)
				c.Barrido = 0f;
			if (c.Barrido >= 0f)
			{
				c.Barrido += dt / DuracionBarrido;
				if (c.Barrido >= 1f)
				{
					c.Barrido = -1f;
					c.Espera = _rng.RandfRange(EsperaMinima, EsperaMaxima);
					Destellar(c, 4);
				}
			}

			float latido = 0.5f + 0.5f * Mathf.Sin(_tiempo * 1.3f + c.Fase);
			float pico = c.Barrido < 0f ? 0f : Mathf.Sin(c.Barrido * Mathf.Pi);
			c.Material.SetShaderParameter("paso", Mathf.Max(0f, c.Barrido));
			c.Material.SetShaderParameter("latido", latido);
			if (c.Luz is not null)
				c.Luz.Energy = c.Energia * Dormidos * (0.9f + 0.2f * latido + 0.35f * pico);

			if (_rng.Randf() < DestellosPorSegundo * dt)
				Destellar(c, 3);
		}

		for (int i = _destellos.Count - 1; i >= 0; i--)
		{
			Destello d = _destellos[i];
			d.Edad += dt;
			if (d.Edad >= DuracionDestello)
				_destellos.RemoveAt(i);
			else
				_destellos[i] = d;
		}
		QueueRedraw();
	}

	private void Destellar(Cristal c, int tamano)
	{
		Vector2 punta = c.Puntas[_rng.RandiRange(0, c.Puntas.Count - 1)];
		if (c.Sprite.FlipH)
			punta.X = -punta.X;
		if (c.Sprite.FlipV)
			punta.Y = -punta.Y;
		_destellos.Add(new Destello { Lugar = ToLocal(c.Sprite.ToGlobal(punta + c.Sprite.Offset)).Round(), Tamano = tamano });
	}

	// Four-pointed stars out of square pixels: they open, hold and close in whole steps.
	public override void _Draw()
	{
		foreach (Destello d in _destellos)
		{
			float vida = Mathf.Sin(d.Edad / DuracionDestello * Mathf.Pi);
			int largo = Mathf.RoundToInt(vida * d.Tamano);
			DrawRect(new Rect2(d.Lugar, Vector2.One), Colors.White with { A = vida });
			for (int i = 1; i <= largo; i++)
			{
				Color color = ColorDestello with { A = vida * (1f - (i - 1f) / (d.Tamano + 1f)) };
				DrawRect(new Rect2(d.Lugar + new Vector2(i, 0f), Vector2.One), color);
				DrawRect(new Rect2(d.Lugar + new Vector2(-i, 0f), Vector2.One), color);
				DrawRect(new Rect2(d.Lugar + new Vector2(0f, i), Vector2.One), color);
				DrawRect(new Rect2(d.Lugar + new Vector2(0f, -i), Vector2.One), color);
			}
		}
	}

	// The lightest pixels of the crystal (its lit edges), from the centre of the texture. The rock
	// base never qualifies, so a prop without crystal gets no stars.
	private static List<Vector2> BuscarPuntas(Texture2D textura)
	{
		if (PuntasPorTextura.TryGetValue(textura, out List<Vector2> listas))
			return listas;

		var candidatas = new List<(float Luz, Vector2I Lugar)>();
		Image imagen = textura.GetImage();
		if (imagen.IsCompressed())
			imagen.Decompress();
		for (int y = 0; y < imagen.GetHeight(); y++)
		for (int x = 0; x < imagen.GetWidth(); x++)
		{
			Color p = imagen.GetPixel(x, y);
			if (p.A > 0.9f && p.G > 0.75f && p.G - p.R > 0.15f)
				candidatas.Add((p.R + p.G + p.B, new Vector2I(x, y)));
		}
		candidatas.Sort((a, b) => b.Luz.CompareTo(a.Luz));

		var elegidas = new List<Vector2I>();
		foreach ((float _, Vector2I lugar) in candidatas)
		{
			if (elegidas.Count >= MaxPuntas)
				break;
			if (elegidas.TrueForAll(e => (e - lugar).LengthSquared() >= 16))
				elegidas.Add(lugar);
		}

		Vector2 centro = textura.GetSize() / 2f;
		var puntas = elegidas.ConvertAll(e => (Vector2)e - centro);
		PuntasPorTextura[textura] = puntas;
		return puntas;
	}
}
