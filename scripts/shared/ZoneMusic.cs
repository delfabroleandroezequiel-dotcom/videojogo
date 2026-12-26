using System.Linq;
using Godot;

namespace Metroidvania.Shared;

// Background music by zone. A child of GameConfig, so a track keeps playing from one room to the next
// and only crossfades when the zone changes. The maps don't know about it: the scene path picks the track.
// Gives way to a fight's own music (any other MusicCrossfader that is playing), and sinks under a street
// musician's songs as the player walks up to them (MusicaBardo).
public partial class ZoneMusic : MusicCrossfader
{
	[Export] public PistaZona[] Zonas = System.Array.Empty<PistaZona>();
	[Export] public float FadeSeconds = 2.5f;

	// Near a musician: fully lowered inside MusicianNear, back to normal at MusicianFar (px).
	[Export] public float MusicianDb = -22f;
	[Export] public float MusicianNear = 260f;
	[Export] public float MusicianFar = 800f;
	public const string MusicianGroup = "musico_callejero";

	private const float CheckInterval = 0.25f;

	private float _nextCheck;
	private PistaZona _zona;
	private float _musician;

	protected override float ExtraDb => MusicianDb * _musician;

	protected override bool IsFightMusic => false;

	public override void _Process(double delta)
	{
		_musician = Mathf.MoveToward(_musician, MusicianCloseness(), (float)delta * 0.8f);
		base._Process(delta);
		_nextCheck -= (float)delta;
		if (_nextCheck > 0f)
			return;
		_nextCheck = CheckInterval;

		// Null in the middle of a scene change: keep whatever is playing.
		if (GetTree().CurrentScene is not { } scene)
			return;

		PistaZona zona = GetTree().GetNodeCountInGroup(FightMusicGroup) > 0
			? null
			: Zonas.FirstOrDefault(z => z.Mapas.Any(scene.SceneFilePath.StartsWith));
		if (zona == _zona)
			return;
		_zona = zona;
		if (zona is null)
		{
			Stop(FadeSeconds);
			return;
		}
		VolumeDb = zona.VolumeDb;
		Play(zona.Pista, FadeSeconds);
	}

	// 1 beside the nearest musician, 0 far from all of them.
	private float MusicianCloseness()
	{
		if (GetTree().GetFirstNodeInGroup("player") is not Node2D player)
			return 0f;
		float closeness = 0f;
		foreach (Node node in GetTree().GetNodesInGroup(MusicianGroup))
		{
			if (node is not Node2D musician)
				continue;
			float distance = musician.GlobalPosition.DistanceTo(player.GlobalPosition);
			closeness = Mathf.Max(closeness, 1f - Mathf.Clamp(Mathf.InverseLerp(MusicianNear, MusicianFar, distance), 0f, 1f));
		}
		return closeness;
	}
}
