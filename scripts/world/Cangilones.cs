using Godot;
using Metroidvania.Shared;

namespace Metroidvania.World;

// Noria de cangilones (bucket elevator) de la mina: una cadena sin fin entre dos ruedas dentadas
// con baldes colgados. En el lado de carga los baldes van derechos y se pisan (plataformas
// one-way que te llevan); al llegar a la rueda del final se vuelcan y te tiran, y vuelven dados
// vuelta por el otro lado, donde no se pisan. Obliga a plataformear con tiempo: subirse a un balde
// que pasa, saltar al siguiente o a una cornisa antes de que llegue arriba y vuelque.
//
// El nodo está en el centro de la rueda de partida (Rueda0). La otra rueda queda a `Largo` px
// hacia arriba (vertical) o hacia la derecha (horizontal). Vertical: la carga va por el lado
// `LadoCarga` (+1 derecha, -1 izquierda) y sube si Sentido = +1. Horizontal: la carga va por
// arriba y avanza a la derecha si Sentido = +1.
//
// Los baldes no rotan su cuerpo (un AnimatableBody2D que rota mientras lo pisás tira al jugador):
// solo rota el dibujo, y en las ruedas y en el lado de vuelta el balde no tiene colisión.
[Tool]
public partial class Cangilones : Node2D
{
	private float _largo = 320f;
	[Export(PropertyHint.Range, "64,4000,1,or_greater")]
	public float Largo { get => _largo; set { _largo = Mathf.Max(32f, value); QueueRedraw(); } }

	private bool _horizontal;
	[Export] public bool Horizontal { get => _horizontal; set { _horizontal = value; QueueRedraw(); } }

	private float _radio = 40f;
	[Export] public float Radio { get => _radio; set { _radio = Mathf.Max(8f, value); QueueRedraw(); } }

	private int _ladoCarga = 1;
	[Export(PropertyHint.Enum, "Izquierda:-1,Derecha:1")]
	public int LadoCarga { get => _ladoCarga; set { _ladoCarga = value < 0 ? -1 : 1; QueueRedraw(); } }

	[Export(PropertyHint.Enum, "Al reves:-1,Normal:1")] public int Sentido = 1;
	[Export] public int Baldes = 6;
	[Export] public float Velocidad = 55f;
	// Ancho de la parte pisable de cada balde.
	[Export] public float AnchoBalde = 68f;
	// Cuántos px antes de la rueda final el balde empieza a inclinarse (aviso) y vuelca.
	[Export] public float AvisoVuelco = 40f;
	// Adelanta la cadena estos segundos al cargar, para desfasar dos norias iguales.
	[Export] public float StartOffset;

	[ExportGroup("Arte")]
	[Export] public Texture2D ArteBalde;
	[Export] public Texture2D ArteRueda;
	[Export] public float EscalaBalde = 0.8f;
	// Fila del dibujo del balde (en px de la textura) donde está el borde que se pisa.
	[Export] public float BordeBalde = 10f;
	[Export] public float EscalaRueda = 0.75f;
	[Export] public Color ColorCadena = new(0.2f, 0.18f, 0.17f, 1f);

	// Sonido: el traqueteo de la cadena en loop (una fuente en el medio de la cadena) y un clac
	// metálico cada vez que un balde vuelca en la rueda final, que además marca el ritmo del salto.
	[ExportGroup("Sonido")]
	[Export] public string SonidoCategoria = "World/Doors";
	[Export] public string SonidoCadena = "Portcullis Gate";
	[Export] public string SonidoVuelco = "Lock Unlock";
	// Tramo parejo del clip de cadena que se repite (ver Elevator: mismo clip).
	[Export] public float CadenaLoopDesde = 1f;
	[Export] public float CadenaLoopHasta = 10f;
	[Export] public float CadenaVolumenDb = -10f;
	// Se suma a la mitad del largo: una noria larga se oye en todo su recorrido.
	[Export] public float CadenaDistancia = 500f;
	[Export] public float VuelcoVolumenDb = -8f;
	[Export] public float VuelcoDistancia = 450f;

	private sealed class Balde
	{
		public AnimatableBody2D Cuerpo;
		public CollisionShape2D Forma;
		public Sprite2D Dibujo;
		public float S;
		public bool EnCarga;
	}

	private readonly System.Collections.Generic.List<Balde> _baldes = new();
	private Sprite2D _rueda0, _rueda1;
	private float _avance;

	private Vector2 Eje => _horizontal ? Vector2.Right : Vector2.Up;
	// Hacia afuera del lado de carga.
	private Vector2 Normal => _horizontal ? Vector2.Up : new Vector2(_ladoCarga, 0f);
	private Vector2 Centro1 => Eje * _largo;
	private float Perimetro => 2f * _largo + 2f * Mathf.Pi * _radio;

	public override void _Ready()
	{
		if (Engine.IsEditorHint())
			return;
		_rueda0 = NuevaRueda(Vector2.Zero);
		_rueda1 = NuevaRueda(Centro1);
		float paso = Perimetro / Mathf.Max(1, Baldes);
		for (int i = 0; i < Baldes; i++)
			_baldes.Add(NuevoBalde(i * paso));
		_avance = StartOffset * Velocidad;
		Colocar(conSonido: false);
		IniciarSonidoCadena();
	}

	private Sprite2D NuevaRueda(Vector2 pos)
	{
		if (ArteRueda == null)
			return null;
		var s = new Sprite2D { Texture = ArteRueda, Position = pos, Scale = Vector2.One * EscalaRueda, TextureFilter = TextureFilterEnum.Nearest, ZIndex = -1 };
		AddChild(s);
		return s;
	}

	private Balde NuevoBalde(float s)
	{
		var b = new Balde { S = s };
		b.Cuerpo = new AnimatableBody2D { SyncToPhysics = true, CollisionMask = 0 };
		b.Forma = new CollisionShape2D
		{
			Shape = new RectangleShape2D { Size = new Vector2(AnchoBalde, 10f) },
			OneWayCollision = true,
			Position = new Vector2(0f, 5f),
		};
		b.Cuerpo.AddChild(b.Forma);
		if (ArteBalde != null)
		{
			b.Dibujo = new Sprite2D { Texture = ArteBalde, Scale = Vector2.One * EscalaBalde, TextureFilter = TextureFilterEnum.Nearest };
			// El borde del balde (lo que se pisa) arriba del sprite.
			b.Dibujo.Offset = new Vector2(0f, ArteBalde.GetHeight() * 0.5f - BordeBalde);
			b.Cuerpo.AddChild(b.Dibujo);
		}
		else
		{
			b.Cuerpo.AddChild(new Polygon2D
			{
				Color = new Color(0.4f, 0.32f, 0.25f),
				Polygon = new[] { new Vector2(-AnchoBalde / 2, 0), new Vector2(AnchoBalde / 2, 0), new Vector2(AnchoBalde / 3, 22), new Vector2(-AnchoBalde / 3, 22) },
			});
		}
		AddChild(b.Cuerpo);
		return b;
	}

	public override void _PhysicsProcess(double delta)
	{
		if (Engine.IsEditorHint())
			return;
		_avance += Velocidad * (float)delta;
		Colocar(conSonido: true);
	}

	private void IniciarSonidoCadena()
	{
		AudioStream stream = Sfx.Load(SonidoCategoria, SonidoCadena);
		if (stream is null)
			return;

		// Copia propia: el recurso cargado lo comparten las puertas, y marcarle el loop ahí las
		// haría repetirse a ellas también.
		stream = (AudioStream)stream.Duplicate();
		switch (stream)
		{
			case AudioStreamWav wav:
				int largo = (int)(wav.GetLength() * wav.MixRate);
				int desde = Mathf.Clamp((int)(CadenaLoopDesde * wav.MixRate), 0, largo);
				int hasta = Mathf.Clamp((int)(CadenaLoopHasta * wav.MixRate), desde + 1, largo);
				wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
				wav.LoopBegin = desde;
				wav.LoopEnd = hasta;
				break;
			case AudioStreamOggVorbis ogg:
				ogg.Loop = true;
				break;
			case AudioStreamMP3 mp3:
				mp3.Loop = true;
				break;
		}

		var cadena = new AudioStreamPlayer2D
		{
			Name = "SonidoCadena",
			Stream = stream,
			Position = Centro1 * 0.5f,
			VolumeDb = CadenaVolumenDb,
			MaxDistance = CadenaDistancia + _largo * 0.5f,
			Attenuation = 1.6f,
		};
		AddChild(cadena);
		// Cada noria arranca en otro punto del tramo, así dos cerca no suenan en fase.
		cadena.Play((float)GD.RandRange(CadenaLoopDesde, Mathf.Min(CadenaLoopHasta, (float)stream.GetLength())));
	}

	private void Colocar(bool conSonido = false)
	{
		float per = Perimetro;
		foreach (Balde b in _baldes)
		{
			float s = Mathf.PosMod(b.S + _avance * Sentido, per);
			Vector2 p = PuntoCadena(s, out float giro, out bool carga);
			// Dejó el tramo de carga: acaba de volcar en la rueda final.
			if (conSonido && b.EnCarga && !carga)
				Sfx.PlayAt(b.Cuerpo, SonidoCategoria, SonidoVuelco, VuelcoDistancia, VuelcoVolumenDb);
			b.EnCarga = carga;
			// En el lado de carga, cerca de la rueda final: se inclina y después vuelca.
			float aFinal = Sentido > 0 ? _largo - s : s;
			float incl = 0f;
			if (carga && aFinal < AvisoVuelco)
				incl = (1f - aFinal / AvisoVuelco) * 0.6f * (Sentido > 0 ? 1f : -1f) * (_horizontal ? 1f : -_ladoCarga);
			bool pisable = carga && aFinal > 6f && (Sentido > 0 ? s : _largo - s) > 6f;
			b.Forma.SetDeferred(CollisionShape2D.PropertyName.Disabled, !pisable);
			if (b.Dibujo != null)
				b.Dibujo.Rotation = carga ? incl : giro;
			b.Cuerpo.Position = p;
		}
		float vuelta = _avance * Sentido / _radio;
		if (_rueda0 != null) _rueda0.Rotation = vuelta;
		if (_rueda1 != null) _rueda1.Rotation = vuelta;
	}

	// Punto de la cadena a la distancia s (0 = rueda 0, lado de carga). `giro` = cuánto rota el
	// balde (0 derecho, π dado vuelta); `carga` = está en el tramo recto de carga.
	private Vector2 PuntoCadena(float s, out float giro, out bool carga)
	{
		Vector2 u = Eje, n = Normal;
		float arco = Mathf.Pi * _radio;
		carga = false;
		if (s < _largo)
		{
			carga = true;
			giro = 0f;
			return n * _radio + u * s;
		}
		s -= _largo;
		if (s < arco)
		{
			float a = s / _radio; // 0..π alrededor de la rueda 1, de n a -n
			giro = a;
			return Centro1 + n * Mathf.Cos(a) * _radio + u * Mathf.Sin(a) * _radio;
		}
		s -= arco;
		if (s < _largo)
		{
			giro = Mathf.Pi;
			return Centro1 - n * _radio - u * s;
		}
		s -= _largo;
		float b = s / _radio; // alrededor de la rueda 0, de -n a n
		giro = Mathf.Pi + b;
		return -n * Mathf.Cos(b) * _radio - u * Mathf.Sin(b) * _radio;
	}

	public override void _Draw()
	{
		// La cadena (dos tramos rectos y las dos medias vueltas) y, en el editor, las ruedas.
		Vector2 u = Eje, n = Normal;
		DrawLine(n * _radio, Centro1 + n * _radio, ColorCadena, 3f);
		DrawLine(-n * _radio, Centro1 - n * _radio, ColorCadena, 3f);
		float a0 = n.Angle();
		DrawArc(Vector2.Zero, _radio, a0, a0 + Mathf.Pi * (n.Cross(u) > 0 ? -1f : 1f), 16, ColorCadena, 3f); // por el lado de -u
		DrawArc(Centro1, _radio, a0, a0 + Mathf.Pi * (n.Cross(u) > 0 ? 1f : -1f), 16, ColorCadena, 3f); // por el lado de +u
		if (Engine.IsEditorHint())
		{
			DrawCircle(Vector2.Zero, 6f, Colors.Orange);
			DrawCircle(Centro1, 6f, Colors.Orange);
			DrawLine(n * (_radio + 20f), n * (_radio + 20f) + u * 40f * Sentido, Colors.Yellow, 2f);
		}
	}
}
