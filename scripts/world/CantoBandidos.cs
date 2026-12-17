using Godot;

namespace Metroidvania.World;

// Bandidos cantando a coro junto a la fogata (InteriorCueva1Esmeralda, 2026-12-16). Cada cantor canta
// con su propia voz desde donde está parado (posicional, se apaga con la distancia). Las voces son
// tomas sueltas de ElevenLabs (la primera versión, un tema coral de ElevenLabs Music, sonaba a OST).
//
// Sincronía: cada toma canta a su ritmo, así que dejadas solas se separan casi un segundo para el
// estribillo. Por eso esto hace de director: corta la canción en versos (Marcas: segundo en que
// empieza cada verso dentro de la toma, sacado de los tiempos por palabra que da ElevenLabs, más el
// final) y arranca cada verso en todas las voces a la vez. El verso siguiente espera al más lento.
//   Voces: dos tomas por voz, seguidas (voz 0 = Voces[0..1], voz 1 = Voces[2..3], ...); Marcas igual.
//   La voz i la canta Cantores[i]; las que sobran salen de este nodo (alguien junto al fuego).
//   Oyentes (el perro) no cantan, pero si te ven también cortan el canto.
// Se corta del todo, con un fundido corto, cuando un cantor u oyente detecta al jugador, recibe un
// golpe o muere, y no vuelve.
[GlobalClass]
public partial class CantoBandidos : Node2D
{
	[Export] public NodePath[] Cantores = { };
	[Export] public AudioStream[] Voces = { };
	[Export] public string[] Marcas = { };
	[Export] public NodePath[] Oyentes = { };
	[Export] public int TomasPorVoz = 2;
	[Export] public float VolumenDb = -2f;
	[Export] public float MaxDistance = 900f;
	// Más alto = se apaga más rápido al alejarse (la de Godot por defecto es 1).
	[Export] public float Atenuacion = 1.6f;
	// Pequeño desorden humano: cuánto puede atrasarse cada voz al entrar en un verso.
	[Export] public float Arrastre = 0.06f;
	[Export] public float PausaMin = 1.5f;
	[Export] public float PausaMax = 3.5f;
	[Export] public float FundidoCorte = 0.35f;

	private sealed class Voz
	{
		public AudioStreamPlayer2D Player;
		public int Primera;      // índice de su primera toma en Voces/Marcas
		public float[] Marcas;   // de la toma elegida en esta vuelta
		public float Entra = -1; // segundos hasta entrar en el verso actual (<0: ya entró)
		public float CortaEn;    // posición de la toma en la que termina el verso actual
	}

	private readonly System.Collections.Generic.List<Node2D> _vigilan = new();
	private readonly System.Collections.Generic.List<Voz> _voces = new();
	private readonly RandomNumberGenerator _rng = new();
	private int _verso = -1;
	private float _espera = 0.3f;
	private bool _cortado;

	public override void _Ready()
	{
		_rng.Randomize();
		int nVoces = TomasPorVoz > 0 ? Voces.Length / TomasPorVoz : 0;
		for (int i = 0; i < nVoces; i++)
		{
			Node2D cantor = i < Cantores.Length ? GetNodeOrNull<Node2D>(Cantores[i]) : this;
			if (cantor is null)
				continue;
			var p = new AudioStreamPlayer2D
			{
				VolumeDb = VolumenDb + _rng.RandfRange(-1.5f, 1.5f), MaxDistance = MaxDistance,
				Attenuation = Atenuacion, Bus = AudioServer.GetBusIndex("SFX") < 0 ? "Master" : "SFX",
			};
			// Hijo del cantor: la voz sale de él y lo sigue si se mueve.
			cantor.CallDeferred(Node.MethodName.AddChild, p);
			_voces.Add(new Voz { Player = p, Primera = i * TomasPorVoz });
		}
		foreach (var ruta in System.Linq.Enumerable.Concat(Cantores, Oyentes))
		{
			if (GetNodeOrNull<Node2D>(ruta) is not { } n)
				continue;
			_vigilan.Add(n);
			if (n is Enemy { Stats: { } stats })
				stats.HitTaken += _ => Cortar();
		}
	}

	private static float[] LeerMarcas(string s) =>
		System.Array.ConvertAll(s.Split(','), x => float.Parse(x.Trim(), System.Globalization.CultureInfo.InvariantCulture));

	// Elige una toma por voz para la vuelta que empieza.
	private void NuevaVuelta()
	{
		foreach (var v in _voces)
		{
			int t = v.Primera + _rng.RandiRange(0, TomasPorVoz - 1);
			v.Player.Stream = Voces[t];
			v.Marcas = LeerMarcas(Marcas[t]);
		}
	}

	// Arranca el verso k en todas las voces; devuelve cuánto dura (el de la voz más lenta).
	private float EmpezarVerso(int k)
	{
		float dura = 0f;
		foreach (var v in _voces)
		{
			if (k + 1 >= v.Marcas.Length)
				continue;
			v.CortaEn = v.Marcas[k + 1];
			v.Entra = _rng.RandfRange(0f, Arrastre);
			dura = Mathf.Max(dura, v.Marcas[k + 1] - v.Marcas[k] + v.Entra);
		}
		return dura;
	}

	public override void _Process(double delta)
	{
		if (_cortado || !Vigilar())
			return;
		float dt = (float)delta;

		foreach (var v in _voces)
		{
			if (!v.Player.IsInsideTree())
				continue;
			if (v.Entra >= 0f && (v.Entra -= dt) < 0f)
				v.Player.Play(v.Marcas[_verso]);
			else if (v.Player.Playing && v.Player.GetPlaybackPosition() >= v.CortaEn)
				v.Player.Stop();
		}

		if ((_espera -= dt) > 0f)
			return;
		if (_verso < 0)
			NuevaVuelta();
		_verso++;
		int versos = _voces.Count > 0 ? _voces[0].Marcas.Length - 1 : 0;
		if (_verso < versos)
			_espera = EmpezarVerso(_verso);
		else
		{
			_verso = -1;
			_espera = _rng.RandfRange(PausaMin, PausaMax);
		}
	}

	// false si alguien vio al jugador (y entonces corta).
	private bool Vigilar()
	{
		foreach (var n in _vigilan)
		{
			if (!IsInstanceValid(n) || n.IsQueuedForDeletion()
				|| n is Enemy e && (e.PlayerDetected || e.Stats is { CurrentHealth: <= 0 }))
			{
				Cortar();
				return false;
			}
		}
		return true;
	}

	private void Cortar()
	{
		if (_cortado)
			return;
		_cortado = true;
		foreach (var v in _voces)
		{
			var p = v.Player;
			if (!IsInstanceValid(p) || !p.IsInsideTree())
				continue;
			var t = p.CreateTween();
			t.TweenProperty(p, "volume_db", -60f, FundidoCorte);
			t.TweenCallback(Callable.From(p.Stop));
		}
	}
}
