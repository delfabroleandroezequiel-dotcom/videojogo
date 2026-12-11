namespace Metroidvania.World;

// A boss fought alongside a second enemy that gets its own health bar under the boss's (the
// Capataz and his dog Roberto). Player.TrackBoss reads it: only the boss sits in the "boss" group
// (the camera/bar logic wants exactly one), the companion just lends its Stats to the second bar.
public interface IJefeConCompanero
{
	Enemy Companero { get; }
}
