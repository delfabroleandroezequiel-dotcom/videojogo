using System.Collections.Generic;
using Godot;
using Metroidvania.Save;
using Metroidvania.Shared;
using Metroidvania.UI;

namespace Metroidvania.World;

// A big spider web closing a passage from ceiling to floor. The sword only cuts it from one side
// (CutFromRight): from the other it just shakes, so the player has to find the way around and can
// open the shortcut once across. Same persistence as SecretWall (stays cut in the save).
// What tells the player which side is which, since the web looks alike from both:
//  - "Bulto", a silk bundle with gold in it stuck to the good side: seen glinting through the web,
//    out of reach, and the reason to swing at it once across.
//  - The bad side only twangs (taut silk, the bundle glints back). The first good hit already tears
//    the web in two; the last one drops it and pays the gold.
//  - WrongSideThought, said once per session the first time it is hit from the bad side.
// The origin sits at sword height, not at the web's centre: hit sparks are drawn halfway between
// the sword and this node.
[Tool]
public partial class TelaranaBarrera : SecretWall
{
	private static readonly Color Silk = new(0.85f, 0.87f, 0.9f, 1f);
	private static readonly Color Gold = new(1f, 0.8f, 0.35f, 1f);
	private static readonly HashSet<string> Thought = new();

	[Export] public bool CutFromRight = true;
	[Export(PropertyHint.Range, "1,6,1")] public int HitsToCut = 2;
	[Export] public int GoldReward = 80;
	[Export] public string WrongSideThought = "PENSAR_TELARANA_LADO";
	[Export] public string SoundCategory = "Bosses/AranaGigante";
	[Export] public string TearSoundKey = "Desgarro";
	[Export] public string HitSoundKey = "Liberarse";
	[Export] public float HitVolumeDb = -8f;

	private const float TornGap = 26f;

	// Frays the torn edge: every few columns of threads end at a different height.
	private const string FrayCode = @"
shader_type canvas_item;
uniform float edge;
uniform float side;
void fragment() {
	vec2 px = UV / TEXTURE_PIXEL_SIZE;
	float column = floor(px.x / 2.0);
	float thread = fract(sin(column * 12.9898) * 43758.5453);
	float strand = fract(sin(floor(px.x / 9.0) * 78.233) * 43758.5453);
	float fray = thread * 16.0 + strand * 26.0;
	if ((edge - px.y) * side < fray) COLOR.a = 0.0;
}";
	private static Shader _fray;
	private const float GlintEnergy = 1.1f;
	private const float HaloSize = 74f;
	private static readonly Vector2 BundleCentre = new(0f, 26f);

	private Stats _stats;
	private Sprite2D _arte;
	private Node2D _bulto;
	private PointLight2D _glint;
	private Sprite2D _halo;
	private Vector2 _arteBase;
	private Vector2 _bultoBase;
	private Sprite2D _top;
	private Sprite2D _bottom;
	private float _time;
	private float _shake;
	private float _shakeSpeed;
	private float _shakeWidth;
	private float _glintFlash;
	private int _hits;
	private bool _cut;

	public override void _Ready()
	{
		base._Ready();
		if (Engine.IsEditorHint() || IsQueuedForDeletion())
			return;
		_arte = GetNode<Sprite2D>("Arte");
		_arteBase = _arte.Position;
		_bulto = GetNode<Node2D>("Bulto");
		if (!CutFromRight)
			_bulto.Position *= new Vector2(-1f, 1f);
		_bultoBase = _bulto.Position;
		_glint = TrapKit.Light(Gold, GlintEnergy, 0.6f);
		_glint.Position = BundleCentre;
		_bulto.AddChild(_glint);
		// A soft gold halo behind the silk: the light alone gets lost on the pale threads.
		_halo = new Sprite2D { Texture = TrapKit.Dot(), Material = TrapKit.Additive(), Modulate = Gold, Position = BundleCentre, ShowBehindParent = true };
		_halo.Scale = Vector2.One * (HaloSize / _halo.Texture.GetWidth());
		_bulto.AddChild(_halo);
		_bulto.MoveChild(_halo, 0);
		_stats = GetNode<Stats>("Stats");
		_stats.HitTaken += OnHitTaken;
	}

	public override void _Process(double delta)
	{
		if (Engine.IsEditorHint() || _bulto is null)
			return;
		float dt = (float)delta;
		_time += dt;
		_shake = Mathf.Max(0f, _shake - dt);
		_glintFlash = Mathf.Max(0f, _glintFlash - dt * 2.5f);

		float x = Mathf.Sin(_shake * _shakeSpeed) * _shakeWidth * _shake;
		_arte.Position = _arteBase + new Vector2(x, 0f);
		if (_top is not null)
		{
			_top.Skew = x * 0.012f;
			_bottom.Skew = -x * 0.012f;
		}
		_bulto.Position = _bultoBase + new Vector2(x, 0f);
		_bulto.Rotation = Mathf.Sin(_time * 1.7f) * 0.05f + x * 0.05f;
		// Slow glimmer with a short sparkle now and then, so the eye catches it through the web.
		float sparkle = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(_time * 2.3f)), 12f);
		_glint.Energy = GlintEnergy + sparkle * 0.7f + _glintFlash * 1.6f;
		_halo.Modulate = Gold with { A = Mathf.Min(1f, 0.2f + sparkle * 0.25f + _glintFlash * 0.4f) };
	}

	// Its health never runs out by itself: cuts are counted here, only from the good side.
	private void OnHitTaken(bool isProjectile)
	{
		_stats.ResetToFull();
		if (_cut)
			return;
		var player = GetTree().GetFirstNodeInGroup("player") as Node2D;
		bool goodSide = player is not null && player.GlobalPosition.X > GlobalPosition.X == CutFromRight;
		if (isProjectile || !goodSide)
		{
			Twang(isProjectile ? null : player as Metroidvania.Player.Player);
			return;
		}

		_hits++;
		if (_top is null)
			Tear();
		if (_hits >= HitsToCut)
		{
			_cut = true;
			Break();
			return;
		}
		Shake(0.45f, 40f, 22f);
		TrapKit.Burst(this, _bulto.GlobalPosition + new Vector2(0f, 24f), Gold, 10, 130f, 0.4f, 0.04f);
		Sfx.PlayAt(this, SoundCategory, TearSoundKey, 900f, HitVolumeDb);
	}

	// Taut silk: a quick, tight tremble, no damage at all, and the bundle glints back.
	private void Twang(Metroidvania.Player.Player player)
	{
		Shake(0.3f, 130f, 9f);
		_glintFlash = 1f;
		Sfx.PlayAt(this, SoundCategory, HitSoundKey, 700f, HitVolumeDb);
		if (player is not null && !string.IsNullOrEmpty(WrongSideThought) && Thought.Add(GetPath().ToString()))
			player.SayThought(new[] { WrongSideThought }, true);
	}

	private void Shake(float time, float speed, float width)
	{
		_shake = time;
		_shakeSpeed = speed;
		_shakeWidth = width;
	}

	// The web parts at sword height: both halves pull back a little and hang loose, still closing it.
	private void Tear()
	{
		int height = _arte.Texture.GetHeight();
		float cut = Mathf.Clamp(-_arteBase.Y + height * 0.5f, TornGap, height - TornGap);
		_top = Half(0f, cut, true);
		_bottom = Half(cut, height - cut, false);
		_arte.Visible = false;
		Pull(_top, 1f - TornGap / cut);
		Pull(_bottom, 0.55f);
		TrapKit.Burst(this, GlobalPosition, Silk, 26, 200f, 0.5f, 0.05f);
		// The bundle loses one of its threads and hangs lower.
		_bultoBase += new Vector2(0f, 8f);
	}

	private static void Pull(Sprite2D half, float scale) =>
		half.CreateTween().TweenProperty(half, "scale:y", scale, 0.25f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);

	// One half of the sprite, anchored where it is stuck: the top to the ceiling, the bottom to the floor.
	private Sprite2D Half(float from, float height, bool top)
	{
		float width = _arte.Texture.GetWidth();
		var half = new Sprite2D
		{
			Texture = _arte.Texture,
			TextureFilter = _arte.TextureFilter,
			Centered = false,
			RegionEnabled = true,
			RegionRect = new Rect2(0f, from, width, height),
			Offset = new Vector2(-width * 0.5f, top ? 0f : -height),
			Position = _arteBase + new Vector2(0f, from - _arte.Texture.GetHeight() * 0.5f + (top ? 0f : height)),
			Modulate = _arte.Modulate,
			Material = FrayMaterial(top ? height : from, top),
		};
		AddChild(half);
		MoveChild(half, _arte.GetIndex());
		return half;
	}

	private static ShaderMaterial FrayMaterial(float edge, bool top)
	{
		_fray ??= new Shader { Code = FrayCode };
		var material = new ShaderMaterial { Shader = _fray };
		material.SetShaderParameter("edge", edge);
		material.SetShaderParameter("side", top ? 1f : -1f);
		return material;
	}

	protected override void PlayBreakEffect()
	{
		Sfx.PlayAt(this, SoundCategory, TearSoundKey, 900f);
		TrapKit.Burst(this, GlobalPosition, Silk, 30, 240f, 0.5f, 0.05f);
		Drop(_top);
		Drop(_bottom);
		PayGold();
	}

	private void PayGold()
	{
		if (GoldReward <= 0)
			return;
		TrapKit.Burst(this, _bulto.GlobalPosition + new Vector2(0f, 24f), Gold, 26, 220f, 0.6f, 0.06f);
		SaveManager.Instance.AddGold(GoldReward);
		ItemRewardPopup.Instance.Show(new List<string>
		{
			string.Format(TranslationServer.Translate("UI_ITEM_OBTAINED_GOLD_LINE"), GoldReward),
		});
	}

	// Outlives the web: the top shrinks up to the ceiling, the bottom sinks to the floor.
	private void Drop(Sprite2D half)
	{
		half.Reparent(GetParent());
		Tween tween = half.CreateTween().SetParallel();
		tween.TweenProperty(half, "scale", new Vector2(0.85f, 0.3f), 0.45f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
		tween.TweenProperty(half, "modulate:a", 0f, 0.35f).SetDelay(0.25f);
		tween.Chain().TweenCallback(Callable.From(half.QueueFree));
	}
}
