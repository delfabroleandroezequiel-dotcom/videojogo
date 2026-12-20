using Godot;

namespace Metroidvania.World;

// Obstáculo de la carrera de vagoneta (2026-12-18; arte con el kit de la mina 2026-12-19). El origen es el punto de la vía (donde
// apoyan las ruedas); la cubierta de la vagoneta queda 30 px más arriba y el jugador parado ocupa de
// ahí 64 px hacia arriba (agachado, 32).
//  - VigaBaja: cuelga del techo y termina a la altura del pecho → hay que agacharse (saltar pega).
//  - Escombro: piedras sobre la vía → hay que saltar con la vagoneta.
// Pega daño sin empujón: con la vagoneta en marcha un empujón te tiraría de la cubierta.
[Tool]
public partial class ObstaculoCarrera : Node2D
{
	public enum TipoObstaculo { VigaBaja, Escombro }

	private TipoObstaculo _tipo;
	private float _altoTecho = 220f;

	[Export]
	public TipoObstaculo Tipo
	{
		get => _tipo;
		set { _tipo = value; QueueRedraw(); }
	}

	// Cuánto sube la viga dibujada por encima de su borde inferior (hasta el techo de la galería).
	[Export]
	public float AltoTecho
	{
		get => _altoTecho;
		set { _altoTecho = Mathf.Max(0f, value); QueueRedraw(); }
	}

	[Export] public int Danio = 15;

	// Alturas medidas desde la vía (y negativa = arriba). Cubierta en -30; jugador parado -94..-30,
	// agachado -62..-30; con la vagoneta saltando sube ~60 px más.
	private const float BordeViga = -74f;
	private const float GrosorViga = 34f;
	private const float AltoEscombro = 50f;
	private const float AnchoViga = 40f;
	private const float AnchoEscombro = 44f;

	public override void _Ready()
	{
		QueueRedraw();
		if (Engine.IsEditorHint())
			return;
		Hazard zona = Hazard.CreateArea(this, false, Danio, 0f);
		Rect2 r = ZonaDanio();
		zona.AddChild(new CollisionShape2D
		{
			Shape = new RectangleShape2D { Size = r.Size },
			Position = r.GetCenter(),
		});
	}

	private Rect2 ZonaDanio() => _tipo == TipoObstaculo.VigaBaja
		? new Rect2(-AnchoViga / 2f, BordeViga - GrosorViga, AnchoViga, GrosorViga)
		: new Rect2(-AnchoEscombro / 2f, -AltoEscombro, AnchoEscombro, AltoEscombro);

	// Arte (2026-12-19): piezas del kit de la mina en vez de rectángulos. La viga es VigaMadera
	// atravesada colgando de un PuntalMadera; el escombro, un tramo de Escombros. Una luz cálida chica
	// encima de cada uno, para que se lean en lo oscuro a toda velocidad.
	private const string Kit = "res://assets/sprites/deco/MinaKit/";
	private static Texture2D _txViga, _txPuntal, _txEscombros;
	private static Texture2D TxViga => _txViga ??= GD.Load<Texture2D>(Kit + "VigaMadera.png");
	private static Texture2D TxPuntal => _txPuntal ??= GD.Load<Texture2D>(Kit + "PuntalMadera.png");
	private static Texture2D TxEscombros => _txEscombros ??= GD.Load<Texture2D>(Kit + "Escombros.png");

	public override void _EnterTree()
	{
		if (Engine.IsEditorHint() || GetNodeOrNull("Luz") != null)
			return;
		AddChild(new PointLight2D
		{
			Name = "Luz",
			Texture = GD.Load<Texture2D>("res://resources/lighting/PointLightGradient.tres"),
			Color = new Color(1f, 0.7f, 0.4f),
			Energy = 0.55f,
			TextureScale = 1.6f,
			Position = _tipo == TipoObstaculo.VigaBaja ? new Vector2(0f, BordeViga - GrosorViga / 2f) : new Vector2(0f, -AltoEscombro * 0.6f),
		});
	}

	public override void _Draw()
	{
		if (_tipo == TipoObstaculo.VigaBaja)
		{
			// El puntal desde el techo y la viga atravesada (su borde de abajo es el de la zona de daño).
			float h = _altoTecho - GrosorViga + 6f;
			DrawTextureRectRegion(TxPuntal, new Rect2(-16f, BordeViga - _altoTecho, 32f, h), new Rect2(0f, 0f, 64f, 256f));
			DrawTextureRectRegion(TxViga, new Rect2(-AnchoViga / 2f - 30f, BordeViga - GrosorViga - 3f, AnchoViga + 60f, GrosorViga + 6f),
				new Rect2(120f, 6f, 150f, 52f));
		}
		else
			DrawTextureRectRegion(TxEscombros, new Rect2(-AnchoEscombro / 2f - 14f, -AltoEscombro - 2f, AnchoEscombro + 28f, AltoEscombro + 4f),
				new Rect2(92f, 0f, 76f, 48f));
	}
}
