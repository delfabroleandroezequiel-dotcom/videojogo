using Godot;

namespace Metroidvania.World;

// What an enemy drops (coins, ItemPickups) pops up out of the body in a visible arc and lands on the
// floor beside it, and can't be picked up until it has landed: without this the player, standing on
// top of the enemy they just killed, swallowed the loot the same frame it appeared and never saw it.
// Only for drops spawned at runtime (Enemy.SpawnLoot); coins placed by hand in a map stay where they are.
public static class SaltoBotin
{
	private const float AlturaArco = 56f;
	private const float DesvioMin = 18f;
	private const float DesvioMax = 46f;
	private const float DuracionVuelo = 0.55f;
	// Seconds before it can be picked up; at least the flight, so it's always seen landing first.
	private const float RetardoRecogida = 0.65f;
	// How high above the floor the drop rests (the pickup's centre, not its feet).
	private const float AlturaSobreSuelo = 16f;
	private const float BusquedaSuelo = 420f;

	private static readonly RandomNumberGenerator Rng = new();

	static SaltoBotin() => Rng.Randomize();

	// Physics layers (project.godot): World lands and blocks; OneWayPlatforms (6) only land.
	private const uint ParedMask = 1u;
	private const uint SueloMask = 1u | (1u << 5);

	// origen: where it leaves the enemy. excluir: bodies the probes must ignore (the enemy itself).
	public static void Lanzar(Node2D botin, Vector2 origen, Godot.Collections.Array<Rid> excluir = null)
	{
		if (botin is Area2D area)
			area.SetDeferred(Area2D.PropertyName.Monitoring, false);

		float direccion = Rng.Randf() < 0.5f ? -1f : 1f;
		float desvio = direccion * Rng.RandfRange(DesvioMin, DesvioMax);
		Vector2 destino = BuscarSuelo(botin, origen, origen.X + desvio, excluir);

		botin.GlobalPosition = origen;
		Tween vuelo = botin.CreateTween();
		vuelo.TweenMethod(Callable.From<float>(t =>
		{
			if (!GodotObject.IsInstanceValid(botin))
				return;
			float x = Mathf.Lerp(origen.X, destino.X, t);
			// Straight line from start to landing, lifted by a parabola peaking mid-flight.
			float y = Mathf.Lerp(origen.Y, destino.Y, t) - AlturaArco * 4f * t * (1f - t);
			botin.GlobalPosition = new Vector2(x, y);
		}), 0f, 1f, DuracionVuelo);

		if (botin is Area2D recogible)
		{
			SceneTreeTimer espera = botin.GetTree().CreateTimer(Mathf.Max(RetardoRecogida, DuracionVuelo));
			espera.Timeout += () =>
			{
				if (GodotObject.IsInstanceValid(recogible))
					recogible.SetDeferred(Area2D.PropertyName.Monitoring, true);
			};
		}
	}

	// The floor under x, probing from a bit above the drop's start (so a wall-hugging enemy doesn't
	// probe from inside the wall's floor); with none in reach it lands level with where it started.
	private static Vector2 BuscarSuelo(Node2D botin, Vector2 origen, float x, Godot.Collections.Array<Rid> excluir)
	{
		PhysicsDirectSpaceState2D espacio = botin.GetWorld2D().DirectSpaceState;
		excluir ??= new Godot.Collections.Array<Rid>();

		// A wall beside the enemy: land short of it instead of flying through it.
		var lateral = PhysicsRayQueryParameters2D.Create(origen + new Vector2(0f, -8f), new Vector2(x, origen.Y - 8f), ParedMask, excluir);
		Godot.Collections.Dictionary pared = espacio.IntersectRay(lateral);
		if (pared.Count > 0)
			x = ((Vector2)pared["position"]).X - Mathf.Sign(x - origen.X) * 10f;

		var desde = new Vector2(x, origen.Y - 8f);
		var hasta = new Vector2(x, origen.Y + BusquedaSuelo);
		var query = PhysicsRayQueryParameters2D.Create(desde, hasta, SueloMask, excluir);
		Godot.Collections.Dictionary hit = espacio.IntersectRay(query);
		if (hit.Count == 0)
			return new Vector2(x, origen.Y);
		Vector2 punto = (Vector2)hit["position"];
		return new Vector2(x, punto.Y - AlturaSobreSuelo);
	}
}
