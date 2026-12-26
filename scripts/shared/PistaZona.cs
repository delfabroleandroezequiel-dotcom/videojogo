using Godot;

namespace Metroidvania.Shared;

// One background track and the maps it belongs to (ZoneMusic).
[GlobalClass]
public partial class PistaZona : Resource
{
	// Beginnings of scene paths: a folder ("res://.../MinaNueva/") or a group of maps ("res://.../InteriorCueva").
	[Export] public string[] Mapas = System.Array.Empty<string>();
	[Export] public AudioStream Pista;
	[Export] public float VolumeDb = -11f;
}
