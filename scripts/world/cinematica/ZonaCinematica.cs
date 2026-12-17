using Godot;

namespace Metroidvania.World;

// Area that starts a Cinematic when the player walks in, instead of on scene load (PlayOnStart).
// Fires once per visit. If the cinematic can't play because it was already seen, it calls
// AlternativaMetodo on AlternativaNodo instead (e.g. EntradaArana.VersionCorta after dying), so the
// short version also waits for the player to get close.
// The rectangle is built from Ancho/Alto; it only watches the player's layer (2).
[GlobalClass]
public partial class ZonaCinematica : Area2D
{
	[Export] public NodePath Cinematica;
	[Export] public NodePath AlternativaNodo;
	[Export] public string AlternativaMetodo = "";
	[Export] public float Ancho = 64f;
	[Export] public float Alto = 400f;

	private bool _hecho;

	public override void _Ready()
	{
		CollisionLayer = 0;
		CollisionMask = 2;
		Monitorable = false;
		var forma = new CollisionShape2D { Shape = new RectangleShape2D { Size = new Vector2(Ancho, Alto) } };
		AddChild(forma);
		BodyEntered += AlEntrar;
	}

	private void AlEntrar(Node2D body)
	{
		if (_hecho || !body.IsInGroup("player"))
			return;
		_hecho = true;
		var cine = GetNodeOrNull<Cinematic>(Cinematica ?? new NodePath());
		if (cine is not null && cine.CanPlay)
		{
			_ = cine.Play();
			return;
		}
		if (!string.IsNullOrEmpty(AlternativaMetodo) && GetNodeOrNull(AlternativaNodo ?? new NodePath()) is { } alt)
			alt.Call(AlternativaMetodo);
	}
}
