using System.Linq;
using Godot;

namespace Metroidvania.World;

// Shared helper for everything that runs on mine rails (MineCart = the ride, LooseMineCart = the
// runaway hazard): a rail is just a polyline of points in the owner's parent space, walked by
// distance along it. Also draws the greybox rails (two steel lines + wooden sleepers) so both carts
// show exactly the track they follow — the rail is the visible "why" of the motion, never a hidden
// path.
public static class MineRail
{
	public static float Length(Vector2[] points)
	{
		float total = 0f;
		for (int i = 1; i < points.Length; i++)
			total += points[i - 1].DistanceTo(points[i]);
		return total;
	}

	// Point and unit tangent at `distance` along the rail (clamped to both ends).
	public static Vector2 Sample(Vector2[] points, float distance, out Vector2 tangent)
	{
		tangent = Vector2.Right;
		if (points.Length == 0)
			return Vector2.Zero;
		if (points.Length == 1)
			return points[0];

		float remaining = Mathf.Max(0f, distance);
		for (int i = 1; i < points.Length; i++)
		{
			Vector2 a = points[i - 1];
			Vector2 b = points[i];
			float segment = a.DistanceTo(b);
			if (segment < 0.001f)
				continue;
			tangent = (b - a) / segment;
			if (remaining <= segment || i == points.Length - 1)
				return a + tangent * Mathf.Min(remaining, segment);
			remaining -= segment;
		}
		return points[^1];
	}

	// Index of the segment (point i → i+1) at `distance` along the rail; -1 for an empty rail.
	public static int SegmentAt(Vector2[] points, float distance)
	{
		if (points.Length < 2)
			return -1;
		float remaining = Mathf.Max(0f, distance);
		for (int i = 1; i < points.Length; i++)
		{
			float segment = points[i - 1].DistanceTo(points[i]);
			if (remaining <= segment || i == points.Length - 1)
				return i - 1;
			remaining -= segment;
		}
		return points.Length - 2;
	}

	// Two rail lines a hair apart (side view: the near and the far rail) plus sleepers every
	// SleeperSpacing px, all as plain Line2D children of `parent`. Points are in parent space.
	public static Node2D BuildVisual(Node parent, Vector2[] points, string name = "Rieles") => BuildVisual(parent, points, null, name);

	// Same, leaving out the segments flagged in `gaps` (jumps: no steel, no sleepers, a broken
	// rail end on each side).
	// `terminal` > 0: the rail's two ends are stations. The strip runs on about that far past each end
	// (under the parked cart instead of stopping at its middle) and finishes on a whole sleeper, not
	// cut through the gravel.
	public static Node2D BuildVisual(Node parent, Vector2[] points, bool[] gaps, string name, float terminal = 0f)
	{
		if (gaps != null && System.Array.IndexOf(gaps, true) >= 0)
			return BuildBroken(parent, points, gaps, name);
		var root = new Node2D { Name = name, ZIndex = -2 };
		parent.AddChild(root);
		if (points.Length < 2)
			return root;

		// Riel con arte (PixelLab, 2026-12-09): una tira que se repite a lo largo del recorrido, con
		// la cara de arriba del riel justo sobre los puntos (ahi apoyan las ruedas). Sin la textura,
		// queda el riel greybox de siempre.
		if (RailTexture != null)
		{
			float h = RailTexture.GetHeight();
			// Siempre de izquierda a derecha: asi "abajo" es abajo y la tira no sale dada vuelta.
			Vector2[] pts = points[^1].X < points[0].X ? points.Reverse().ToArray() : points;
			Texture2D tex = RailTexture;
			if (terminal > 0f && pts.Length >= 2)
			{
				pts = WithStationEnds(pts, terminal);
				tex = RailTextureFromSleeper;
			}
			root.AddChild(new Line2D
			{
				Points = Offset(pts, h / 2f),
				Width = h,
				Texture = tex,
				TextureMode = Line2D.LineTextureMode.Tile,
				TextureRepeat = CanvasItem.TextureRepeatEnum.Enabled,
				TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
				JointMode = Line2D.LineJointMode.Round,
				DefaultColor = Colors.White,
			});
			return root;
		}

		var steel = new Color(0.55f, 0.56f, 0.6f, 1f);
		var wood = new Color(0.36f, 0.24f, 0.14f, 1f);

		float length = Length(points);
		const float sleeperSpacing = 22f;
		for (float d = 6f; d < length; d += sleeperSpacing)
		{
			Vector2 p = Sample(points, d, out Vector2 t);
			Vector2 n = new Vector2(-t.Y, t.X); // points "down" for a left-to-right rail
			root.AddChild(new Line2D
			{
				Points = new[] { p - t * 5f + n * 2f, p + t * 5f + n * 2f },
				Width = 4f,
				DefaultColor = wood,
			});
		}
		root.AddChild(new Line2D { Points = points, Width = 2f, DefaultColor = steel.Darkened(0.35f), Position = new Vector2(0f, 2f) });
		root.AddChild(new Line2D { Points = points, Width = 2f, DefaultColor = steel });
		return root;
	}

	// Rail split into runs at the gap segments: each run is laid like a normal rail; at every gap
	// edge a bent, snapped-off rail end sticks out a little over the pit.
	private static Node2D BuildBroken(Node parent, Vector2[] points, bool[] gaps, string name)
	{
		var root = new Node2D { Name = name, ZIndex = -2 };
		parent.AddChild(root);
		var steel = new Color(0.55f, 0.56f, 0.6f, 1f);
		var run = new System.Collections.Generic.List<Vector2> { points[0] };
		for (int i = 0; i < points.Length - 1; i++)
		{
			bool gap = i < gaps.Length && gaps[i];
			if (!gap)
			{
				run.Add(points[i + 1]);
				continue;
			}
			if (run.Count >= 2)
				LayRun(root, run.ToArray());
			// Snapped rail end pointing into the gap.
			Vector2 t = (points[i + 1] - points[i]).Normalized();
			if (i == 0 || !gaps[i - 1])
				AddSnappedEnd(root, points[i], t, steel);
			run.Clear();
			run.Add(points[i + 1]);
			// …and the other side's, pointing back.
			bool nextGap = i + 1 < gaps.Length && gaps[i + 1];
			if (!nextGap)
				AddSnappedEnd(root, points[i + 1], -t, steel);
		}
		if (run.Count >= 2)
			LayRun(root, run.ToArray());
		return root;
	}

	// Snapped rail end at `p`, sticking out over the pit along `dir` and bent down. With the rail art
	// only the iron (RielPunta.png, the top rows of Riel.png) bends: the sleepers stop at the edge.
	private static void AddSnappedEnd(Node2D root, Vector2 p, Vector2 dir, Color steel)
	{
		if (RailEndTexture == null)
		{
			root.AddChild(new Line2D { Points = new[] { p, p + dir * 10f + new Vector2(0f, 5f) }, Width = 2f, DefaultColor = steel });
			return;
		}
		Vector2[] pts = { p - dir * 2f, p + dir * 7f, p + dir * 15f + new Vector2(0f, 7f) };
		if (pts[^1].X < pts[0].X)
			pts = pts.Reverse().ToArray();
		float h = RailEndTexture.GetHeight();
		root.AddChild(new Line2D
		{
			Points = Offset(pts, h / 2f),
			Width = h,
			Texture = RailEndTexture,
			TextureMode = Line2D.LineTextureMode.Tile,
			TextureRepeat = CanvasItem.TextureRepeatEnum.Enabled,
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
			JointMode = Line2D.LineJointMode.Round,
			EndCapMode = Line2D.LineCapMode.None,
			DefaultColor = Colors.White,
		});
	}

	private const string RailEndTexturePath = "res://assets/sprites/tiles/MinaBordes/RielPunta.png";
	private static Texture2D _railEndTexture;
	private static Texture2D RailEndTexture =>
		_railEndTexture ??= ResourceLoader.Exists(RailEndTexturePath) ? GD.Load<Texture2D>(RailEndTexturePath) : null;

	// Riel.png's sleepers (bottom row): x 14-24, 40-50, 65-75, 90-100 of a 103 px tile. The station
	// version of the strip starts on a sleeper's left edge, so a rail laid from u = 0 opens on wood.
	private const int SleeperStartPixel = 14;
	private static readonly float[] SleeperEnds = { 11f, 37f, 62f, 87f }; // right edges, shifted tile
	private static Texture2D _railTextureFromSleeper;
	private static Texture2D RailTextureFromSleeper
	{
		get
		{
			if (_railTextureFromSleeper != null)
				return _railTextureFromSleeper;
			Image src = RailTexture.GetImage();
			if (src.IsCompressed())
				src.Decompress();
			int w = src.GetWidth();
			Image img = Image.CreateEmpty(w, src.GetHeight(), false, src.GetFormat());
			img.BlitRect(src, new Rect2I(SleeperStartPixel, 0, w - SleeperStartPixel, src.GetHeight()), Vector2I.Zero);
			img.BlitRect(src, new Rect2I(0, 0, SleeperStartPixel, src.GetHeight()), new Vector2I(w - SleeperStartPixel, 0));
			return _railTextureFromSleeper = ImageTexture.CreateFromImage(img);
		}
	}

	// Left-to-right points with both ends pushed out ~`run` px, the far end then trimmed or stretched
	// (at most half a sleeper gap) so the tiled strip stops right after a sleeper. An end that arrives
	// on a slope isn't pushed out (it would carry on into the air), only trimmed back to a sleeper.
	private static Vector2[] WithStationEnds(Vector2[] pts, float run)
	{
		var outPts = (Vector2[])pts.Clone();
		Vector2 t0 = (pts[1] - pts[0]).Normalized();
		Vector2 t1 = (pts[^1] - pts[^2]).Normalized();
		float run0 = Mathf.Abs(t0.Y) < 0.1f ? run : 0f;
		float run1 = Mathf.Abs(t1.Y) < 0.1f ? run : 0f;
		outPts[0] = pts[0] - t0 * run0;
		float tile = RailTexture.GetWidth();
		float length = Length(pts) + run0 + run1;
		float bestEnd = length;
		float bestDelta = float.MaxValue;
		float baseTile = Mathf.Floor(length / tile) * tile;
		foreach (float k in new[] { -tile, 0f, tile })
			foreach (float e in SleeperEnds)
			{
				float delta = baseTile + k + e - length;
				if (run1 == 0f && (delta > 0f || delta < -tile))
					continue;
				if (Mathf.Abs(delta) < Mathf.Abs(bestDelta))
					bestDelta = delta;
			}
		if (bestDelta == float.MaxValue)
			bestDelta = 0f;
		outPts[^1] = pts[^1] + t1 * (run1 + bestDelta);
		return outPts;
	}

	private const string RailTexturePath = "res://assets/sprites/tiles/MinaBordes/Riel.png";
	private static Texture2D _railTexture;
	private static Texture2D RailTexture =>
		_railTexture ??= ResourceLoader.Exists(RailTexturePath) ? GD.Load<Texture2D>(RailTexturePath) : null;

	// The polyline pushed `dist` px to the "down" side of the rail (normal (-t.y, t.x) for a
	// left-to-right rail), mitered at the joints so both segments stay at the same distance.
	private static Vector2[] Offset(Vector2[] points, float dist)
	{
		var outPts = new Vector2[points.Length];
		for (int i = 0; i < points.Length; i++)
		{
			Vector2 n = Vector2.Zero;
			if (i > 0) { Vector2 t = (points[i] - points[i - 1]).Normalized(); n += new Vector2(-t.Y, t.X); }
			if (i < points.Length - 1) { Vector2 t = (points[i + 1] - points[i]).Normalized(); n += new Vector2(-t.Y, t.X); }
			n = n.Normalized();
			Vector2 seg = i < points.Length - 1 ? (points[i + 1] - points[i]).Normalized() : (points[i] - points[i - 1]).Normalized();
			float cos = Mathf.Max(0.5f, n.Dot(new Vector2(-seg.Y, seg.X)));
			outPts[i] = points[i] + n * dist / cos;
		}
		return outPts;
	}

	private static void LayRun(Node2D root, Vector2[] run)
	{
		Node2D sub = BuildVisual(root, run, null, "Tramo");
		sub.ZIndex = 0;
	}
}
