using Godot;

namespace Metroidvania.World;

// Tell of the arena spider's poison burst: venom welling up out of the floor. Drawn pixel by pixel
// (no vector outline): an uneven puddle that creeps out from the middle to Radius — so its reach is
// the reach of the hit — with drips running down between the stones, bubbles that swell and pop
// faster and faster, and glints that go white-hot right before it bursts. Place it on the floor
// line; the caller frees it when it goes off.
public partial class CharcoVeneno : Node2D
{
	private const float Px = 2f;

	public float Radius = 70f;
	public float Duration = 0.85f;
	public Color Venom = new(0.35f, 1f, 0.45f, 1f);

	private struct Bubble
	{
		public float X;
		public float Age;
		public float Life;
		public float Size;
	}

	private readonly RandomNumberGenerator _rng = new();
	private readonly System.Collections.Generic.List<Bubble> _bubbles = new();
	// Per column: how high it swells, how far it drips and when the creeping edge reaches it (0..1).
	private float[] _height;
	private float[] _drip;
	private float[] _reach;
	private int _half;
	private float _time;
	private float _nextBubble;

	public override void _Ready()
	{
		_rng.Randomize();
		Material = new CanvasItemMaterial { LightMode = CanvasItemMaterial.LightModeEnum.Unshaded };
		_half = Mathf.CeilToInt(Radius / Px);
		int count = _half * 2 + 1;
		_height = new float[count];
		_drip = new float[count];
		_reach = new float[count];
		var noise = new FastNoiseLite { Seed = (int)(_rng.Randi() % 100000), Frequency = 0.09f };
		for (int i = 0; i < count; i++)
		{
			float edge = Mathf.Abs(i - _half) / (float)_half;
			float n = noise.GetNoise1D(i) + 0.5f;
			_height[i] = Mathf.Max(1f, (1f - edge * edge) * 3f + n * 2.2f);
			_reach[i] = Mathf.Clamp(edge + noise.GetNoise1D(i * 2f + 500f) * 0.18f, 0f, 1f);
			_drip[i] = 1f + Mathf.Max(0f, n) * 2f;
		}
		// A few long runs, two columns wide, at uneven gaps.
		for (int i = _rng.RandiRange(2, 6); i < count - 2; i += _rng.RandiRange(4, 11))
		{
			float length = _rng.RandfRange(4f, 10f) * (1f - 0.6f * Mathf.Abs(i - _half) / _half);
			_drip[i] = length;
			_drip[i + 1] = length * _rng.RandfRange(0.35f, 0.8f);
		}
	}

	public override void _Process(double delta)
	{
		float dt = (float)delta;
		_time += dt;
		float progress = Mathf.Clamp(_time / Duration, 0f, 1f);
		_nextBubble -= dt;
		if (_nextBubble <= 0f)
		{
			_nextBubble = Mathf.Lerp(0.09f, 0.022f, progress);
			float spread = Radius * Spread(progress) * 0.85f;
			_bubbles.Add(new Bubble { X = _rng.RandfRange(-spread, spread), Life = _rng.RandfRange(0.16f, 0.3f), Size = _rng.RandfRange(1.5f, 2.6f + progress * 2f) });
		}
		for (int i = _bubbles.Count - 1; i >= 0; i--)
		{
			Bubble bubble = _bubbles[i];
			bubble.Age += dt;
			if (bubble.Age >= bubble.Life)
				_bubbles.RemoveAt(i);
			else
				_bubbles[i] = bubble;
		}
		QueueRedraw();
	}

	// How much of Radius is covered: quick at first, complete a bit before it bursts.
	private static float Spread(float progress) => 1f - Mathf.Pow(1f - Mathf.Clamp(progress / 0.8f, 0f, 1f), 2f);

	public override void _Draw()
	{
		float progress = Mathf.Clamp(_time / Duration, 0f, 1f);
		float spread = Spread(progress);
		float heat = Mathf.Clamp((progress - 0.65f) / 0.35f, 0f, 1f);
		Color rim = Venom.Darkened(0.78f);
		Color body = Venom.Darkened(0.5f - heat * 0.25f);
		Color glint = Venom.Lightened(heat * 0.6f);

		for (int i = 0; i < _height.Length; i++)
		{
			if (_reach[i] > spread)
				continue;
			// Fresh columns are still filling up.
			float fill = Mathf.Clamp((spread - _reach[i]) * 5f, 0.3f, 1f);
			float wave = Mathf.Sin(_time * 9f + i * 0.55f) * 0.6f * (1f + heat);
			int up = Mathf.Max(1, Mathf.RoundToInt((_height[i] + wave) * fill));
			int down = Mathf.RoundToInt(_drip[i] * fill * Mathf.Clamp(progress * 1.6f, 0f, 1f));
			float x = (i - _half) * Px;
			Cell(x, -up - 1, 1, rim);
			Cell(x, -up, up + down, body);
			Cell(x, down, 1, rim);
			if ((i * 7 + (int)(_time * 14f)) % 5 != 0)
				Cell(x, -up, 1, glint);
		}

		foreach (Bubble bubble in _bubbles)
		{
			float k = bubble.Age / bubble.Life;
			int column = Mathf.Clamp(Mathf.RoundToInt(bubble.X / Px) + _half, 0, _height.Length - 1);
			int centerY = -Mathf.RoundToInt(_height[column] + bubble.Size * k);
			DrawBubble((column - _half) * Px, centerY, bubble.Size * Mathf.Min(1f, k * 1.6f), k > 0.8f, rim, body, glint);
		}
	}

	private void DrawBubble(float x, int y, float radius, bool popping, Color rim, Color body, Color glint)
	{
		if (popping)
		{
			// Burst: four loose drops thrown out.
			int far = Mathf.RoundToInt(radius) + 2;
			Cell(x - far * Px, y - 1, 1, glint);
			Cell(x + (far - 1) * Px, y - 2, 1, glint);
			Cell(x - Px, y - far, 1, glint);
			Cell(x + far * Px, y + 1, 1, body);
			return;
		}
		int r = Mathf.CeilToInt(radius);
		for (int dy = -r; dy <= r; dy++)
			for (int dx = -r; dx <= r; dx++)
			{
				float distance = Mathf.Sqrt(dx * dx + dy * dy);
				if (distance <= radius + 0.3f)
					Cell(x + dx * Px, y + dy, 1, distance > radius - 0.7f ? rim : dx <= 0 && dy < 0 ? glint : body);
			}
	}

	private void Cell(float x, int row, int rows, Color color) => DrawRect(new Rect2(x, row * Px, Px, rows * Px), color);
}
