using System.Collections.Generic;
using System.Linq;
using Godot;
using Metroidvania.Save;

namespace Metroidvania.World;

// La carrera de vagoneta (2026-12-18): un solo mapa largo, todo horizontal, que baja en tres escalones.
// Este nodo lleva los puntos de control (sus hijos PuntoControlVagoneta): marca el último que pasó la
// vagoneta en SaveManager (solo en la sesión) y, si el jugador murió en la carrera, lo vuelve a poner
// ahí arriba de la vagoneta, ya andando. Al llegar al final los borra.
// Caerse de la vagoneta (pisar cualquier cosa que no sea una vagoneta, quedar debajo de la vía o
// quedarse atrás) también vuelve al punto de control
// con la vagoneta: sin esto, el veneno te devolvía al último piso firme y la vagoneta seguía sola.
// También arma la sensación de velocidad: postes detrás de la vía y siluetas delante, que pasan rápido.
public partial class CarreraVagoneta : Node2D
{
	[Export] public NodePath Vagoneta;
	// Separación de los postes de atrás y de las siluetas de adelante (px).
	[Export] public float CadaPoste = 224f;
	[Export] public float CadaSilueta = 1150f;
	// Cambio de vía: la vagoneta de la vía de arriba y la cortina de veneno que obliga a usarla. Con
	// las dos, una flecha sobre el jugador indica qué hacer: ↑ subite antes de la cortina, ↓ bajá
	// cuando ya pasó (antes de que la vía de arriba se corte).
	[Export] public NodePath Paralela;
	// Solo para probar (en builds de debug): arrancar la carrera directo en el punto de control N
	// (1, 2 o 3; 0 = normal). Ponerlo en 0 antes de exportar no hace falta: en release se ignora.
	[Export(PropertyHint.Range, "0,3")] public int EmpezarEnPuntoControl;
	[Export] public NodePath Cortina;

	private MineCart _vagoneta;
	private readonly List<PuntoControlVagoneta> _puntos = new();
	private int _indice = -1;
	private bool _terminada;
	private string _escena;
	private bool _reiniciando;

	// Cuánto por debajo de la vía, o cuánto lejos de la vagoneta en x, cuenta como caído.
	[Export] public float CaidaDebajo = 80f;
	[Export] public float CaidaLejos = 400f;
	// Parado en algo que no es una vagoneta (la vía, el piso) más de esto (s) = caído.
	[Export] public float CaidaPisando = 0.12f;
	private float _pisandoOtraCosa;
	// Después de una bajada en escalón, un momento sin chequear caídas: el aterrizaje sacude todo.
	private float _graciaBajada;
	private MineCart _paralela;
	private GeiserVeneno _cortina;
	private Node2D _flecha;
	private int _indicacion; // 0 nada, 1 subí, -1 bajá
	private readonly List<MineCart> _vagonetas = new();

	public override void _Ready()
	{
		if (Engine.IsEditorHint())
			return;
		_vagoneta = GetNodeOrNull<MineCart>(Vagoneta);
		if (_vagoneta?.GetParent() is Node padre)
			_vagonetas.AddRange(padre.GetChildren().OfType<MineCart>()); // la de la carrera y la paralela
		_puntos.AddRange(GetChildren().OfType<PuntoControlVagoneta>().OrderBy(p => p.GlobalPosition.X));
		_escena = GetTree().CurrentScene?.SceneFilePath ?? Owner?.SceneFilePath;
		ArmarVelocidad();
		_paralela = Paralela != null && !Paralela.IsEmpty ? GetNodeOrNull<MineCart>(Paralela) : null;
		_cortina = Cortina != null && !Cortina.IsEmpty ? GetNodeOrNull<GeiserVeneno>(Cortina) : null;
		_flecha = new Node2D { Name = "IndicacionCambioVia", ZIndex = 40, ZAsRelative = false, Visible = false };
		_flecha.Draw += DibujarFlecha;
		AddChild(_flecha);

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

	private void Reaparecer()
	{
		if (_vagoneta == null || GetTree().GetFirstNodeInGroup("player") is not Metroidvania.Player.Player jugador)
			return;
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
			// Un instante para ver la caída, y antes de tocar el veneno (que te mandaría al piso firme).
			GetTree().CreateTimer(0.25f).Timeout += () =>
			{
				if (IsInstanceValid(this) && GetTree().CurrentScene is LevelBootstrap nivel)
					nivel.RespawnPlayer();
			};
		}
	}

	public override void _Process(double delta)
	{
		if (Engine.IsEditorHint() || _flecha == null)
			return;
		_indicacion = 0;
		if (_paralela != null && _cortina != null && IsInstanceValid(_paralela) && _paralela.IsRolling
			&& GetTree().GetFirstNodeInGroup("player") is Node2D jugador)
		{
			float a = _cortina.GlobalPosition.X - _cortina.Ancho / 2f, b = _cortina.GlobalPosition.X + _cortina.Ancho / 2f;
			bool arriba = _paralela.JineteParado;
			if (!arriba && jugador.GlobalPosition.X < a)
				_indicacion = 1;
			else if (arriba && jugador.GlobalPosition.X > b)
				_indicacion = -1;
			if (_indicacion != 0)
				_flecha.GlobalPosition = jugador.GlobalPosition + new Vector2(0f, -96f);
		}
		_flecha.Visible = _indicacion != 0;
		if (_flecha.Visible)
			_flecha.QueueRedraw();
	}

	// Flecha gruesa que late (↑), o doble (↓ = abajo + salto).
	private void DibujarFlecha()
	{
		float t = Time.GetTicksMsec() * 0.001f;
		float rebote = Mathf.Sin(t * 9f) * 6f * _indicacion;
		var color = new Color(1f, 0.82f, 0.25f, 0.75f + 0.25f * Mathf.Sin(t * 12f));
		var borde = new Color(0.1f, 0.06f, 0f, 0.9f);
		int veces = _indicacion < 0 ? 2 : 1;
		for (int i = 0; i < veces; i++)
		{
			float y0 = rebote + i * 22f * -_indicacion;
			float d = -_indicacion; // la punta hacia arriba (y negativa) para ↑
			Vector2[] punta =
			{
				new(0f, y0 + 22f * d), new(-20f, y0), new(-8f, y0), new(-8f, y0 - 16f * d),
				new(8f, y0 - 16f * d), new(8f, y0), new(20f, y0),
			};
			_flecha.DrawColoredPolygon(punta, color);
			var cerrado = new Vector2[punta.Length + 1];
			punta.CopyTo(cerrado, 0);
			cerrado[^1] = punta[0];
			_flecha.DrawPolyline(cerrado, borde, 2f);
		}
	}

	private bool SeCayo(float dt)
	{
		if (GetTree().GetFirstNodeInGroup("player") is not CharacterBody2D jugador)
			return false;
		_pisandoOtraCosa = jugador.IsOnFloor() && !_vagonetas.Any(v => IsInstanceValid(v) && v.JineteParado) ? _pisandoOtraCosa + dt : 0f;
		if (_pisandoOtraCosa > CaidaPisando)
			return true;
		Vector2 via = _vagoneta.PosicionEnVia;
		return jugador.GlobalPosition.Y > via.Y + CaidaDebajo || Mathf.Abs(jugador.GlobalPosition.X - via.X) > CaidaLejos;
	}


	// Postes de mina detrás de la vía cada CadaPoste px y siluetas oscuras por delante cada CadaSilueta:
	// a 300 px/s pasan varios por segundo y venden la velocidad (el fondo lejano casi no se mueve).
	private void ArmarVelocidad()
	{
		if (_vagoneta == null)
			return;
		Vector2 origen = _vagoneta.GlobalPosition;
		Vector2[] via = _vagoneta.RailPoints;
		var atras = new Node2D { Name = "PostesAtras", ZIndex = -8 };
		var adelante = new Node2D { Name = "SiluetasAdelante", ZIndex = 20 };
		AddChild(atras);
		AddChild(adelante);
		for (int i = 1; i < via.Length; i++)
		{
			Vector2 a = origen + via[i - 1], b = origen + via[i];
			if (Mathf.Abs(a.Y - b.Y) > 1f)
				continue; // los tramos de caída no llevan postes
			for (float x = Mathf.Ceil(a.X / CadaPoste) * CadaPoste; x < b.X; x += CadaPoste)
			{
				atras.AddChild(new ColorRect { Position = new Vector2(x - 7f, a.Y - 230f), Size = new Vector2(14f, 230f), Color = new Color(0.2f, 0.15f, 0.11f), MouseFilter = Control.MouseFilterEnum.Ignore });
				atras.AddChild(new ColorRect { Position = new Vector2(x - 30f, a.Y - 236f), Size = new Vector2(60f, 10f), Color = new Color(0.25f, 0.19f, 0.13f), MouseFilter = Control.MouseFilterEnum.Ignore });
			}
			for (float x = Mathf.Ceil(a.X / CadaSilueta) * CadaSilueta + 300f; x < b.X; x += CadaSilueta)
				adelante.AddChild(new ColorRect { Position = new Vector2(x - 22f, a.Y - 420f), Size = new Vector2(44f, 520f), Color = new Color(0.02f, 0.02f, 0.03f, 0.92f), MouseFilter = Control.MouseFilterEnum.Ignore });
		}
	}
}
