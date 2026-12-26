using Godot;
using Metroidvania.Save;
using Metroidvania.UI;

namespace Metroidvania.World;

// Lets the player stop a wandering townsperson (Paseante) and chat: each time you talk they say
// one of several short chats picked at random (never the same one twice in a row). Charlas holds
// every chat's line keys, with "-" between chats. Put it as a child of the Paseante; it stops the
// walker and turns them toward the player while they talk. Voices play per key like any NPC line.
public partial class CharlaAldeano : Node2D
{
	[Export] public string NombreKey = "NPC_DEFAULT_NAME";
	[Export] public string[] Charlas = { };
	[Export] public float Distancia = 45f;
	[Export] public float AlturaPrompt = 75f;

	private Label _prompt;
	private SignoNpc _signo;
	private readonly RandomNumberGenerator _rng = new();
	private int _ultima = -1;
	private bool _cerca;

	public override void _Ready()
	{
		_rng.Randomize();
		_prompt = new Label
		{
			Text = "UI_INTERACT_PROMPT",
			HorizontalAlignment = HorizontalAlignment.Center,
			Size = new Vector2(16f, 16f),
			Position = new Vector2(-8f, -AlturaPrompt),
			Visible = false,
		};
		AddChild(_prompt);

		_signo = SignoNpc.Poner(this, GetParent()?.GetNodeOrNull<AnimatedSprite2D>("Sprite"),
			() => SaveManager.Instance.IsPickupCollected(ClaveOida) ? TipoSigno.Ninguno : TipoSigno.Charla, () => false);
	}

	// One chat is enough to turn the sign off: the rest are extras for whoever keeps asking.
	private string ClaveOida => $"oido:{GetPath()}";

	public override void _Process(double delta)
	{
		_cerca = GetTree().GetFirstNodeInGroup("player") is Node2D player
			&& Mathf.Abs(player.GlobalPosition.X - GlobalPosition.X) <= Distancia
			&& Mathf.Abs(player.GlobalPosition.Y - GlobalPosition.Y) <= 90f;
		_prompt.Visible = _cerca && _signo.Tipo == TipoSigno.Ninguno && DialogueBox.Instance?.IsOpen != true;
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (!_cerca || DialogueBox.Instance is null || DialogueBox.Instance.IsOpen || Cinematic.Playing)
			return;
		if (!@event.IsActionPressed("interact"))
			return;
		GetViewport().SetInputAsHandled();

		string[] lineas = ElegirCharla();
		if (lineas.Length == 0)
			return;
		SaveManager.Instance.MarkPickupCollected(ClaveOida);
		if (GetTree().GetFirstNodeInGroup("player") is Node2D player)
			GetParentOrNull<Paseante>()?.Atender(player.GlobalPosition);
		DialogueBox.Instance.Show(NombreKey, lineas, null, GetParent() as Node2D ?? this);
	}

	private string[] ElegirCharla()
	{
		var grupos = new System.Collections.Generic.List<string[]>();
		var actual = new System.Collections.Generic.List<string>();
		foreach (string key in Charlas)
		{
			if (key == "-")
			{
				if (actual.Count > 0)
					grupos.Add(actual.ToArray());
				actual.Clear();
			}
			else
				actual.Add(key);
		}
		if (actual.Count > 0)
			grupos.Add(actual.ToArray());
		if (grupos.Count == 0)
			return System.Array.Empty<string>();

		int i = _rng.RandiRange(0, grupos.Count - 1);
		if (grupos.Count > 1 && i == _ultima)
			i = (i + 1) % grupos.Count;
		_ultima = i;
		return grupos[i];
	}
}
