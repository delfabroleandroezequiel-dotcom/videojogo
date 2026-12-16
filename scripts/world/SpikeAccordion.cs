using Godot;

namespace Metroidvania.World;

// Reusable greybox hazard: set Count and get that many SpikeTrap instances placed side by side,
// pre-staggered so they don't all pop out at once — same idea as CorridorBlock, applied to
// SpikeTrap.tscn instead of a rectangle. Rebuild wipes and regenerates every SpikeTrap child from
// scratch on any change, so this is a "just set the count" piece, not one for hand-tuning
// individual spikes afterward — detach a spike into its own SpikeTrap.tscn instance if one needs
// to be special.
// [Tool] so the row previews live in the editor, before ever pressing Play.
[Tool]
public partial class SpikeAccordion : Node2D
{
	private const string SpikeTrapScenePath = "res://scenes/world/Rehusables/SpikeTrap.tscn";

	private PackedScene _pieza;

	// Optional piece scene (a SpikeTrap variant, e.g. PinchosMina.tscn). Empty = the default SpikeTrap.tscn.
	[Export]
	public PackedScene Pieza
	{
		get => _pieza;
		set
		{
			_pieza = value;
			Rebuild();
		}
	}

	private int _count = 5;

	[Export(PropertyHint.Range, "1,40,1")]
	public int Count
	{
		get => _count;
		set
		{
			_count = Mathf.Max(1, value);
			Rebuild();
		}
	}

	private float _spacing = 80f;

	[Export]
	public float Spacing
	{
		get => _spacing;
		set
		{
			_spacing = value;
			Rebuild();
		}
	}

	private float _staggerStep = 0.4f;

	// Added to each next spike's SpikeTrap.StartOffset so the row pops up in a wave instead of
	// all at once (matches the hand-placed 0, 0.4, 0.8, 1.2... pattern already used in the level).
	[Export]
	public float StaggerStep
	{
		get => _staggerStep;
		set
		{
			_staggerStep = value;
			Rebuild();
		}
	}

	private bool _hasFloorCollision = true;

	// Passed through to every SpikeTrap piece — see SpikeTrap.HasFloorCollision.
	[Export]
	public bool HasFloorCollision
	{
		get => _hasFloorCollision;
		set
		{
			_hasFloorCollision = value;
			Rebuild();
		}
	}

	// Passed through to every SpikeTrap piece — see SpikeTrap.InstantKill/Damage/KnockbackForce.
	// Plain exports: they're read when the row is built, no live preview needed.
	[Export] public bool InstantKill = false;
	[Export] public int Damage = 25;
	[Export] public float KnockbackForce = 260f;

	private bool _initialized;

	public override void _Ready()
	{
		_initialized = true;
		Rebuild();
	}

	private void Rebuild()
	{
		// See RopeAccordion.Rebuild for why _initialized gates this — property setters restoring
		// this node's saved state before _Ready runs can otherwise reenter Instantiate<SpikeTrap>()
		// mid scene-instantiation and throw a spurious InvalidCastException.
		if (!_initialized || !IsInsideTree())
			return;

		foreach (Node child in GetChildren())
			child.Free();

		PackedScene spikeTrapScene = _pieza ?? GD.Load<PackedScene>(SpikeTrapScenePath);
		for (int i = 0; i < _count; i++)
		{
			// Node2D + Set, not Instantiate<SpikeTrap>: SpikeTrap isn't [Tool], so in the editor its
			// root is a bare StaticBody2D and the typed cast threw on every editor load.
			Node2D spike = spikeTrapScene.Instantiate<Node2D>();
			spike.Name = $"SpikeTrap{i + 1}";
			spike.Position = new Vector2(i * _spacing, 0f);
			spike.Set(SpikeTrap.PropertyName.StartOffset, i * _staggerStep);
			spike.Set(SpikeTrap.PropertyName.HasFloorCollision, _hasFloorCollision);
			spike.Set(SpikeTrap.PropertyName.InstantKill, InstantKill);
			spike.Set(SpikeTrap.PropertyName.Damage, Damage);
			spike.Set(SpikeTrap.PropertyName.KnockbackForce, KnockbackForce);
			AddChild(spike);
			spike.Owner = this;
		}
	}
}
