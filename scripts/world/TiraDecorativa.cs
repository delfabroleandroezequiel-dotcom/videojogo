using Godot;

namespace Metroidvania.World;

// Decoration strip: stretch Largo over an edge (top of a floor, underside of a ceiling, a wall) and it
// lays the Piezas one after another, picking a piece at random, flipping some, nudging them a little
// and overlapping them so the seams don't show. The last piece is cropped so the strip ends exactly at
// Largo. Change Semilla for a different arrangement of the same pieces.
//
// The sprites are generated (not saved into the scene), so the scene only stores these few settings:
// move/stretch the node, don't edit the pieces. Same "set the numbers, get the row" idea as
// SpikeAccordion / CorridorBlock. [Tool] so it previews in the editor.
[Tool]
public partial class TiraDecorativa : Node2D
{
	public enum Ancla
	{
		// Horizontal: the line is the pieces' bottom edge (floor lips, rubble sitting on a ledge).
		Abajo,
		Centro,
		// Horizontal: the line is the pieces' top edge (ceiling strips, chains hanging from it).
		Arriba,
	}

	private Texture2D[] _piezas = { };
	private float _largo = 384f;
	private bool _vertical;
	private Ancla _ancla = Ancla.Abajo;
	private float _escala = 1f;
	private float _solape = 0.15f;
	private bool _espejarAlAzar = true;
	private float _jitter = 3f;
	private int _semilla = 1;

	[Export] public Texture2D[] Piezas { get => _piezas; set { _piezas = value ?? new Texture2D[0]; Rebuild(); } }
	[Export(PropertyHint.Range, "16,4000,1")] public float Largo { get => _largo; set { _largo = Mathf.Max(16f, value); Rebuild(); } }
	// Lays the pieces downward (a post, chains, a wall edge) instead of left to right.
	[Export] public bool Vertical { get => _vertical; set { _vertical = value; Rebuild(); } }
	[Export] public Ancla Anclaje { get => _ancla; set { _ancla = value; Rebuild(); } }
	[Export(PropertyHint.Range, "0.25,4,0.05")] public float Escala { get => _escala; set { _escala = value; Rebuild(); } }
	// Fraction of each piece that overlaps the previous one (0 = butt-joined).
	[Export(PropertyHint.Range, "0,0.6,0.01")] public float Solape { get => _solape; set { _solape = value; Rebuild(); } }
	[Export] public bool EspejarAlAzar { get => _espejarAlAzar; set { _espejarAlAzar = value; Rebuild(); } }
	// Random offset across the strip, in pixels, so the pieces don't sit on a ruler-straight line.
	[Export(PropertyHint.Range, "0,20,0.5")] public float Jitter { get => _jitter; set { _jitter = value; Rebuild(); } }
	[Export] public int Semilla { get => _semilla; set { _semilla = value; Rebuild(); } }

	private bool _initialized;

	public override void _Ready()
	{
		_initialized = true;
		Rebuild();
	}

	private void Rebuild()
	{
		if (!_initialized || !IsInsideTree())
			return;

		foreach (Node child in GetChildren(true))
			if (child is Sprite2D && child.GetMeta("tira_pieza", false).AsBool())
				child.Free();
		QueueRedraw();

		var piezas = new System.Collections.Generic.List<Texture2D>();
		foreach (Texture2D t in _piezas)
			if (t is not null)
				piezas.Add(t);
		if (piezas.Count == 0)
			return;

		var rng = new RandomNumberGenerator { Seed = (ulong)Mathf.Abs(_semilla) + 1 };
		float pos = 0f;
		int last = -1;
		int guard = 0;
		while (pos < _largo && guard++ < 500)
		{
			int i = rng.RandiRange(0, piezas.Count - 1);
			if (piezas.Count > 1 && i == last)
				i = (i + 1) % piezas.Count;
			last = i;
			Texture2D tex = piezas[i];
			Vector2 size = tex.GetSize();
			float along = (_vertical ? size.Y : size.X) * _escala;
			float across = (_vertical ? size.X : size.Y) * _escala;
			float visible = Mathf.Min(along, _largo - pos);

			var sprite = new Sprite2D
			{
				Texture = tex,
				Centered = true,
				Scale = new Vector2(_escala, _escala),
				FlipH = !_vertical && _espejarAlAzar && rng.Randf() < 0.5f,
				FlipV = false,
			};
			sprite.SetMeta("tira_pieza", true);
			// Crop the last piece so the strip ends exactly at Largo.
			if (visible < along - 0.5f)
			{
				float srcAlong = visible / _escala;
				sprite.RegionEnabled = true;
				sprite.RegionRect = _vertical
					? new Rect2(0f, 0f, size.X, srcAlong)
					: (sprite.FlipH ? new Rect2(size.X - srcAlong, 0f, srcAlong, size.Y) : new Rect2(0f, 0f, srcAlong, size.Y));
			}

			float jitter = _jitter > 0f ? rng.RandfRange(-_jitter, _jitter) : 0f;
			float acrossCenter = _ancla switch
			{
				Ancla.Abajo => -across / 2f,
				Ancla.Arriba => across / 2f,
				_ => 0f,
			} + jitter;
			float alongCenter = pos + visible / 2f;
			sprite.Position = _vertical ? new Vector2(acrossCenter, alongCenter) : new Vector2(alongCenter, acrossCenter);
			AddChild(sprite, false, InternalMode.Back);

			pos += visible >= along ? along * (1f - _solape) : visible;
		}
	}

	public override void _Draw()
	{
		if (!Engine.IsEditorHint())
			return;
		// Guide in the editor: the strip's line and its two ends.
		Vector2 end = _vertical ? new Vector2(0f, _largo) : new Vector2(_largo, 0f);
		Vector2 tick = _vertical ? new Vector2(6f, 0f) : new Vector2(0f, 6f);
		var color = new Color(1f, 0.8f, 0.2f, 0.8f);
		DrawLine(Vector2.Zero, end, color, 1f);
		DrawLine(-tick, tick, color, 1f);
		DrawLine(end - tick, end + tick, color, 1f);
	}
}
