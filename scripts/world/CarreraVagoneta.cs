using System.Collections.Generic;
using System.Linq;
using Godot;
using Metroidvania.Save;

namespace Metroidvania.World;

// La carrera de vagoneta (2026-12-18): un solo mapa largo, todo horizontal, que baja en tres escalones.
// Este nodo lleva los puntos de control (sus hijos PuntoControlVagoneta): marca el último que pasó la
// vagoneta en SaveManager (solo en la sesión) y, si el jugador murió en la carrera, lo vuelve a poner
// ahí arriba de la vagoneta, ya andando. Al llegar al final los borra.
// Caerse de la vagoneta (pisar cualquier cosa que no sea la vagoneta, quedar debajo de la vía o
// quedarse atrás) también vuelve al punto de control
// con la vagoneta: sin esto, el veneno te devolvía al último piso firme y la vagoneta seguía sola.
// También arma la sensación de velocidad: postes detrás de la vía y siluetas delante, que pasan rápido.
public partial class CarreraVagoneta : Node2D
{
	[Export] public NodePath Vagoneta;
	// Separación de los postes de atrás y de las siluetas de adelante (px).
	[Export] public float CadaPoste = 224f;
	[Export] public float CadaSilueta = 1150f;
	// Solo para probar (en builds de debug): arrancar la carrera directo en el punto de control N
	// (1, 2 o 3; 0 = normal). Ponerlo en 0 antes de exportar no hace falta: en release se ignora.
	[Export(PropertyHint.Range, "0,3")] public int EmpezarEnPuntoControl;

	// El primer escalón va más lento (2026-12-25, autor): vigas y escombros no avisan con un ruido como los
	// géiseres, y a velocidad plena aparecían de golpe. Va subiendo, y en la caída llega a la de siempre.
	[Export] public float VelocidadInicio = 380f;
	[Export] public float VelocidadFinTramo1 = 470f;
	private float _velocidadPlena;
	private float _origenVia;

	private MineCart _vagoneta;
	private readonly List<PuntoControlVagoneta> _puntos = new();
	private int _indice = -1;
	private bool _terminada;
	private string _escena;
	private bool _reiniciando;

	// Cuánto por debajo de la vía, o cuánto lejos de la vagoneta en x, cuenta como caído.
	[Export] public float CaidaDebajo = 80f;
	[Export] public float CaidaLejos = 400f;
	// Parado en algo que no es la vagoneta (la vía, el piso) más de esto (s) = caído.
	[Export] public float CaidaPisando = 0.12f;
	private float _pisandoOtraCosa;
	// Después de una bajada en escalón, un momento sin chequear caídas: el aterrizaje sacude todo.
	private float _graciaBajada;

	public override void _Ready()
	{
		if (Engine.IsEditorHint())
			return;
		_vagoneta = GetNodeOrNull<MineCart>(Vagoneta);
		_puntos.AddRange(GetChildren().OfType<PuntoControlVagoneta>().OrderBy(p => p.GlobalPosition.X));
		_escena = GetTree().CurrentScene?.SceneFilePath ?? Owner?.SceneFilePath;
		ArmarVelocidad();
		if (_vagoneta != null)
		{
			_velocidadPlena = _vagoneta.MaxSpeed;
			_origenVia = _vagoneta.GlobalPosition.X;
			AjustarVelocidad(1f);
		}

		SaveManager sm = SaveManager.Instance;
		bool reaparecer = sm.CarreraReaparecer && sm.CarreraEscena == _escena && sm.CarreraPuntoControl >= 0 && sm.CarreraPuntoControl < _puntos.Count;
		sm.CarreraReaparecer = false;
		if (!reaparecer && OS.IsDebugBuild() && EmpezarEnPuntoControl >= 1 && EmpezarEnPuntoControl <= _puntos.Count
			&& sm.CarreraEscena != _escena)
		{
			sm.CarreraEscena = _escena;
			sm.CarreraPuntoControl = EmpezarEnPuntoControl - 1;
			reaparecer = true;
		}
		if (reaparecer)
		{
			_indice = sm.CarreraPuntoControl;
			for (int i = 0; i <= _indice; i++)
				_puntos[i].Alcanzado = true;
			// Diferido: LevelBootstrap (la raíz) ubica al jugador después de los _Ready de sus hijos.
			Callable.From(Reaparecer).CallDeferred();
		}
		else if (sm.CarreraEscena == _escena)
			sm.LimpiarCarrera();
	}

	private void AjustarVelocidad(float dt)
	{
		Vector2[] via = _vagoneta.RailPoints;
		float inicio = via[0].X, fin = via[1].X;
		float x = _vagoneta.PosicionEnVia.X - _origenVia;
		float v = x >= fin
			? Mathf.MoveToward(_vagoneta.MaxSpeed, _velocidadPlena, 150f * dt)
			: Mathf.Lerp(VelocidadInicio, VelocidadFinTramo1, Mathf.Clamp((x - inicio) / (fin - inicio), 0f, 1f));
		_vagoneta.StartSpeed = _vagoneta.MinSpeed = _vagoneta.MaxSpeed = v;
	}

	private void Reaparecer()
	{
		if (_vagoneta == null || GetTree().GetFirstNodeInGroup("player") is not Metroidvania.Player.Player jugador)
			return;
		if (_indice > 0) // reaparece en el escalón 2 o 3: ya va a la velocidad de siempre
			_vagoneta.StartSpeed = _vagoneta.MinSpeed = _vagoneta.MaxSpeed = _velocidadPlena;
		_vagoneta.ArrancarEn(_vagoneta.DistanciaEnX(_puntos[_indice].GlobalPosition.X));
		Vector2 cubierta = _vagoneta.PosicionEnVia - new Vector2(0f, _vagoneta.DeckHeight);
		jugador.GlobalPosition = cubierta - new Vector2(0f, 34f);
		jugador.Velocity = Vector2.Zero;
		jugador.EncuadrarCamara();
	}

	public override void _PhysicsProcess(double delta)
	{
		if (Engine.IsEditorHint() || _vagoneta == null || _terminada)
			return;
		if (_vagoneta.IsRolling)
		{
			AjustarVelocidad((float)delta);
			while (_indice + 1 < _puntos.Count && _vagoneta.GlobalPosition.X >= _puntos[_indice + 1].GlobalPosition.X)
			{
				_indice++;
				_puntos[_indice].Alcanzado = true;
				SaveManager.Instance.CarreraEscena = _escena;
				SaveManager.Instance.CarreraPuntoControl = _indice;
			}
		}
		if (_vagoneta.Distance >= _vagoneta.RailLength - 1f)
		{
			_terminada = true;
			_vagoneta.Clavada = true; // si no, volver a pisarla la mandaba de vuelta toda la carrera
			SaveManager.Instance.LimpiarCarrera();
			return;
		}
		if (_vagoneta.Cayendo)
			_graciaBajada = 0.4f;
		else
			_graciaBajada = Mathf.Max(0f, _graciaBajada - (float)delta);
		if (_graciaBajada > 0f)
			_pisandoOtraCosa = 0f;
		else if (!_reiniciando && _indice >= 0 && _vagoneta.IsRolling && SeCayo((float)delta))
		{
			_reiniciando = true;
			// Tocó la vía: está electrificada. Si cayó por un corte, vuelve sin más.
			if (_tocoVia && GetTree().GetFirstNodeInGroup("player") is Metroidvania.Player.Player jugador
				&& ElectrocucionVia.Crear(jugador, Reintentar) != null)
				return;
			// Un instante para ver la caída, y antes de tocar el veneno (que te mandaría al piso firme).
			GetTree().CreateTimer(0.25f).Timeout += Reintentar;
		}
	}

	private void Reintentar()
	{
		if (IsInstanceValid(this) && IsInsideTree() && GetTree().CurrentScene is LevelBootstrap nivel)
			nivel.RespawnPlayer();
	}

	private bool _tocoVia;

	// Los pies a la altura del riel. Arriba de la vagoneta van 30 px más alto, así que alcanza con eso. En
	// los escalones 2 y 3 el puente no es piso firme: sin esto lo atravesaba y seguía hasta el veneno.
	private bool TocaVia(CharacterBody2D jugador)
	{
		if (_vagoneta.JineteParado)
			return false;
		float x = jugador.GlobalPosition.X, via = _vagoneta.AlturaViaEn(x), pies = jugador.GlobalPosition.Y + 32f;
		bool corte = Mathf.Abs(_vagoneta.AlturaViaEn(x - 8f) - _vagoneta.AlturaViaEn(x + 8f)) > 1f;
		if (corte || pies < via - 3f || pies > via + 45f)
			return false;
		jugador.GlobalPosition = new Vector2(x, via - 32f);
		return true;
	}

	private bool SeCayo(float dt)
	{
		if (GetTree().GetFirstNodeInGroup("player") is not CharacterBody2D jugador)
			return false;
		_tocoVia = TocaVia(jugador);
		if (_tocoVia)
			return true;
		_pisandoOtraCosa = jugador.IsOnFloor() && !_vagoneta.JineteParado ? _pisandoOtraCosa + dt : 0f;
		if (_pisandoOtraCosa > CaidaPisando)
			return true;
		Vector2 via = _vagoneta.PosicionEnVia;
		return jugador.GlobalPosition.Y > via.Y + CaidaDebajo || Mathf.Abs(jugador.GlobalPosition.X - via.X) > CaidaLejos;
	}

	// Lo que pasa rápido y vende la velocidad (2026-12-23, con las piezas del kit de la mina): marcos de
	// madera detrás de la vía cada dos postes, sin faroles (2026-12-25, autor: la carrera va a oscuras; iluminan el
	// jugador, los obstáculos, el veneno y la serpiente); donde abajo corre el veneno, un
	// puente de caballetes que sostiene la vía; y por delante, siluetas de puntales y cadenas.
	private const string Kit = "res://assets/sprites/deco/MinaKit/";
	private const float AltoGaleria = 288f; // de la vía al techo
	private const float AltoCaballete = 215f; // de la vía hasta adentro del veneno
	private static readonly Color MaderaAtras = new(0.62f, 0.58f, 0.56f);
	private static readonly Color MaderaPuente = new(0.72f, 0.67f, 0.64f);
	private static readonly Color Silueta = new(0.02f, 0.02f, 0.03f, 0.96f);

	private static Sprite2D Pieza(Node2D capa, Texture2D tx, Vector2 pos, Vector2 escala, Color color, float giro = 0f, bool espejo = false)
	{
		var s = new Sprite2D { Texture = tx, Position = pos, Scale = escala, Modulate = color, Rotation = giro, FlipH = espejo };
		capa.AddChild(s);
		return s;
	}

	private void ArmarVelocidad()
	{
		if (_vagoneta == null)
			return;
		var puntales = new[] { "PuntalMaderaAlto1", "PuntalMaderaAlto2", "PuntalMaderaAlto3" }.Select(n => GD.Load<Texture2D>(Kit + n + ".png")).ToArray();
		var viga = GD.Load<Texture2D>(Kit + "VigaMadera.png");
		var pata = GD.Load<Texture2D>(Kit + "PuntalMadera.png");
		var cadenas = GD.Load<Texture2D>(Kit + "CadenasSogas.png");

		Vector2 origen = _vagoneta.GlobalPosition;
		Vector2[] via = _vagoneta.RailPoints;
		var puente = new Node2D { Name = "Puente", ZIndex = -9 };
		var atras = new Node2D { Name = "PostesAtras", ZIndex = -8 };
		var adelante = new Node2D { Name = "SiluetasAdelante", ZIndex = 20 };
		AddChild(puente);
		AddChild(atras);
		AddChild(adelante);
		float ePuntal = AltoGaleria / 384f, ePata = AltoCaballete / 256f;
		int tramo = 0;
		for (int i = 1; i < via.Length; i++)
		{
			Vector2 a = origen + via[i - 1], b = origen + via[i];
			if (Mathf.Abs(a.Y - b.Y) > 1f)
				continue; // los tramos de caída no llevan postes
			bool sobreVeneno = tramo++ > 0; // el primer escalón va sobre piso firme
			int k = 0;
			for (float x = Mathf.Ceil(a.X / CadaPoste) * CadaPoste; x < b.X - CadaPoste; x += CadaPoste, k++)
			{
				if (sobreVeneno)
				{
					// Riostras cruzadas en todos los vanos, detrás de las patas.
					float giro = Mathf.Atan2(AltoCaballete * 0.62f, CadaPoste);
					var medio = new Vector2(x + CadaPoste / 2f, a.Y + AltoCaballete * 0.52f);
					Pieza(puente, viga, medio, new Vector2(0.66f, 0.34f), MaderaPuente * 0.7f, giro);
					Pieza(puente, viga, medio, new Vector2(0.66f, 0.34f), MaderaPuente * 0.8f, -giro);
					// Pata gruesa hasta adentro del veneno, y arriba la viga larga donde apoya la vía.
					Pieza(puente, pata, new Vector2(x, a.Y + AltoCaballete / 2f), new Vector2(ePata * 1.25f, ePata), MaderaPuente, 0f, k % 2 == 1);
					Pieza(puente, viga, new Vector2(x + CadaPoste / 2f, a.Y + 38f), new Vector2(0.66f, 0.62f), MaderaPuente * 1.1f, 0f, k % 2 == 1);
				}
				if (k % 4 > 1)
					continue; // dos postes con su viga, y después un vano libre
				Pieza(atras, puntales[k * 7 % 3], new Vector2(x, a.Y - AltoGaleria / 2f), new Vector2(ePuntal * 0.75f, ePuntal), MaderaAtras, 0f, k % 4 == 1);
				if (k % 4 == 0)
					Pieza(atras, viga, new Vector2(x + CadaPoste / 2f, a.Y - AltoGaleria + 34f), new Vector2(0.76f, 0.6f), MaderaAtras);
			}
			if (sobreVeneno)
			{
				// La punta del puente, donde la vía se corta: última viga y su pata.
				Pieza(puente, pata, new Vector2(b.X - 26f, a.Y + AltoCaballete / 2f), new Vector2(ePata * 1.25f, ePata), MaderaPuente);
				Pieza(puente, viga, new Vector2(b.X - 126f, a.Y + 38f), new Vector2(0.66f, 0.62f), MaderaPuente * 1.1f);
			}
			int j = 0;
			for (float x = Mathf.Ceil(a.X / CadaSilueta) * CadaSilueta + 300f; x < b.X; x += CadaSilueta, j++)
			{
				if (TapaObstaculo(x, a.Y))
					continue; // nada por delante de lo que hay que leer para saltar o agacharse
				if (j % 3 == 2)
					Pieza(adelante, cadenas, new Vector2(x, a.Y - AltoGaleria + 90f), new Vector2(1.1f, 1.1f), Silueta);
				else
					Pieza(adelante, puntales[j % 3], new Vector2(x, a.Y - 160f), new Vector2(0.95f, 1.4f), Silueta, 0f, j % 2 == 1);
			}
		}
	}

	private bool TapaObstaculo(float x, float yVia)
	{
		foreach (Node n in GetNode("../Trampas").GetChildren())
			if (n is Node2D o && Mathf.Abs(o.Position.X - x) < 220f && Mathf.Abs(o.Position.Y - yVia) < 120f)
				return true;
		return false;
	}
}
