using Godot;
using Metroidvania.Items;
using Metroidvania.Player;
using Metroidvania.Save;
using Metroidvania.Shared;

namespace Metroidvania.UI;

// The quick slot in the bottom-right corner: a single square showing what the heal key will
// use — the heal flask with its charges, or one of the consumables added from the inventory (icon,
// or a dot in the resin's element colour when it has none) with how many are held. The name sits
// above, and a row of dots below shows how many options there are and which one is on. Redraws on
// QuickSlotsChanged and a few times a second for the counts.
public partial class QuickSlotHud : Control
{
	private const string DotPath = "res://resources/particles/SoftDotGradient.tres";
	private const string FlaskIconPath = "res://assets/sprites/iconos/frasco_vida.png";
	private const float NameHeight = 24f;
	private const float DotSize = 6f;
	private const float DotGap = 5f;
	private static readonly Color SlotBg = new(0.07f, 0.06f, 0.05f, 0.85f);
	private static readonly Color SlotBorder = new(0.45f, 0.36f, 0.2f);
	private static readonly Color SlotBorderHot = new(1f, 0.82f, 0.35f);

	[Export] public float SlotSize = 64f;
	[Export] public Vector2 Margin = new(18f, 18f);

	// Set by the player before adding the HUD.
	public HealFlask Flask { get; set; }

	// Heal flask first, then the item slots.
	private readonly Panel[] _dots = new Panel[SaveManager.QuickSlotCount + 1];
	private Panel _slot;
	private TextureRect _icon;
	private Label _count;
	private Label _name;
	private float _refreshTimer;
	private int _shownSlot = int.MinValue;
	private Tween _pop;

	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		// Bottom-right corner (the bottom-left one belongs to the Bastón's shadow slots).
		AnchorLeft = 1f;
		AnchorRight = 1f;
		AnchorTop = 1f;
		AnchorBottom = 1f;
		OffsetLeft = -Margin.X - SlotSize;
		OffsetRight = -Margin.X;
		OffsetTop = -Margin.Y - DotSize - 6f - SlotSize - NameHeight;
		OffsetBottom = -Margin.Y;

		_name = new Label
		{
			MouseFilter = MouseFilterEnum.Ignore,
			HorizontalAlignment = HorizontalAlignment.Right,
			Position = new Vector2(-240f, 0f),
			Size = new Vector2(SlotSize + 240f, 22f),
		};
		_name.AddThemeFontSizeOverride("font_size", 16);
		_name.AddThemeColorOverride("font_color", SlotBorderHot);
		AddChild(_name);

		_slot = new Panel
		{
			MouseFilter = MouseFilterEnum.Ignore,
			Position = new Vector2(0f, NameHeight),
			Size = new Vector2(SlotSize, SlotSize),
		};
		_slot.AddThemeStyleboxOverride("panel", Box(SlotBg, SlotBorderHot, 2, 4));
		AddChild(_slot);

		_icon = new TextureRect
		{
			MouseFilter = MouseFilterEnum.Ignore,
			TextureFilter = TextureFilterEnum.Nearest,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			Position = new Vector2(8f, 8f),
			Size = new Vector2(SlotSize - 16f, SlotSize - 16f),
			PivotOffset = new Vector2(SlotSize - 16f, SlotSize - 16f) / 2f,
		};
		_slot.AddChild(_icon);

		_count = new Label
		{
			MouseFilter = MouseFilterEnum.Ignore,
			HorizontalAlignment = HorizontalAlignment.Right,
			Position = new Vector2(0f, SlotSize - 25f),
			Size = new Vector2(SlotSize - 6f, 22f),
		};
		_count.AddThemeFontSizeOverride("font_size", 16);
		_count.AddThemeColorOverride("font_outline_color", Colors.Black);
		_count.AddThemeConstantOverride("outline_size", 5);
		_slot.AddChild(_count);

		for (int i = 0; i < _dots.Length; i++)
		{
			_dots[i] = new Panel { MouseFilter = MouseFilterEnum.Ignore, Size = new Vector2(DotSize, DotSize) };
			AddChild(_dots[i]);
		}

		SaveManager.Instance.QuickSlotsChanged += Refresh;
		Refresh();
	}

	public override void _ExitTree()
	{
		if (SaveManager.Instance is not null)
			SaveManager.Instance.QuickSlotsChanged -= Refresh;
	}

	public override void _Process(double delta)
	{
		_refreshTimer -= (float)delta;
		if (_refreshTimer > 0f)
			return;
		_refreshTimer = 0.25f;
		Refresh();
	}

	private void Refresh()
	{
		SaveManager save = SaveManager.Instance;
		int held;
		if (ItemDatabase.Instance.Get(save.SelectedQuickItem) is { } item)
		{
			held = save.GetItemCount(item.Id);
			_icon.Texture = item.Icon ?? GD.Load<Texture2D>(DotPath);
			_icon.Modulate = item.Icon is null ? ElementColor(item.ImbueElement) : Colors.White;
			_name.Text = TranslationServer.Translate(item.ItemName);
		}
		else
		{
			held = Flask?.CurrentCharges ?? 0;
			_icon.Texture = GD.Load<Texture2D>(FlaskIconPath);
			_icon.Modulate = Colors.White;
			_name.Text = TranslationServer.Translate("UI_HUD_QUICK_HEAL");
		}
		_icon.Modulate = _icon.Modulate with { A = held > 0 ? 1f : 0.3f };
		_count.Text = held.ToString();
		RefreshDots(save);

		if (_shownSlot != save.SelectedQuickSlot && _shownSlot != int.MinValue)
			Pop();
		_shownSlot = save.SelectedQuickSlot;
	}

	// Only the filled options get a dot; with just the heal flask there is nothing to rotate.
	private void RefreshDots(SaveManager save)
	{
		int filled = 0;
		for (int i = 0; i < _dots.Length; i++)
		{
			_dots[i].Visible = i == 0 || save.GetQuickSlot(i + SaveManager.HealQuickSlot) != "";
			if (_dots[i].Visible)
				filled++;
		}
		if (filled == 1)
			_dots[0].Visible = false;

		float x = (SlotSize - filled * DotSize - (filled - 1) * DotGap) / 2f;
		for (int i = 0; i < _dots.Length; i++)
		{
			if (!_dots[i].Visible)
				continue;
			bool selected = i + SaveManager.HealQuickSlot == save.SelectedQuickSlot;
			_dots[i].Position = new Vector2(x, NameHeight + SlotSize + 6f);
			_dots[i].AddThemeStyleboxOverride("panel", Box(selected ? SlotBorderHot : SlotBorder, Colors.Black, 1, 3));
			x += DotSize + DotGap;
		}
	}

	private void Pop()
	{
		_pop?.Kill();
		_icon.Scale = Vector2.One * 0.7f;
		_pop = CreateTween();
		_pop.TweenProperty(_icon, "scale", Vector2.One, 0.18f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
	}

	private static StyleBoxFlat Box(Color background, Color border, int borderWidth, int radius)
	{
		var style = new StyleBoxFlat { BgColor = background, BorderColor = border };
		style.SetBorderWidthAll(borderWidth);
		style.SetCornerRadiusAll(radius);
		return style;
	}

	public static Color ElementColor(DamageElement element) => element switch
	{
		DamageElement.Fire => new Color(1f, 0.5f, 0.15f),
		DamageElement.Ice => new Color(0.62f, 0.93f, 1f),
		DamageElement.Poison => new Color(0.45f, 1f, 0.35f),
		DamageElement.Lightning => new Color(1f, 0.9f, 0.2f),
		_ => Colors.White,
	};
}
