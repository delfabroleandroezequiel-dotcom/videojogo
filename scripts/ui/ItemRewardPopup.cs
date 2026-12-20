using System.Collections.Generic;
using Godot;
using Metroidvania.Items;
using Metroidvania.Shared;

namespace Metroidvania.UI;

// "Has obtenido" card in the middle of the screen — unlike RestScreen/DeathScreen this doesn't pause
// the game or blur the screen, since it fires mid-exploration. Every item the player receives goes
// through PlayerInventory.CollectItem, which calls ShowItem here, so chests, loose pickups, NPC gifts,
// quest rewards and cinematics all announce their item the same way (the shop opts out: it has its
// own "Bought" line). Cards queue up and wait for an open DialogueBox to close, so an item handed
// over mid-conversation is still seen by a player who skips the text.
public partial class ItemRewardPopup : CanvasLayer
{
	[Export] public float FadeInDuration = 0.3f;
	[Export] public float HoldDuration = 2.2f;
	// Extra hold when the card carries a description, so there's time to read it.
	[Export] public float DescriptionHoldBonus = 1.0f;
	[Export] public float FadeOutDuration = 0.5f;
	[Export] public string SoundCategory = "UI";
	[Export] public string SoundKey = "Item Obtenido";

	public static ItemRewardPopup Instance { get; private set; }

	private sealed record Tarjeta(Texture2D Icono, string Nombre, string Descripcion, IReadOnlyList<string> Lineas);

	private readonly Queue<Tarjeta> _cola = new();
	private bool _mostrando;

	private Control _root;
	private Label _titleLabel;
	private TextureRect _icono;
	private Label _nombreLabel;
	private Label _descripcionLabel;
	private VBoxContainer _itemsList;
	private Tween _activeTween;

	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;
		Instance = this;

		_root = GetNode<Control>("Root");
		_titleLabel = GetNode<Label>("Root/VBox/TitleLabel");
		_icono = GetNode<TextureRect>("Root/VBox/Icono");
		_nombreLabel = GetNode<Label>("Root/VBox/NombreLabel");
		_descripcionLabel = GetNode<Label>("Root/VBox/DescripcionLabel");
		_itemsList = GetNode<VBoxContainer>("Root/VBox/ItemsList");
		_root.Modulate = new Color(1, 1, 1, 0);
		_root.Visible = false;
	}

	// One received item: icon, name and description, all from the Item (name/description are
	// localization keys).
	public void ShowItem(Item item)
	{
		if (item is null)
			return;
		_cola.Enqueue(new Tarjeta(item.Icon, item.ItemName, item.Description, null));
	}

	// Plain lines with no item behind them (a chest's gold) — already-formatted display strings.
	public void Show(IReadOnlyList<string> rewardLines)
	{
		if (rewardLines is null || rewardLines.Count == 0)
			return;
		_cola.Enqueue(new Tarjeta(null, null, null, rewardLines));
	}

	public override void _Process(double delta)
	{
		if (_mostrando || _cola.Count == 0)
			return;
		if (DialogueBox.Instance is { IsOpen: true })
			return;
		Mostrar(_cola.Dequeue());
	}

	private void Mostrar(Tarjeta tarjeta)
	{
		_mostrando = true;
		_activeTween?.Kill();

		_titleLabel.Text = TranslationServer.Translate("UI_ITEM_OBTAINED_TITLE");

		_icono.Texture = tarjeta.Icono;
		_icono.Visible = tarjeta.Icono is not null;

		_nombreLabel.Text = string.IsNullOrEmpty(tarjeta.Nombre) ? "" : TranslationServer.Translate(tarjeta.Nombre);
		_nombreLabel.Visible = _nombreLabel.Text != "";

		_descripcionLabel.Text = string.IsNullOrEmpty(tarjeta.Descripcion) ? "" : TranslationServer.Translate(tarjeta.Descripcion);
		_descripcionLabel.Visible = _descripcionLabel.Text != "";

		foreach (Node child in _itemsList.GetChildren())
			child.QueueFree();
		if (tarjeta.Lineas is not null)
		{
			foreach (string line in tarjeta.Lineas)
				_itemsList.AddChild(new Label { Text = line, HorizontalAlignment = HorizontalAlignment.Center });
		}
		_itemsList.Visible = tarjeta.Lineas is { Count: > 0 };

		// Shrink back to the content before measuring: the panel keeps its last (bigger) size otherwise.
		_root.Size = Vector2.Zero;
		_root.Visible = true;
		_root.Modulate = new Color(1, 1, 1, 0);
		Sfx.Play(this, SoundCategory, SoundKey);
		// The container lays out its new content during this frame; the pop scales from its centre.
		Callable.From(() => Animar(_descripcionLabel.Visible)).CallDeferred();
	}

	private void Animar(bool conDescripcion)
	{
		_root.PivotOffset = _root.Size / 2f;
		_root.Scale = new Vector2(0.8f, 0.8f);

		_activeTween = CreateTween();
		_activeTween.SetParallel();
		_activeTween.TweenProperty(_root, "modulate:a", 1f, FadeInDuration);
		_activeTween.TweenProperty(_root, "scale", Vector2.One, FadeInDuration)
			.SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
		_activeTween.Chain().TweenInterval(HoldDuration + (conDescripcion ? DescriptionHoldBonus : 0f));
		_activeTween.Chain().TweenProperty(_root, "modulate:a", 0f, FadeOutDuration);
		_activeTween.Chain().TweenCallback(Callable.From(() =>
		{
			_root.Visible = false;
			_mostrando = false;
		}));
	}
}
